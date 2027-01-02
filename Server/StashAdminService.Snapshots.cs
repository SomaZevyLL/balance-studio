using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed partial class StashAdminService
{
    const string PublicTabsKey = "stash.public-tabs.v1";
    const string ItemNotesKey = "stash.item-notes.v1";
    internal const int MaxUndoBytes = 32 * 1024 * 1024;
    static readonly JsonSerializerOptions SnapshotJson = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    sealed class Refusal(string code) : Exception(code);

    // Deliberately exclude gold, league quest flags and unrelated module state. They can change
    // between the administrative operation and its undo, independently of stash inventories.
    internal sealed record StashImage(List<AccountStash.SavedTab> Tabs, int LastTab, uint NextItemId);
    sealed record UndoDocument(int Version, string Key, string Action, StashImage Before, string BeforeHash, string AfterHash);

    internal static bool PersonalKey(string account, string key, string league)
    {
        if (account.Length is 0 or > 128 || league.Length is 0 or > 128
            || IsInternalStashKey(key) || account.Any(char.IsControl) || league.Any(char.IsControl)
            || account.Contains(" (", StringComparison.Ordinal)) return false;
        var parsed = ParsePersonalStashKey(key);
        return string.Equals(account, parsed.Account, StringComparison.OrdinalIgnoreCase)
            && string.Equals(league, parsed.League, StringComparison.OrdinalIgnoreCase);
    }

    internal static string UndoPath(string account, string league)
    {
        static string FilePart(string text)
        {
            string key = text.ToUpperInvariant();
            string escaped = Uri.EscapeDataString(key).Replace("_", "%5F", StringComparison.Ordinal);
            if (escaped.Length <= 64) return escaped;
            return "~" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        }
        return Path.Combine("data", "mods", "balance-studio-snapshots", "stash-undo", FilePart(account) + "_" + FilePart(league) + ".json");
    }

    static string? UndoStamp(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? $"{file.LastWriteTimeUtc.Ticks:x}-{file.Length:x}" : null;
    }

    (string? Stamp, string Status) InspectUndo(string path, string key, bool complete)
    {
        if (!complete) return (null, "unknown");
        lock (_edits)
        {
            try
            {
                var stamp = UndoStamp(path);
                if (stamp is null) return (null, "none");
                using var step = new UndoStep(path, key, _log);
                step.Read(stamp, Capture(key));
                return (stamp, "ready");
            }
            catch (Refusal e) when (e.Message == "stash_changed") { return (null, "stale"); }
            catch (Exception e)
            {
                ReportReadFailure(e.GetBaseException().Message);
                return (null, "unknown");
            }
        }
    }

    static string TabStamp(string key, int index, AccountStash.SavedTab tab) =>
        Fingerprint(new { Key = key.ToUpperInvariant(), index, tab.Type, tab.Name, tab.Parent, tab.Colour, tab.Position, tab.Affinities });

    // Stream the size check and the digest, so even a rejected large stash does not first
    // allocate a second, unbounded copy of its entire serialized representation.
    internal sealed class BoundedDigest(int limit = MaxUndoBytes) : Stream
    {
        readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int size;
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
        public override void Write(ReadOnlySpan<byte> input)
        {
            if (input.Length > limit - size) throw new Refusal("stash_size");
            size += input.Length;
            hash.AppendData(input);
        }
        public string Finish() => Convert.ToHexString(hash.GetHashAndReset());
        protected override void Dispose(bool disposing) { if (disposing) hash.Dispose(); base.Dispose(disposing); }
        public override void Flush() { }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => size;
        public override long Position { get => size; set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    static string Fingerprint<T>(T value)
    {
        using var sink = new BoundedDigest();
        JsonSerializer.Serialize(sink, value, SnapshotJson);
        return sink.Finish();
    }

    internal static HashSet<int> PublicTabs(AccountStash.Save header) =>
        header.ModuleData?.GetValueOrDefault(PublicTabsKey) is { } json
            ? JsonSerializer.Deserialize<HashSet<int>>(json) ?? [] : [];

    static bool IsPublished(AccountStash.SavedTab tab, int index, HashSet<int> published) =>
        tab.Public || published.Contains(index) || tab is { Type: StashRules.Trade, Hidden: false };

    internal static StashImage Capture(string key)
    {
        var image = Capture(key, out bool duplicateIds);
        if (duplicateIds) throw new Refusal("stash_invalid");
        return image;
    }

    // Save states can still show a read-only comparison for ambiguous IDs.
    internal static StashImage Capture(string key, out bool duplicateIds)
    {
        duplicateIds = false;
        var header = Saves.LoadStash(key) ?? throw new Refusal("stash_missing");
        if (header.Tabs.Count is 0 or > ushort.MaxValue) throw new Refusal("stash_invalid");
        var published = PublicTabs(header);
        var notes = header.ModuleData?.GetValueOrDefault(ItemNotesKey) is { } json
            ? JsonSerializer.Deserialize<Dictionary<uint, string>>(json) : null;
        var tabs = new List<AccountStash.SavedTab>(header.Tabs.Count);
        var ids = new HashSet<uint>();
        uint next = Math.Max(AccountStash.FirstItemId, header.NextItemId);
        for (int i = 0; i < header.Tabs.Count; i++)
        {
            var tab = header.Tabs[i];
            var source = Saves.LoadStashTab(key, i) ?? tab.Items;
            var items = new List<CharacterSaves.SavedPlacement>(source.Count);
            foreach (var p in source)
            {
                if (!ids.Add(p.Id)) duplicateIds = true;
                if (p.Id is >= AccountStash.FirstItemId and < AccountStash.GuildFirstItemId)
                    next = Math.Max(next, p.Id + 1);
                items.Add(p.Item.Note is null && notes?.GetValueOrDefault(p.Id) is { } note
                    ? p with { Item = p.Item with { Note = note } } : p);
            }
            tabs.Add(tab with { Items = items, Public = IsPublished(tab, i, published) });
        }
        return new(tabs, header.LastTab, next);
    }

    internal static void StoreImage(string key, StashImage saved)
    {
        var current = Saves.LoadStash(key) ?? throw new Refusal("stash_missing");
        if (saved.Tabs.Count is 0 or > ushort.MaxValue || saved.LastTab < 0 || saved.LastTab >= saved.Tabs.Count)
            throw new Refusal("stash_invalid");
        var data = new Dictionary<string, string>(current.ModuleData ?? []);
        var published = new List<int>();
        var notes = new Dictionary<uint, string>();
        var headers = new List<AccountStash.SavedTab>(saved.Tabs.Count);
        for (int i = 0; i < saved.Tabs.Count; i++)
        {
            var tab = saved.Tabs[i];
            if (tab.Public) published.Add(i);
            foreach (var p in tab.Items)
                if (p.Item.Note is { Length: > 0 } note) notes.Add(p.Id, note);
            headers.Add(tab with { Items = [] });
        }
        if (published.Count > 0) data[PublicTabsKey] = JsonSerializer.Serialize(published);
        else data.Remove(PublicTabsKey);
        if (notes.Count > 0) data[ItemNotesKey] = JsonSerializer.Serialize(notes);
        else data.Remove(ItemNotesKey);

        Saves.PutStash(key, current with
        {
            Tabs = headers, LastTab = saved.LastTab, ModuleData = data,
            NextItemId = Math.Max(current.NextItemId, saved.NextItemId),
        });
        // Remove vacated rows too. A later grant may reuse an index beyond the restored header.
        for (int i = 0; i < Math.Max(saved.Tabs.Count, current.Tabs.Count); i++)
        {
            var items = i < saved.Tabs.Count ? saved.Tabs[i].Items : [];
            if (items.Count > 0 || Saves.LoadStashTab(key, i) is { Count: > 0 })
                Saves.PutStashTab(key, i, items);
        }
        AccountStash.Forget(key);
        if (Fingerprint(Capture(key).Tabs) != Fingerprint(saved.Tabs))
            throw new Refusal("stash_verify");
    }

    // Only a complete, committed operation may replace the previous undo step. The pending
    // snapshot exists on disk before the first edit. All filesystem errors abort the transaction.
    sealed class UndoStep(string path, string key, Action<string> log) : IDisposable
    {
        readonly string pending = path + "." + Guid.NewGuid().ToString("N") + ".pending";
        readonly string previous = path + "." + Guid.NewGuid().ToString("N") + ".previous";
        UndoDocument? staged;
        bool published, consumed;
        public bool Started { get; set; }
        public bool Committed { get; set; }

        public void Prepare(string action, StashImage before)
        {
            staged = new(1, key, action, before, Fingerprint(before), new string('0', 64));
            _ = Fingerprint(staged);
            BalanceJsonFile.Write(pending, staged, SnapshotJson, log);
        }

        public void Publish(StashImage after)
        {
            var complete = staged! with { AfterHash = Fingerprint(after.Tabs) };
            BalanceJsonFile.Write(pending, complete, SnapshotJson, log);
            if (File.Exists(path)) File.Replace(pending, path, previous);
            else File.Move(pending, path);
            published = true;
        }

        public StashImage Read(string expected, StashImage current)
        {
            if (!File.Exists(path)) throw new Refusal("stash_no_undo");
            if (UndoStamp(path) != expected) throw new Refusal("stash_changed");
            using var stream = File.OpenRead(path);
            if (stream.Length is <= 0 or > MaxUndoBytes) throw new Refusal("stash_size");
            var doc = JsonSerializer.Deserialize<UndoDocument>(stream, SnapshotJson);
            if (doc is not { Version: 1, Before.Tabs.Count: > 0 }
                || !string.Equals(doc.Key, key, StringComparison.OrdinalIgnoreCase)
                || doc.BeforeHash != Fingerprint(doc.Before)) throw new Refusal("stash_invalid");
            // A withdrawn or newly deposited item must never be resurrected or lost by Undo.
            if (doc.AfterHash != Fingerprint(current.Tabs)) throw new Refusal("stash_changed");
            return doc.Before with { NextItemId = Math.Max(current.NextItemId, doc.Before.NextItemId) };
        }

        public void Consume()
        {
            File.Move(path, previous);
            consumed = true;
        }

        public void Dispose()
        {
            try
            {
                if ((published || consumed) && !Committed)
                {
                    if (File.Exists(previous)) File.Move(previous, path, true);
                    else if (published) File.Delete(path);
                }
                if (Committed && (published || consumed)) File.Delete(previous);
                if (staged is not null) File.Delete(pending);
            }
            catch (Exception e) { log($"[stash] undo file cleanup failed: {e.Message}"); }
        }
    }
}
