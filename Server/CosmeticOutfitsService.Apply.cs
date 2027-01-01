using GameServer.Core.Protocol.Instance;
using Mtx = GameServer.Core.Protocol.Instance.InstanceMicrotransactions;
using SavedPick = CharacterSaves.SavedCosmetic;

namespace BalanceStudio;

internal sealed partial class CosmeticOutfitsService
{
    // Same typed save operations as CosmeticsFeature. There are no sends or awaits inside the transaction.
    internal sealed class ChangeSet
    {
        // The core's extra-slot reader falls back to an empty list on parse errors.
        // Never let an append replace a damaged save with a fresh list.
        const string ExtraKey = "cosmetics.extraSlots";
        bool ExtrasMatch(List<Game.SavedExtraCosmetic> expected)
        {
            string? text = CharacterSaves.ModuleData(character, ExtraKey);
            if (string.IsNullOrEmpty(text)) return expected.Count == 0;
            try
            {
                var rows = System.Text.Json.JsonSerializer.Deserialize<List<Game.SavedExtraCosmetic>>(text);
                return rows != null && rows.All(r => r is { Key: > 0 })
                    && rows.DistinctBy(r => r.Key).Count() == rows.Count && rows.SequenceEqual(expected);
            }
            catch (System.Text.Json.JsonException) { return false; }
        }

        readonly Player player;
        readonly string character;
        readonly Dictionary<byte, SavedPick?> oldWorn = [], newWorn = [];
        readonly Dictionary<(uint Gem, byte Type), SavedPick?> oldSkills = [], newSkills = [];
        readonly List<Game.SavedExtraCosmetic> oldExtras, newExtras;
        readonly ushort oldPortal, newPortal;

        internal ChangeSet(Player target, IReadOnlyList<Detail> plan)
        {
            player = target;
            character = Program.CharacterName(player);
            var worn = CharacterSaves.Cosmetics(character);
            var skills = CharacterSaves.SkillCosmetics(character);
            oldPortal = newPortal = CharacterSaves.PortalCosmetic(character);
            oldExtras = Game.SavedExtraCosmetics(player);
            newExtras = [.. oldExtras];
            foreach (var d in plan)
            {
                if (d.Status != "ready") continue;
                var p = d.Piece;
                var saved = p.Hash == 0 ? new SavedPick(0, p.Option) : new SavedPick(d.Record, p.Option, p.Hash);
                if (p.Slot == Skill)
                {
                    oldSkills.Add((p.Gem, p.SkillType), skills.GetValueOrDefault(CharacterSaves.SkillCosmeticKey(p.Gem, p.SkillType)));
                    newSkills.Add((p.Gem, p.SkillType), saved);
                }
                else if (p.Slot == Extra)
                {
                    if (newExtras.Count >= byte.MaxValue) throw new Rejected("capacity");
                    uint key = newExtras.Count == 0 ? 1 : checked(newExtras.Max(e => e.Key) + 1);
                    newExtras.Add(new(key, d.Record, p.Option, p.Hash));
                }
                else
                {
                    if (!WornSlot(p.Slot) || p.Slot is 18 or 19) throw new Rejected("slot");
                    oldWorn.Add(p.Slot, worn.GetValueOrDefault(p.Slot));
                    newWorn.Add(p.Slot, saved);
                    if (p.Slot == Mtx.PortalSlot)
                        newPortal = p.Hash == 0 ? (ushort)0 : checked((ushort)Game.Cosmetics.Portals.First(x => x.Hash == p.Hash).Index);
                }
            }
        }

