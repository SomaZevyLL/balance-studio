using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

// Only the presence of an active book belongs in the admin change summary.
// Names, tabs, Keep and the rules themselves never enter a preset or revision.
public sealed partial class BalanceStudioState
{
    internal void StashAffinitiesChanged(bool active)
    {
        lock (_saveLock)
            if (_snapshot.StashAffinitiesActive != active)
                Volatile.Write(ref _snapshot, _snapshot with { StashAffinitiesActive = active });
    }
}

internal sealed class StashAffinityStore
{
    internal readonly record struct Owner(string Account, string League)
    {
        internal static Owner Of(Player player) =>
            new(PersonalStashRouter.PlayerAccount(player), PersonalStashRouter.PlayerLeague(player));
    }

    internal sealed record Book(int Schema, long Version, bool Enabled, string[] Keep, StashAffinityRules.Rule[] Rules)
    {
        internal static readonly Book Empty = new(1, 0, false, ["Portal Scroll", "Scroll of Wisdom"], []);
        internal bool Active => Enabled && Rules.Any(r => r.Enabled);
    }

    sealed record Entry(Owner Owner, Book Book);
    internal static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        MaxDepth = 12
    };

    readonly string folder;
    static readonly object writeGate = new();
    // Copy on write. There is no disk access or writer lock on a click.
    volatile Dictionary<Owner, Book> books = [];
    internal bool Active { get; private set; }

    internal StashAffinityStore(string? root = null, Action<string>? log = null)
    {
        folder = root ?? Path.Combine("data", "mods", "balance-studio-stash-affinities");
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            try
            {
                var entry = Load(file);
                books.Add(entry.Owner, entry.Book);
                Active |= entry.Book.Active;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                or StudioOperationError or InvalidDataException or ArgumentException)
            {
                log?.Invoke($"Stash affinities: ignored an invalid record ({ex.GetType().Name}).");
            }
        }
    }

    internal string FileFor(Owner owner) => Path.Combine(folder,
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(owner, Strict))) + ".json");

    Entry Load(string file)
    {
        if (new FileInfo(file).Length is <= 0 or > 262144) throw new InvalidDataException();
        var e = JsonSerializer.Deserialize<Entry>(File.ReadAllBytes(file), Strict) ?? throw new InvalidDataException();
        if (string.IsNullOrWhiteSpace(e.Owner.Account) || string.IsNullOrWhiteSpace(e.Owner.League) ||
            file != FileFor(e.Owner) || e.Book is not { Schema: 1, Version: > 0 }) throw new InvalidDataException();
        return e with { Book = StashAffinityRules.Validate(e.Book) };
    }

    internal Book Read(Owner owner) => books.GetValueOrDefault(owner, Book.Empty);

    // A deletion leaves a versioned empty record. A stale editor can never
    // resurrect the previous rules by submitting the initial version again.
    internal Book Write(Owner owner, long expected, Book? update)
    {
        if (string.IsNullOrWhiteSpace(owner.Account) || string.IsNullOrWhiteSpace(owner.League))
            throw new StudioOperationError(403);
        lock (writeGate)
        {
            string path = FileFor(owner);
            if (Read(owner).Version != expected || (File.Exists(path) ? Load(path).Book.Version : 0) != expected)
                throw new StudioOperationError(409);
            var book = StashAffinityRules.Validate((update ?? Book.Empty) with { Version = checked(expected + 1) });
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new Entry(owner, book), Strict);
            if (bytes.Length > 262144) throw new StudioOperationError(413);
            Directory.CreateDirectory(folder);
            var temp = path + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes);
                    stream.Flush(true);
                }
                File.Move(temp, path, overwrite: true);
            }
            finally { File.Delete(temp); }
            books = new(books) { [owner] = book };
            Active = books.Values.Any(b => b.Active);
            return book;
        }
    }
}
