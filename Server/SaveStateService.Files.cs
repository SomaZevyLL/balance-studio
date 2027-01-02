using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BalanceStudio;

internal sealed partial class SaveStateService
{
    const int Schema = 1;
    const string AutoPrefix = "auto-before-restore-";
    static string Build => $"{typeof(Saves).Assembly.GetName().Version}/" +
        $"{typeof(Saves).Module.ModuleVersionId:N}/{typeof(Game).Module.ModuleVersionId:N}/" +
        $"{typeof(GameServer.Core.Accounts.Character).Module.ModuleVersionId:N}/{Database.GetType().Module.ModuleVersionId:N}";
    static readonly JsonSerializerOptions Storage = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
    static readonly string Root = Path.Combine("data", "mods", "balance-studio-snapshots");

    sealed record Document(int SchemaVersion, string ServerBuild, string Kind, string Name,
        DateTimeOffset CreatedUtc, Slice State);
    sealed record Envelope(Document Document, string Sha256);

    static bool ValidName(string? name) => name is { Length: >= 1 and <= 48 }
        && Regex.IsMatch(name, @"\A[a-zA-Z0-9_-]+\z", RegexOptions.CultureInvariant);

    // No request value is used as a directory. Partition quotas by stable account ID
    // across both document kinds and all leagues, even after a character rename.
    static string DirectoryFor(Target t, string kind) =>
        Path.Combine(Root, kind == "character" ? "characters" : "stashes", t.AccountId.ToString("N"));
    static string Prefix(Target t) => $"{t.Id:N}-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t.League)))}-";

    static void RejectLink(FileSystemInfo? entry)
    {
        for (; entry is not null; entry = entry is FileInfo file ? file.Directory : ((DirectoryInfo)entry).Parent)
            if (entry.LinkTarget is not null || (entry.Exists && entry.Attributes.HasFlag(FileAttributes.ReparsePoint)))
                throw new Refusal("target_mismatch");
    }

    static string FileFor(Target t, string kind, string name)
    {
        if (!ValidName(name)) throw new Refusal("invalid_name");
        string path = Path.Combine(DirectoryFor(t, kind), Prefix(t) + name + ".json");
        RejectLink(new FileInfo(path));
        return path;
    }

    static IEnumerable<string> Files(Target t, string kind)
    {
        var folder = new DirectoryInfo(DirectoryFor(t, kind));
        RejectLink(folder);
        if (!folder.Exists) yield break;
        foreach (var file in folder.EnumerateFiles("*.json"))
        {
            RejectLink(file);
            yield return file.Name;
        }
    }

    static string[] List(Target t, string kind)
    {
        string prefix = Prefix(t);
        return Files(t, kind).Where(f => f.StartsWith(prefix, StringComparison.Ordinal))
            .Select(f => Path.GetFileNameWithoutExtension(f)[prefix.Length..]).Where(ValidName)
            .Order(StringComparer.Ordinal).Take(SaveStatesConfig.MaxPerAccount).ToArray();
    }

    // Bound the stream while writing, including the envelope. Never allocate based on
    // a declared file size until the handle itself has passed the same size check.
    sealed class LimitedBuffer : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (count > SaveStatesConfig.MaxFileBytes - Position) throw new Refusal("snapshot_too_large");
            base.Write(buffer, offset, count);
        }
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (buffer.Length > SaveStatesConfig.MaxFileBytes - Position) throw new Refusal("snapshot_too_large");
            base.Write(buffer);
        }
    }

    static string Hash<T>(T value) => Hash(value, out _);

    // A roster that has outgrown the file quota must still support read-only diff.
    static string Hash<T>(T value, out long size)
    {
        using var digest = new StashAdminService.BoundedDigest(int.MaxValue);
        JsonSerializer.Serialize(digest, value, Storage);
        size = digest.Length;
        return digest.Finish();
    }

    static Envelope Read(Target t, string kind, string name)
    {
        string path = FileFor(t, kind, name);
        if (!File.Exists(path)) throw new Refusal("not_found");
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length > SaveStatesConfig.MaxFileBytes) throw new Refusal("snapshot_too_large");
            byte[] raw = new byte[(int)file.Length];
            file.ReadExactly(raw);
            if (JsonSerializer.Deserialize<Envelope>(raw, Storage) is not { Document: { } doc } envelope)
                throw new Refusal("integrity_failed");
            if (doc.SchemaVersion != Schema) throw new Refusal("schema_mismatch");
            if (doc.ServerBuild != Build) throw new Refusal("build_mismatch");
            if (doc.State?.Target != t || doc.Kind != kind || doc.Name != name) throw new Refusal("target_mismatch");
            if (envelope.Sha256 != Hash(doc) || !raw.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(envelope, Storage)))
                throw new Refusal("integrity_failed");
            return envelope;
        }
        catch (JsonException) { throw new Refusal("integrity_failed"); }
        catch (EndOfStreamException) { throw new Refusal("integrity_failed"); }
    }

    static void Publish(Slice state, string kind, string name)
    {
        var t = state.Target;
        string path = FileFor(t, kind, name);
        if (File.Exists(path)) throw new Refusal("already_exists");
        if (Files(t, "character").Concat(Files(t, "stash")).Take(SaveStatesConfig.MaxPerAccount).Count()
            >= SaveStatesConfig.MaxPerAccount) throw new Refusal("quota_exceeded");
        var doc = new Document(Schema, Build, kind, name, DateTimeOffset.UtcNow, state);
        var envelope = new Envelope(doc, Hash(doc));
        using var bytes = new LimitedBuffer();
        JsonSerializer.Serialize(bytes, envelope, Storage);
        var folder = Directory.CreateDirectory(DirectoryFor(t, kind));
        RejectLink(folder);
        string temp = Path.Combine(folder.FullName, $"{Guid.NewGuid():N}.tmp");
        bool created = false;
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                bytes.WriteTo(file);
                file.Flush(true);
            }
            File.Move(temp, path, overwrite: true);
            created = false;
            if (Read(t, kind, name).Sha256 != envelope.Sha256) throw new Refusal("integrity_failed");
        }
        finally { if (created) File.Delete(temp); }
    }
}