        bool Matches(bool original)
        {
            var worn = CharacterSaves.Cosmetics(character);
            var skills = CharacterSaves.SkillCosmetics(character);
            return (original ? oldWorn : newWorn).All(p => worn.GetValueOrDefault(p.Key) == p.Value)
                && (original ? oldSkills : newSkills).All(p =>
                    skills.GetValueOrDefault(CharacterSaves.SkillCosmeticKey(p.Key.Gem, p.Key.Type)) == p.Value)
                && (!newWorn.ContainsKey(Mtx.PortalSlot) || CharacterSaves.PortalCosmetic(character) == (original ? oldPortal : newPortal))
                && (oldExtras.Count == newExtras.Count || ExtrasMatch(original ? oldExtras : newExtras));
        }

        internal void Commit(Func<bool> current, bool restore = false)
        {
            Saves.Atomically(() =>
            {
                if (!current() || !Matches(!restore)) throw new Rejected("changed");
                foreach (var (slot, value) in restore ? oldWorn : newWorn) CharacterSaves.SetCosmetic(character, slot, value);
                if (newWorn.ContainsKey(Mtx.PortalSlot)) CharacterSaves.SetPortalCosmetic(character, restore ? oldPortal : newPortal);
                foreach (var (key, value) in restore ? oldSkills : newSkills)
                    CharacterSaves.SetSkillCosmetic(character, key.Gem, key.Type, value);
                if (newExtras.Count != oldExtras.Count)
                    Game.UpdateExtraCosmetics(player, extras =>
                    {
                        extras.Clear();
                        extras.AddRange(restore ? oldExtras : newExtras);
                        return true;
                    });
                // A false return does not roll back Saves.Atomically.
                if (!current() || !Matches(restore)) throw new Rejected("write");
            });
            if (newWorn.ContainsKey(Mtx.PortalSlot)) player.Character.CosmeticPortalVariation = restore ? oldPortal : newPortal;
            player.Character.WornCosmetics = null;
        }

        internal async Task Apply(Func<bool> current, Func<Game.Morph?, Task> refresh)
        {
            var before = Game.WornMorph(player);
            Commit(current);
            try { await refresh(before); }
            catch
            {
                try
                {
                    var applied = Game.WornMorph(player);
                    // Commit also checks the post-write state before restoring any slot.
                    Commit(current, restore: true);
                    await refresh(applied);
                }
                catch { throw new Rejected("sync"); }
                throw new Rejected("restored");
            }
        }

        internal async Task Refresh(Game.Morph? before)
        {
            if (newWorn.ContainsKey(Mtx.PortalSlot)) await Game.ResendMapPortals(player);
            var relight = player.RighteousFire;
            if (newWorn.Count != 0)
            {
                await Game.SendEquipment(player, Game.ItemsOf(player));
                await Game.SendMorph(player, before);
                foreach (var slot in newWorn.Keys) Game.RefreshFlaskEffectCosmetic(player, slot);
                await Game.RefreshCosmeticStats(player);
            }
            else
            {
                await Game.SendWornCosmetics(player, "balance-studio outfits");
                if (newSkills.Count != 0) await Game.SendSkills(player);
            }
            foreach (uint gem in newSkills.Keys.Select(k => k.Gem).Distinct())
            {
                await Game.RelightRighteousFire(player, "cosmetics", relight, gem);
                await Game.RefreshReservationCosmetics(player, gem);
            }
        }
    }

    async Task<Detail[]> Wear(Player player, Piece[] parts, Func<bool> current)
    {
        if (!current()) throw new Rejected("player");
        var plan = Plan(player, parts);
        var updates = plan.Where(d => d.Status == "ready").ToArray();
        if (updates.Length == 0) return plan;
        var changes = new ChangeSet(player, updates);
        await changes.Apply(current, changes.Refresh);
        foreach (var d in updates)
        {
            var p = d.Piece;
            byte slot = p.Slot switch { Extra => 0, Skill => p.SkillType, _ => p.Slot };
            await GameEvents.RunCosmeticChanged(new(player, slot, d.Record, p.Hash, p.Option, p.Gem));
        }
        return plan.Select(d => d.Status == "ready" ? d with { Status = "applied" } : d).ToArray();
    }
}
