using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using Mtx = GameServer.Core.Protocol.Instance.InstanceMicrotransactions;

namespace BalanceStudio;

internal sealed partial class CosmeticOutfitsService
{
    internal sealed record Detail(Piece Piece, string Name, string Status,
        [property: System.Text.Json.Serialization.JsonIgnore] uint Record = 0)
    {
        public string? IconArt => Piece.Hash == 0 ? null : IconCatalog.ForCosmetic(Name);
    }
    sealed record Metadata(string Name, int[] Slots, int[] Characters);
    readonly Lazy<Dictionary<uint, Metadata>> catalog = new(LoadCatalog);

    static Dictionary<uint, Metadata> LoadCatalog()
    {
        var definitions = ClientTables.Table("MtxTypes");
        var specific = ClientTables.Table("MtxTypeGameSpecific");
        var visual = ClientTables.Table("ItemisedVisualEffect");
        Dictionary<int, int[]> characters = [];
        foreach (var effect in visual)
            if (effect.IntOrNull("Mtx") is int index && effect.Ints("Character") is { Length: > 0 } models)
                characters[index] = [.. models];
        Dictionary<uint, Metadata> result = [];
        foreach (var row in specific)
        {
            if (row.IntOrNull("Type") is not int i || i < 0 || i >= definitions.Count) continue;
            var def = definitions[i];
            uint hash = def.UInt("HASH32");
            if (hash == 0 || hash != row.UInt("HASH32")) continue;
            // __col6 holds MicrotransactionSlot IDs, unlike the effect categories in __col4.
            var slots = row.Ints("__col6");
            if (slots.Length == 0) continue;
            result.TryAdd(hash, new(def.TextOrNull("Name") ?? "", [.. slots], characters.GetValueOrDefault(row.Index, [])));
        }
        return result;
    }

    Metadata? Validate(Player player, Piece p)
    {
        if (p.Hash == 0) return null; // CheckPieces only permits a native random portal mode.
        if (!catalog.Value.TryGetValue(p.Hash, out var meta) || Game.Mtx.ByHash(p.Hash) == null) throw new Rejected("hash");
        int slot = p.Slot switch { Skill => 49, Extra => 35, _ => p.Slot };
        if (!meta.Slots.Contains(slot) || Game.MtxEffects.SlotOf((byte)slot) == null) throw new Rejected("slot");
        var fx = Game.MtxEffects.Of(p.Hash);
        if (p.Slot == Skill)
        {
            var items = Game.ItemsFor(player);
            if (items.ByHash(p.Gem) is not { } gem || items.Gem(gem) is not { } gemType
                || !(gemType.MtxSlotTypes.Count == 0 ? p.SkillType == 0 : gemType.MtxSlotTypes.Contains(p.SkillType))
                || !Game.MtxEffects.FitsSkill(p.Hash, gem, p.SkillType)) throw new Rejected("gem");
        }
        if (p.Option > Math.Max(1, (int)(fx?.TierCount ?? 0))) throw new Rejected("option");
        return meta;
    }

    static bool FitsModel(Player player, Piece p, CosmeticEffects.Effect? fx)
    {
        if (p.Slot is Extra or Skill or Mtx.PortalSlot || Game.MtxEffects.SlotOf(p.Slot) is not { ModelSlot: byte model } slot) return true;
        if (fx == null || slot.IsWeaponEffect && fx.WeaponEffect == 0) return false;
        if (CosmeticEffects.CosmeticOnlySlots.Contains(model)) return fx.Visual != 0 || fx.Stats.Count > 0;
        var items = Game.ItemsOf(player);
        if (model is 0 or 1)
        {
            if (Game.HandType(player, PlayerInventories.Weapon1) is { Class: "Bow" } bow)
                return model == 0 ? fx.Fits(bow.ClassRow)
                    : Game.HandType(player, PlayerInventories.Offhand1) is { } quiver && fx.Fits(quiver.ClassRow);
            var hand = Game.Looks(player, items).FirstOrDefault(x => x.Slot == model);
            return hand is { VisualIdentity: > 0, Type: > 0 } && fx.Fits(hand.Type - 1);
        }
        // VisibleItem.Empty has Type=1. Use the undressed model so a previous skin on an empty slot cannot mask it.
        var look = items.Equipped(Game.LookOf).FirstOrDefault(x => x.Slot == model);
        if (look is { VisualIdentity: > 0, Type: > 0 }) return fx.Fits(look.Type - 1);
        int itemClass = model switch
        {
            2 => 24, 4 => 25, 5 => 22, 6 => 23, 8 or 9 => 5, 10 => 21, 11 => 4, _ => -1
        };
        return itemClass >= 0 && fx.Visual != 0 && fx.Fits(itemClass);
    }

