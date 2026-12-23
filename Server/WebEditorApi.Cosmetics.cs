using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleCosmeticsApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/cosmetics/config")
        {
            var snap = _state.Current;
            var sources = _cosmeticsDrops.Sources.Select(s => new
            {
                s.Id,
                s.Label,
                s.Kind,
                s.Fallback,
            }).ToList();

            int[] petValues = [.. _cosmeticsDrops.Cosmetics
                .Where(c => CosmeticsDropsEngine.IsPet(c) && !c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Value)];
            await WriteJsonAsync(ctx, 200, new
            {
                Version = _state.Version,
                Config = snap.Cosmetics,
                Catalog = new
                {
                    TotalCosmetics = _cosmeticsDrops.Cosmetics.Count,
                    TotalHideouts = _cosmeticsDrops.Hideouts.Count,
                    TotalPets = petValues.Length,
                    PetValues = petValues,
                    PetTierCounts = _petAutoLoot.ComputeCatalogPetTierCounts(snap.Cosmetics.Pets),
                    Sources = sources,
                },
                Accounts = GatherAllCosmeticAccounts(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/cosmetics/save")
        {
            var req = await ReadJsonAsync<CosmeticsPetsConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid cosmetics config payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetCosmeticsConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Cosmetics,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/cosmetics/reset")
        {
            _state.ResetAllCosmetics();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Cosmetics,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/cosmetics/accounts")
        {
            await WriteJsonAsync(ctx, 200, new { Accounts = GatherAllCosmeticAccounts() }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/cosmetics/account")
        {
            string account = (ctx.Request.QueryString["name"] ?? "").Trim();
            if (string.IsNullOrWhiteSpace(account))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Account name is required" }).ConfigureAwait(false);
                return true;
            }

            string filter = (ctx.Request.QueryString["filter"] ?? "all").Trim().ToLowerInvariant();
            string sourceFilter = (ctx.Request.QueryString["source"] ?? "").Trim().ToLowerInvariant();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            int? petTierFilter = int.TryParse(ctx.Request.QueryString["petTier"], out int ptf) && ptf is >= 1 and <= 4 ? ptf : null;
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int lim) ? Math.Clamp(lim, 20, 300) : 120;

            var d = _state.Current.Cosmetics.Drops;
            var p = _state.Current.Cosmetics.Pets;
            var save = _cosmeticsDrops.SaveOfAccount(account);
            var stats = _cosmeticsDrops.GetAccountStats(account);
            var tier = _petAutoLoot.GetAccountTierSummary(account);

            bool MatchesSource(string? id) => sourceFilter switch
            {
                "" => true,
                "bosses" => _cosmeticsDrops.SourceById(id)?.Kind is "boss" or "mapboss",
                "leagues" => _cosmeticsDrops.SourceById(id)?.Kind == "monster",
                "maps" => _cosmeticsDrops.SourceById(id)?.Kind == "area",
                _ => string.Equals(id, sourceFilter, StringComparison.OrdinalIgnoreCase),
            };

            var items = new List<object>();
            var utilityItems = new List<object>();
            int totalMatched = 0;

            lock (save)
            {
                if (filter != "hideouts")
                {
                    foreach (var c in _cosmeticsDrops.Cosmetics)
                    {
                        bool isPet = CosmeticsDropsEngine.IsPet(c);
                        if (filter == "pets" && !isPet) continue;
                        int petTier = isPet ? PetAutoLootEngine.ComputePetTierForValue(c.Value, p) : 0;
                        if (petTierFilter is int wantTier && (!isPet || petTier != wantTier)) continue;

                        bool free = _cosmeticsDrops.Free(c, d);
                        bool owned = free || save.Cosmetics.Contains(c.Hash);
                        if (filter == "owned" && !owned) continue;
                        if (filter == "missing" && owned) continue;

                        string? srcId = _cosmeticsDrops.SourceOf(c, d);
                        if (!MatchesSource(srcId)) continue;

                        var srcObj = _cosmeticsDrops.SourceById(srcId);
                        string srcLabel = srcObj?.Label ?? (srcId ?? "");
                        if (!string.IsNullOrEmpty(q)
                            && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                            continue;

                        string? thematicBonus = isPet && p.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                            ? srcObj.Label
                            : null;

                        totalMatched++;
                        bool isUtility = CosmeticsDropsEngine.IsUtilityCatalogEntry(c);
                        if (!isUtility ? items.Count < limit : (items.Count + utilityItems.Count) < limit)
                        {
                            var dto = new
                            {
                                Type = "cosmetic",
                                c.Hash,
                                Row = 0,
                                c.Name,
                                c.Kind,
                                c.Value,
                                Source = srcId ?? "",
                                SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                                // Admin actions and filters use saved progress even when MTX is open to everyone.
                                Owned = owned,
                                Available = !d.Enabled || owned,
                                Free = free,
                                IsPet = isPet,
                                PetTier = petTier,
                                PetTierName = petTier > 0 ? PetAutoLootEngine.PetTierName(petTier, false) : "",
                                ThematicLeague = thematicBonus,
                            };
                            if (isUtility) utilityItems.Add(dto);
                            else items.Add(dto);
                        }
                    }
                }

                if (petTierFilter is null && filter is "all" or "owned" or "missing" or "hideouts")
                {
                    var coreRows = _cosmeticsDrops.ReadCoreUnlockedHideoutRows(account);
                    foreach (var h in _cosmeticsDrops.Hideouts)
                    {
                        bool free = _cosmeticsDrops.IsHideoutFree(h, d);
                        bool owned = _cosmeticsDrops.IsHideoutOwnedLocked(account, h, save, d, coreRows);
                        if (filter == "owned" && !owned) continue;
                        if (filter == "missing" && owned) continue;

                        string? srcId = _cosmeticsDrops.ResolveSource(h.Source, d);
                        if (!MatchesSource(srcId)) continue;

                        string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                        if (!string.IsNullOrEmpty(q)
                            && !h.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                            continue;

                        bool inDropPool = _cosmeticsDrops.Locked(h, d);
                        string effectiveSourceLabel = free
                            ? "Always owned"
                            : !inDropPool && !_cosmeticsDrops.IsMtxHideoutRow(h.Row)
                                ? "In-game discovery"
                                : (srcLabel.Length > 0 ? srcLabel : "Random / Box");

                        totalMatched++;
                        if (items.Count < limit)
                        {
                            items.Add(new
                            {
                                Type = "hideout",
                                Hash = 0u,
                                h.Row,
                                h.Name,
                                Kind = "Hideout",
                                h.Value,
                                Source = srcId ?? "",
                                SourceLabel = effectiveSourceLabel,
                                // Admin actions and filters use saved + core hideout progress.
                                Owned = owned,
                                Available = (!d.Enabled && _cosmeticsDrops.IsMtxHideoutRow(h.Row)) || owned,
                                Free = free,
                                IsPet = false,
                                PetTier = 0,
                                PetTierName = "",
                                ThematicLeague = (string?)null,
                            });
                        }
                    }
                }

                foreach (var u in utilityItems)
                {
                    if (items.Count >= limit) break;
                    items.Add(u);
                }
            }

            await WriteJsonAsync(ctx, 200, new
            {
                Account = account,
                DropsEnabled = d.Enabled,
                Stats = new
                {
                    stats.OwnedCosmetics,
                    stats.TotalCosmetics,
                    stats.OwnedHideouts,
                    stats.TotalHideouts,
                    stats.OwnedPets,
                    stats.TotalPets,
                    EstimatedTier = tier.Tier,
                    tier.IsOnline,
                    AutoLootEnabled = _petAutoLoot.Cfg.Enabled,
                },
                TotalMatched = totalMatched,
                Items = items,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/cosmetics/account/action")
        {
            var req = await ReadJsonAsync<CosmeticAccountActionRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account) || string.IsNullOrWhiteSpace(req.Action))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Account and Action are required" }).ConfigureAwait(false);
                return true;
            }

            string acc = req.Account.Trim();
            string act = req.Action.Trim().ToLowerInvariant();
            bool ok = true;
            switch (act)
            {
                case "grant":
                    ok = string.Equals(req.Type, "hideout", StringComparison.OrdinalIgnoreCase)
                        ? _cosmeticsDrops.AdminGrantHideout(acc, req.Row)
                        : _cosmeticsDrops.AdminGrantCosmetic(acc, req.Hash);
                    break;
                case "revoke":
                    ok = string.Equals(req.Type, "hideout", StringComparison.OrdinalIgnoreCase)
                        ? _cosmeticsDrops.AdminRevokeHideout(acc, req.Row)
                        : _cosmeticsDrops.AdminRevokeCosmetic(acc, req.Hash);
                    break;
                case "grant_all":
                    _cosmeticsDrops.AdminGrantAll(acc);
                    break;
                case "reset":
                    _cosmeticsDrops.AdminResetAccount(acc);
                    break;
                default:
                    await WriteJsonAsync(ctx, 400, new { Error = $"Unknown action '{req.Action}'" }).ConfigureAwait(false);
                    return true;
            }

            var stats = _cosmeticsDrops.GetAccountStats(acc);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = ok,
                Account = acc,
                Stats = new
                {
                    stats.OwnedCosmetics,
                    stats.TotalCosmetics,
                    stats.OwnedHideouts,
                    stats.TotalHideouts,
                    stats.OwnedPets,
                    stats.TotalPets,
                    EstimatedTier = _petAutoLoot.EstimateTierForAccount(acc),
                },
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    List<string> GatherAllCosmeticAccounts()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var (authAccs, _, _) = _access.ReadAuthDbAccounts();
        foreach (string a in authAccs) set.Add(a);
        foreach (string a in _cosmeticsDrops.ListSavedAccounts()) set.Add(a);
        return [.. set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    List<string> GatherPortalCosmeticAccounts() =>
        GatherAllCosmeticAccounts()
            .Where(a => !(_moderation?.IsAccountHiddenFromPortal(a) == true))
            .ToList();

    // ---- Public Read-Only Portal Cosmetics APIs (GET only, safe for isolated port 7076) -------

    object BuildPortalCosmeticsAccountsPayload()
    {
        var snap = _state.Current.Cosmetics;
        var d = snap.Drops;
        var p = snap.Pets;
        var tiers = (p.Tiers is { Count: >= 5 } ? p.Tiers : PetAutoLootConfig.DefaultTiers()).Select(t => new
        {
            t.Tier,
            t.MinPetValue,
            t.MinOwnedPets,
            t.Range,
            t.SpeedMultiplier,
            t.AllowInstant,
            Categories = PetAutoLootEngine.ListEnabledCategories(t),
        }).ToList();

        return new
        {
            Accounts = GatherPortalCosmeticAccounts(),
            Rules = new
            {
                DropsEnabled = d.Enabled,
                DropMode = d.Mode,
                ScaleWithIiq = d.ScaleWithIiq,
                TargetUberBoss = d.TargetUberBoss,
                TargetPinnacle = d.TargetPinnacle,
                TargetMapBoss = d.TargetMapBoss,
                TargetRare = d.TargetRare,
                TargetStrongbox = d.TargetStrongbox,
                FirstPetBoost = new
                {
                    d.FirstPetBoost.Enabled,
                    d.FirstPetBoost.TargetPetCount,
                    d.FirstPetBoost.BossChanceOneIn,
                    d.FirstPetBoost.RareChanceOneIn,
                    d.FirstPetBoost.StrongboxChanceOneIn,
                },
                PetsEnabled = p.Enabled,
                ProgressionMode = p.ProgressionMode,
                PickupMode = p.PickupMode,
                ParallelDualPets = p.ParallelDualPets,
                IgnoreScrollsByDefault = p.IgnoreScrollsByDefault,
                ThematicBonusEnabled = p.ThematicBonusEnabled,
                ThematicRangeBonusPct = p.ThematicRangeBonusPct,
                ThematicSpeedBonusPct = p.ThematicSpeedBonusPct,
                FreeMode = new
                {
                    p.FreeMode.Range,
                    p.FreeMode.SpeedMultiplier,
                    p.FreeMode.AllowInstant,
                    Categories = PetAutoLootEngine.ListEnabledCategories(p.FreeMode),
                },
                Tiers = tiers,
            },
        };
    }

    readonly object collectionGate = new();
    BalanceSnapshot? collectionState;
    object[]? collectionItems;
    string collectionVersion = "";

    object BuildPortalCosmeticsTrackerPayload(HttpListenerContext ctx)
    {
        if (ctx.Request.QueryString["view"] == "collection")
        {
            var state = _state.Current;
            var config = state.Cosmetics;
            var pCfg = config.Pets;
            string selected = GatherPortalCosmeticAccounts().FirstOrDefault(a =>
                string.Equals(a, ctx.Request.QueryString["account"], StringComparison.OrdinalIgnoreCase)) ?? "";
            var collection = _cosmeticsDrops.ReadPortalCollection(selected);
            var petTiers = (pCfg.Tiers is { Count: >= 5 } ? pCfg.Tiers : PetAutoLootConfig.DefaultTiers())
                .Where(t => t.Tier >= 1)
                .Select(t => new
                {
                    t.Tier,
                    t.MinPetValue,
                    t.MinOwnedPets,
                    t.Range,
                    t.SpeedMultiplier,
                    t.AllowInstant,
                    Categories = PetAutoLootEngine.ListEnabledCategories(t),
                }).ToList();

            object MakeCosmeticDto(CosmeticEntry c)
            {
                bool isPet = CosmeticsDropsEngine.IsPet(c);
                int petTier = isPet ? PetAutoLootEngine.ComputePetTierForValue(c.Value, pCfg) : 0;
                string? srcId = _cosmeticsDrops.SourceOf(c, config.Drops);
                var srcObj = _cosmeticsDrops.SourceById(srcId);
                string srcLabel = srcObj?.Label ?? (srcId ?? "");
                bool free = _cosmeticsDrops.Free(c, config.Drops);
                string? thematic = isPet && pCfg.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                    ? srcObj.Label
                    : null;
                return new
                {
                    c.Name,
                    c.Kind,
                    c.Value,
                    Free = free,
                    Id = "c" + c.Hash,
                    IsPet = isPet,
                    PetTier = petTier,
                    PetTierName = petTier > 0 ? PetAutoLootEngine.PetTierName(petTier, false) : "",
                    Source = srcId ?? "",
                    SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                    ThematicLeague = thematic,
                };
            }

            object MakeHideoutDto(HideoutEntry h)
            {
                string? srcId = _cosmeticsDrops.ResolveSource(h.Source, config.Drops);
                string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                bool free = _cosmeticsDrops.IsHideoutFree(h, config.Drops);
                bool inDropPool = _cosmeticsDrops.Locked(h, config.Drops);
                string effectiveSourceLabel = free
                    ? "Always owned"
                    : !inDropPool && !_cosmeticsDrops.IsMtxHideoutRow(h.Row)
                        ? "In-game discovery"
                        : (srcLabel.Length > 0 ? srcLabel : "Random / Box");
                return new
                {
                    h.Name,
                    Kind = "Hideout",
                    h.Value,
                    Free = free,
                    Id = "h" + h.Row,
                    IsPet = false,
                    PetTier = 0,
                    PetTierName = "",
                    Source = srcId ?? "",
                    SourceLabel = effectiveSourceLabel,
                    ThematicLeague = (string?)null,
                };
            }

            object[]? items;
            string version;
            lock (collectionGate)
            {
                if (!ReferenceEquals(collectionState, state))
                {
                    collectionItems = _cosmeticsDrops.Cosmetics
                        .Where(c => !CosmeticsDropsEngine.IsUtilityCatalogEntry(c))
                        .Select(MakeCosmeticDto)
                        .Concat(_cosmeticsDrops.Hideouts.Select(MakeHideoutDto))
                        .Concat(_cosmeticsDrops.Cosmetics.Where(CosmeticsDropsEngine.IsUtilityCatalogEntry)
                            .Select(MakeCosmeticDto)).ToArray();
                    collectionVersion = Guid.NewGuid().ToString("N");
                    collectionState = state;
                }
                version = collectionVersion;
                items = ctx.Request.QueryString["catalog"] == version ? null : collectionItems;
            }
            return new
            {
                Account = selected,
                Catalog = version,
                Items = items,
                Saved = collection.Cosmetics.Select(id => "c" + id)
                    .Concat(collection.Hideouts.Select(id => "h" + id)).ToArray(),
                DropsEnabled = config.Drops.Enabled,
                PetsEnabled = pCfg.Enabled,
                ProgressionMode = pCfg.ProgressionMode,
                FreeMode = new
                {
                    pCfg.FreeMode.Range,
                    pCfg.FreeMode.SpeedMultiplier,
                    pCfg.FreeMode.AllowInstant,
                    Categories = PetAutoLootEngine.ListEnabledCategories(pCfg.FreeMode),
                },
                PetTiers = petTiers,
            };
        }

        string requestedAccount = (ctx.Request.QueryString["account"] ?? "").Trim();
        string account = GatherPortalCosmeticAccounts().FirstOrDefault(a =>
            string.Equals(a, requestedAccount, StringComparison.OrdinalIgnoreCase)) ?? "";
        string filter = (ctx.Request.QueryString["filter"] ?? "all").Trim().ToLowerInvariant();
        string sourceFilter = (ctx.Request.QueryString["source"] ?? "").Trim().ToLowerInvariant();
        string q = (ctx.Request.QueryString["q"] ?? "").Trim();
        int? petTierFilter = int.TryParse(ctx.Request.QueryString["petTier"], out int ptf) && ptf is >= 1 and <= 4 ? ptf : null;
        int page = int.TryParse(ctx.Request.QueryString["page"], out int pg) ? Math.Max(1, pg) : 1;
        const int pageSize = 60;

        var d = _state.Current.Cosmetics.Drops;
        var p = _state.Current.Cosmetics.Pets;
        bool hasAccount = !string.IsNullOrWhiteSpace(account);
        var save = _cosmeticsDrops.ReadPortalCollection(account);
        (int OwnedCosmetics, int TotalCosmetics, int OwnedHideouts, int TotalHideouts, int OwnedPets, int TotalPets) stats = hasAccount
            ? _cosmeticsDrops.GetAccountStats(account, save)
            : (0, _cosmeticsDrops.Cosmetics.Count(c => !_cosmeticsDrops.Free(c, d)), 0, _cosmeticsDrops.Hideouts.Count(h => !_cosmeticsDrops.IsHideoutFree(h, d)), 0, _cosmeticsDrops.Cosmetics.Count(CosmeticsDropsEngine.IsPet));
        (int Tier, bool IsOnline, PetTierConfig TierConfig, IReadOnlyList<string> WornPetNames, List<string> UnlockedCategories) tierSummary = hasAccount
            ? _petAutoLoot.GetAccountTierSummary(account, save)
            : (0, false, (p.Tiers is { Count: >= 5 } ? p.Tiers[0] : PetAutoLootConfig.DefaultTiers()[0]), (IReadOnlyList<string>)[], new List<string>());

        // Source progress counts
        var srcTotal = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var srcOwned = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var allMatched = new List<object>();
        var utilityMatched = new List<object>();

        lock (save)
        {
            foreach (var c in _cosmeticsDrops.Cosmetics)
            {
                bool free = _cosmeticsDrops.Free(c, d);
                bool owned = free || (hasAccount && save.Cosmetics.Contains(c.Hash));
                string? srcId = _cosmeticsDrops.SourceOf(c, d);

                if (_cosmeticsDrops.Droppable(c, d) && !string.IsNullOrWhiteSpace(srcId))
                {
                    srcTotal[srcId] = srcTotal.GetValueOrDefault(srcId) + 1;
                    if (owned) srcOwned[srcId] = srcOwned.GetValueOrDefault(srcId) + 1;
                }

                if (filter == "hideouts") continue;
                bool isPet = CosmeticsDropsEngine.IsPet(c);
                if (filter == "pets" && !isPet) continue;
                if (filter == "owned" && !owned) continue;
                if (filter == "missing" && owned) continue;

                if (!string.IsNullOrEmpty(sourceFilter) && !string.Equals(srcId, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var srcObj = _cosmeticsDrops.SourceById(srcId);
                string srcLabel = srcObj?.Label ?? (srcId ?? "");
                if (!string.IsNullOrEmpty(q)
                    && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;

                int petTier = isPet ? PetAutoLootEngine.ComputePetTierForValue(c.Value, p) : 0;
                if (petTierFilter is int wantTier && (!isPet || petTier != wantTier)) continue;
                string? thematicBonus = isPet && p.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                    ? srcObj.Label
                    : null;

                var dto = new
                {
                    Type = "cosmetic",
                    c.Name,
                    c.Kind,
                    c.Value,
                    Source = srcId ?? "",
                    SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                    Owned = owned,
                    Free = free,
                    IsPet = isPet,
                    PetTier = petTier,
                    PetTierName = petTier > 0 ? PetAutoLootEngine.PetTierName(petTier, false) : "",
                    ThematicLeague = thematicBonus,
                };
                if (CosmeticsDropsEngine.IsUtilityCatalogEntry(c)) utilityMatched.Add(dto);
                else allMatched.Add(dto);
            }

            var coreRows = hasAccount ? _cosmeticsDrops.ReadCoreUnlockedHideoutRows(account) : [];
            foreach (var h in _cosmeticsDrops.Hideouts)
            {
                bool free = _cosmeticsDrops.IsHideoutFree(h, d);
                bool inDropPool = _cosmeticsDrops.Locked(h, d);
                bool owned = free || (hasAccount && _cosmeticsDrops.IsHideoutOwnedLocked(account, h, save, d, coreRows));
                string? srcId = _cosmeticsDrops.ResolveSource(h.Source, d);

                if (inDropPool && !string.IsNullOrWhiteSpace(srcId))
                {
                    srcTotal[srcId] = srcTotal.GetValueOrDefault(srcId) + 1;
                    if (owned) srcOwned[srcId] = srcOwned.GetValueOrDefault(srcId) + 1;
                }

                if (petTierFilter is not null) continue;
                if (filter is not ("all" or "owned" or "missing" or "hideouts")) continue;
                if (filter == "owned" && !owned) continue;
                if (filter == "missing" && owned) continue;
                if (!string.IsNullOrEmpty(sourceFilter) && !string.Equals(srcId, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                if (!string.IsNullOrEmpty(q)
                    && !h.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;

                string effectiveSourceLabel = free
                    ? "Always owned"
                    : !inDropPool && !_cosmeticsDrops.IsMtxHideoutRow(h.Row)
                        ? "In-game discovery"
                        : (srcLabel.Length > 0 ? srcLabel : "Random / Box");

                allMatched.Add(new
                {
                    Type = "hideout",
                    h.Name,
                    Kind = "Hideout",
                    h.Value,
                    Source = srcId ?? "",
                    SourceLabel = effectiveSourceLabel,
                    Owned = owned,
                    Free = free,
                    IsPet = false,
                    PetTier = 0,
                    ThematicLeague = (string?)null,
                });
            }

            allMatched.AddRange(utilityMatched);
        }

        var sourcesOut = _cosmeticsDrops.Sources
            .Where(s => srcTotal.GetValueOrDefault(s.Id) > 0)
            .Select(s => new
            {
                s.Id,
                s.Label,
                s.Kind,
                Owned = srcOwned.GetValueOrDefault(s.Id),
                Total = srcTotal.GetValueOrDefault(s.Id),
            })
            .ToList();

        int totalMatched = allMatched.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalMatched / (double)pageSize));
        if (page > totalPages) page = totalPages;
        var pageItems = allMatched.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new
        {
            Account = account,
            DropsEnabled = d.Enabled,
            HasAccount = hasAccount,
            Stats = new
            {
                stats.OwnedCosmetics,
                stats.TotalCosmetics,
                stats.OwnedHideouts,
                stats.TotalHideouts,
                stats.OwnedPets,
                stats.TotalPets,
                Tier = tierSummary.Tier,
                IsOnline = tierSummary.IsOnline,
                WornPets = tierSummary.WornPetNames,
                TierRange = tierSummary.TierConfig.Range,
                TierSpeed = tierSummary.TierConfig.SpeedMultiplier,
                UnlockedCategories = tierSummary.UnlockedCategories,
            },
            Sources = sourcesOut,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            TotalMatched = totalMatched,
            Items = pageItems,
        };
    }

    sealed record CosmeticAccountActionRequest(string Account, string Action, string? Type = null, uint Hash = 0, int Row = 0);
}