    static List<Mtx.SkillSlot> ReadSkills(Player player)
    {
        // SkillSlots refreshes live wire keys. A preview must not replace them or advance the allocator.
        var previous = player.Character.SkillSlots;
        uint next = player.Character.NextSkillCosmeticKey;
        try { return Game.SkillSlots(player); }
        finally
        {
            player.Character.SkillSlots = previous;
            player.Character.NextSkillCosmeticKey = next;
        }
    }

    internal static Piece[] Capture(Player player)
    {
        var worn = Game.WornCosmetics(player)
            .Where(w => WornSlot(w.Slot) && (w.MtxTypeHash != 0 || w.Slot == Mtx.PortalSlot && w.Option is 1 or 2))
            .OrderBy(w => w.Slot).Select(w => new Piece(w.Slot, w.MtxTypeHash, w.Option));
        var skills = ReadSkills(player).Where(s => s.TargetTag == Mtx.SkillGemTarget && s.RecordId != 0 && s.MtxTypeHash != 0)
            .Select(s => new Piece(Skill, s.MtxTypeHash, 0, s.GemHash, s.SlotType));
        var extras = Game.ExtraCosmetics(player).Where(x => x.MtxTypeHash != 0).Select(x => new Piece(Extra, x.MtxTypeHash, x.Option));
        return [.. worn, .. skills, .. extras];
    }

    internal Detail[] Plan(Player player, Piece[] parts)
    {
        CheckPieces(parts);
        var owned = Game.OwnedCosmeticHashes(player);
        var worn = Game.WornCosmetics(player);
        var skills = parts.Any(p => p.Slot == Skill) ? ReadSkills(player) : [];
        var extras = Game.ExtraCosmetics(player);
        int capacity = byte.MaxValue - Game.SavedExtraCosmetics(player).Count;
        List<Detail> result = [];
        foreach (var p in parts)
        {
            var meta = Validate(player, p);
            string label = meta?.Name is { Length: > 0 } name ? name : p.Hash.ToString("X8");
            var record = p.Hash == 0 ? null : Game.Mtx.ByHash(p.Hash);
            var fx = Game.MtxEffects.Of(p.Hash);
            string status = "ready";
            if (p.Hash != 0 && !owned.Contains(p.Hash)) status = "unowned";
            else if (p.Hash != 0 && (record == null || Game.OwnedRecord(player, record.Id)?.MtxTypeHash != p.Hash))
                throw new Rejected("catalog");
            else if (Game.AllowedCosmeticOption(player, p.Hash, p.Option) != p.Option) status = "locked";
            else if (meta is { Characters.Length: > 0 } && !meta.Characters.Contains(Game.VisualClassRow(player))) status = "model";
            else if (p.Slot == Skill)
            {
                var target = skills.FirstOrDefault(s => s.GemHash == p.Gem && s.SlotType == p.SkillType);
                if (target == null) status = "socket";
                else if (target.MtxTypeHash == p.Hash) status = "same";
            }
            else if (p.Slot == Extra)
            {
                int match = extras.FindIndex(e => e.MtxTypeHash == p.Hash && e.Option == p.Option);
                if (match >= 0) { extras.RemoveAt(match); status = "same"; }
                else if (capacity-- <= 0) status = "capacity";
            }
            else if (worn.Any(w => w.Slot == p.Slot && w.MtxTypeHash == p.Hash && w.Option == p.Option)) status = "same";
            else if (p.Slot is >= 36 and <= 49) status = "target";
            else if (p.Slot is 18 or 19)
                status = fx is { Pet: > 0, PetType.Length: > 0 } && PetObject.CanSerialize(fx.PetComponents, fx.PetStates != null)
                    ? "petApi" : "pet";
            else if (p.Slot == Mtx.PortalSlot && p.Hash != 0 && !Game.Cosmetics.Portals.Any(portal => portal.Hash == p.Hash))
                status = "portal";
            else if (!FitsModel(player, p, fx)) status = "model";
            result.Add(new(p, label, status, record?.Id ?? 0));
        }
        return [.. result];
    }
}
