using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal CosmeticOutfitsService? Outfits { get; set; }

    async Task HandleOutfitAsync(StudioHttpContext ctx, string method, string path)
    {
        ctx.Response.Headers["Cache-Control"] = "no-store";
        try
        {
            if (!IsLocalRequest(ctx) || !CheckAuthorization(ctx).Authorized) throw new StudioOperationError(403);
            if (_v14Engine is not { IsDisposed: false, Inspect: { } inspector } || Outfits is not { Enabled: true } service)
                throw new StudioOperationError(503);
            if (ctx.Request.QueryString.Count != 0) throw new StudioOperationError(400);
            string action = path == "/api/cosmetics/outfits" ? "list" : path["/api/cosmetics/outfits/".Length..];
            if (action is not ("list" or "link" or "unlink" or "save" or "wear" or "preview" or "import" or "export" or "delete"))
                throw new StudioOperationError(404);
            if (method != (action == "list" ? "GET" : "POST")) throw new StudioOperationError(405);
            var session = PrivateSession(ctx, inspector);
            string name = "", code = "";
            if (method == "POST")
            {
                if (ctx.Request.Headers["X-BS-Outfit"] != "1") throw new StudioOperationError(403);
                if (ctx.Request.ContentLength64 is < 1 or > 4096) throw new StudioOperationError(413);
                var (valid, large, bytes) = await ReadV14BodyBytesAsync(ctx);
                if (!valid || large || !V14JsonStrict.TryParseStrictObject(bytes, out var body, out _))
                    throw new StudioOperationError(400);
                Exact(body, action switch { "unlink" => [], "link" => ["code"], "import" => ["name", "code"], _ => ["name"] });
                if (body.TryGetProperty("name", out _)) name = TextField(body, "name");
                if (body.TryGetProperty("code", out _)) code = TextField(body, "code");
            }
            var data = await service.Browser(session, action, name, code);
            await WriteJsonAsync(ctx, 200, new { Ok = true, Data = data });
        }
        catch (Exception ex)
        {
            var (status, code) = ex switch
            {
                CosmeticOutfitsService.Rejected r => (r.Reason switch
                {
                    "forbidden" or "link" => 403, "missing" => 404, "player" or "changed" or "busy" or "exists" or "quota" => 409,
                    "restored" or "sync" or "write" or "storage" or "catalog" => 503, _ => 422
                }, r.Reason),
                StudioOperationError err => (err.Status, err.Status switch
                {
                    403 => "forbidden", 405 => "method", 503 => "unavailable", 413 => "size", _ => "invalid"
                }),
                InvalidOperationException or InvalidDataException => (400, "invalid"),
                _ => (500, "storage")
            };
            await WriteJsonAsync(ctx, status, new { Ok = false, Code = code });
        }
    }

    object BuildCosmeticsCatalogMeta(CosmeticsPetsConfig cfg)
    {
        var d = cfg.Drops ?? new CosmeticDropsConfig();
        var p = cfg.Pets ?? new PetAutoLootConfig();
        var summary = _cosmeticsDrops.ComputeCatalogTierSummary(d, p);
        var sources = _cosmeticsDrops.Sources.Select(s => new
        {
            s.Id,
            s.Label,
            s.Kind,
            s.Fallback,
        }).ToList();

        var kindList = _cosmeticsDrops.Cosmetics
            .Where(c => !c.IsFakeMysteryBox)
            .Select(c => c.Kind)
            .Append("Hideout")
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var kindIdx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < kindList.Length; i++) kindIdx[kindList[i]] = i;

        var tagList = _cosmeticsDrops.ShopTags;
        var tagIdx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < tagList.Count; i++) tagIdx[tagList[i].Id] = i;

        var grpIdx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < CosmeticTierUtil.PricelessGroupKeys.Length; i++)
            grpIdx[CosmeticTierUtil.PricelessGroupKeys[i]] = i;

        // Compact grouped buckets for zero-latency live tier & % recalculation in the Admin UI.
        // Flags bitmask: 1=isPet, 2=isHideout, 4=isBox, 8=isDroppableBase, 16=isServiceExcluded
        var buckets = new Dictionary<(int Value, int Kind, int Tag, int Group, int Flags), int>();
        var overriddenMeta = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        var itemOverrides = d.TierSystem?.ItemOverrides;

        foreach (var c in _cosmeticsDrops.Cosmetics)
        {
            if (c.IsFakeMysteryBox) continue;
            bool isBox = _cosmeticsDrops.IsMysteryBox(c);
            bool isPet = CosmeticsDropsEngine.IsPet(c) && (!CosmeticsDropsEngine.IsExpiredPet(c) || d.AllowExpiredPets);
            bool isService = !isBox && _cosmeticsDrops.IsServiceExcluded(c, d, out _);
            bool kindZeroWeight = (c.Kind == "Consumable" && d.ConsumableWeight <= 0)
                || (c.Kind is "Social Frame" or "Portrait" && d.PortraitWeight <= 0);
            bool dropBase = !isBox && !_cosmeticsDrops.Free(c, d) && !isService && !kindZeroWeight;
            int flags = (isPet ? 1 : 0) | (isBox ? 4 : 0) | (dropBase ? 8 : 0) | (isService ? 16 : 0);
            int kId = kindIdx.GetValueOrDefault(c.Kind, -1);
            int tId = c.ShopTagId.Length > 0 ? tagIdx.GetValueOrDefault(c.ShopTagId, -1) : -1;
            int gId = grpIdx.GetValueOrDefault(c.ShopTagGroup, grpIdx["unknown"]);

            string key = "c" + c.Hash;
            if (itemOverrides is not null && itemOverrides.ContainsKey(key))
            {
                overriddenMeta[key] = new { Value = c.Value, Kind = c.Kind, ShopTagId = c.ShopTagId, ShopTagGroup = c.ShopTagGroup, Flags = flags };
            }
            var bk = (c.Value, kId, tId, gId, flags);
            buckets[bk] = buckets.GetValueOrDefault(bk) + 1;
        }

        int hoKindId = kindIdx.GetValueOrDefault("Hideout", -1);
        int unkGrpId = grpIdx["unknown"];
        foreach (var h in _cosmeticsDrops.Hideouts)
        {
            bool dropBase = h.Kind == "bought" ? d.LockBoughtHideouts : d.LockFoundHideouts;
            int flags = 2 | (dropBase ? 8 : 0);
            string key = "h" + h.Row;
            if (itemOverrides is not null && itemOverrides.ContainsKey(key))
            {
                overriddenMeta[key] = new { Value = h.Value, Kind = "Hideout", ShopTagId = "", ShopTagGroup = "unknown", Flags = flags };
            }
            var bk = (h.Value, hoKindId, -1, unkGrpId, flags);
            buckets[bk] = buckets.GetValueOrDefault(bk) + 1;
        }

        int[][] previewBuckets = [.. buckets.Select(kv => new[] { kv.Key.Value, kv.Key.Kind, kv.Key.Tag, kv.Key.Group, kv.Key.Flags, kv.Value })];

        int[] petValues = [.. _cosmeticsDrops.Cosmetics
            .Where(c => CosmeticsDropsEngine.IsPet(c) && !CosmeticsDropsEngine.IsExpiredPet(c))
            .Select(c => c.Value)];

        var boxesOut = _cosmeticsDrops.MysteryBoxes
            .Select(mb =>
            {
                var entry = _cosmeticsDrops.ByHash.GetValueOrDefault(mb.Hash);
                var res = entry is not null
                    ? _cosmeticsDrops.ResolveCosmeticTier(entry, d, p)
                    : new ResolvedCosmeticTier(d.MysteryBoxes?.DefaultBoxTier ?? 2, false, "box_default", "MysteryBoxes", false, false);
                string key = "c" + mb.Hash;
                string ov = d.TierSystem?.ItemOverrides?.GetValueOrDefault(key, "") ?? "";
                return new
                {
                    Id = key,
                    mb.Hash,
                    mb.Name,
                    IconArt = IconCatalog.ForCosmetic(mb.Name),
                    mb.BoxId,
                    Tier = res.Tier,
                    TierLabel = res.TierLabel,
                    Excluded = res.Excluded,
                    Origin = res.Origin,
                    ManualOverride = ov,
                };
            })
            .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        int[] petMinPrices = p.Profiles is { Count: CosmeticTierUtil.TierCount }
            ? [.. p.Profiles.Select(pr => pr.MinPrice >= 0 ? pr.MinPrice : PetAutoLootConfig.DefaultPetMinPrices[pr.Tier ?? 6])]
            : [.. PetAutoLootConfig.DefaultPetMinPrices];

        return new
        {
            summary.TotalCatalog,
            summary.TotalCosmetics,
            summary.TotalHideouts,
            summary.TotalPets,
            summary.TotalMysteryBoxes,
            summary.TotalPriceless,
            summary.BoughtUniformHideoutCount,
            PetValues = petValues,
            PetMinPrices = petMinPrices,
            PetTierCounts = summary.PetTierCounts,
            AutoDepositTelemetry = _petAutoLoot?.GetAutoDepositTelemetry(),
            TierSummary = new
            {
                summary.AllTierCounts,
                summary.ExcludedCount,
                summary.DroppableTierCounts,
                summary.PetTierCounts,
                summary.HideoutTierCounts,
                summary.BoxTierCounts,
                summary.TierDropChancesPct,
                summary.PricelessGroupCounts,
            },
            Kinds = kindList,
            ShopTags = tagList.Select(st => new { st.Id, st.Name, st.Group, st.TotalCount, st.PricelessCount }).ToList(),
            PricelessGroups = CosmeticTierUtil.PricelessGroupKeys,
            PreviewBuckets = previewBuckets,
            OverriddenMeta = overriddenMeta,
            MysteryBoxes = boxesOut,
            Sources = sources,
        };
    }

    static bool TryParseTierFilter(string? raw, out int? tier, out bool onlyExcluded)
    {
        tier = null;
        onlyExcluded = false;
        if (string.IsNullOrWhiteSpace(raw)) return true;
        string s = raw.Trim();
        if (string.Equals(s, "all", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, CosmeticTierUtil.ExcludeValue, StringComparison.OrdinalIgnoreCase)
            || string.Equals(s, "excluded", StringComparison.OrdinalIgnoreCase))
        {
            onlyExcluded = true;
            return true;
        }
        if (CosmeticTierUtil.TryParseTier(s, out int t))
        {
            tier = t;
            return true;
        }
        return false;
    }

    async Task<bool> TryHandleCosmeticsApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path == "/api/cosmetics/outfits" || path.StartsWith("/api/cosmetics/outfits/", StringComparison.Ordinal))
        {
            await HandleOutfitAsync(ctx, method, path);
            return true;
        }
        if (method == "GET" && path == "/api/cosmetics/config")
        {
            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = snap.Cosmetics,
                Catalog = BuildCosmeticsCatalogMeta(snap.Cosmetics),
                Accounts = GatherAllCosmeticAccounts(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/cosmetics/catalog")
        {
            string scope = (ctx.Request.QueryString["scope"] ?? "all").Trim().ToLowerInvariant();
            string tierRaw = (ctx.Request.QueryString["tier"] ?? "all").Trim();
            string shopTag = (ctx.Request.QueryString["shopTag"] ?? "").Trim();
            string kindFilter = (ctx.Request.QueryString["kind"] ?? "").Trim();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            int page = int.TryParse(ctx.Request.QueryString["page"], out int pg) ? Math.Max(1, pg) : 1;
            int pageSize = int.TryParse(ctx.Request.QueryString["pageSize"], out int ps) ? Math.Clamp(ps, 10, 100) : 50;

            TryParseTierFilter(tierRaw, out int? tierFilter, out bool onlyExcluded);

            var d = _state.Current.Cosmetics.Drops;
            var p = _state.Current.Cosmetics.Pets;
            var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
            var matched = new List<object>();

            bool MatchesTier(ResolvedCosmeticTier res)
            {
                if (onlyExcluded) return res.Excluded;
                if (tierFilter is int want) return !res.Excluded && res.Tier == want;
                return true;
            }

            bool MatchesShopTag(string tagId, string group)
            {
                if (string.IsNullOrEmpty(shopTag)) return true;
                if (shopTag.StartsWith('@'))
                    return string.Equals(group, shopTag[1..], StringComparison.OrdinalIgnoreCase);
                return string.Equals(tagId, shopTag, StringComparison.OrdinalIgnoreCase);
            }

            if (scope != "hideouts")
            {
                foreach (var c in _cosmeticsDrops.Cosmetics)
                {
                    if (c.IsFakeMysteryBox) continue;
                    bool isBox = _cosmeticsDrops.IsMysteryBox(c);
                    bool isPet = CosmeticsDropsEngine.IsPet(c);
                    string key = "c" + c.Hash;
                    string manualOv = ts.ItemOverrides?.GetValueOrDefault(key, "") ?? "";

                    if (scope == "pets" && !isPet) continue;
                    if (scope == "boxes" && !isBox) continue;
                    if (scope == "priceless" && (c.Value > 0 || isBox)) continue;
                    if (scope == "overridden" && manualOv.Length == 0) continue;

                    if (!string.IsNullOrEmpty(kindFilter) && !c.Kind.Equals(kindFilter, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!MatchesShopTag(c.ShopTagId, c.ShopTagGroup)) continue;

                    var res = _cosmeticsDrops.ResolveCosmeticTier(c, d, p);
                    if (!MatchesTier(res)) continue;

                    string? srcId = _cosmeticsDrops.SourceOf(c, d);
                    string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                    if (!string.IsNullOrEmpty(q)
                        && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !c.ShopTagId.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !c.ShopTagName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                        continue;

                    matched.Add(new
                    {
                        Id = key,
                        Type = isBox ? "box" : "cosmetic",
                        c.Hash,
                        Row = 0,
                        c.Name,
                        IconArt = IconCatalog.ForCosmetic(c.Name),
                        c.Kind,
                        c.Value,
                        c.ShopTagId,
                        c.ShopTagName,
                        c.ShopTagGroup,
                        Source = srcId ?? "",
                        SourceLabel = isBox ? "Mystery Box" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                        Tier = res.Tier,
                        TierLabel = res.TierLabel,
                        res.Excluded,
                        res.Origin,
                        res.OriginDetail,
                        res.IsUncertain,
                        res.SameBaseHint,
                        ManualOverride = manualOv,
                        IsMysteryBox = isBox,
                        IsPet = isPet,
                        Droppable = isBox ? !res.Excluded : _cosmeticsDrops.Droppable(c, d, p),
                    });
                }
            }

            if (scope is "all" or "hideouts" or "overridden"
                && (string.IsNullOrEmpty(kindFilter) || kindFilter.Equals("Hideout", StringComparison.OrdinalIgnoreCase))
                && string.IsNullOrEmpty(shopTag))
            {
                foreach (var h in _cosmeticsDrops.Hideouts)
                {
                    string key = "h" + h.Row;
                    string manualOv = ts.ItemOverrides?.GetValueOrDefault(key, "") ?? "";
                    if (scope == "overridden" && manualOv.Length == 0) continue;

                    var res = _cosmeticsDrops.ResolveHideoutTier(h, d);
                    if (!MatchesTier(res)) continue;

                    string? srcId = _cosmeticsDrops.ResolveSource(h.Source, d);
                    string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                    if (!string.IsNullOrEmpty(q)
                        && !h.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !"Hideout".Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                        continue;

                    matched.Add(new
                    {
                        Id = key,
                        Type = "hideout",
                        Hash = 0u,
                        h.Row,
                        h.Name,
                        IconArt = IconCatalog.ForCosmetic(h.Name),
                        Kind = "Hideout",
                        h.Value,
                        ShopTagId = "",
                        ShopTagName = "",
                        ShopTagGroup = "unknown",
                        Source = srcId ?? "",
                        SourceLabel = h.Kind == "bought" ? "Shop Hideout" : (srcLabel.Length > 0 ? srcLabel : "In-game discovery"),
                        Tier = res.Tier,
                        TierLabel = res.TierLabel,
                        res.Excluded,
                        res.Origin,
                        res.OriginDetail,
                        res.IsUncertain,
                        res.SameBaseHint,
                        ManualOverride = manualOv,
                        IsMysteryBox = false,
                        IsPet = false,
                        Droppable = _cosmeticsDrops.Locked(h, d),
                    });
                }
            }

            int totalMatched = matched.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalMatched / (double)pageSize));
            if (page > totalPages) page = totalPages;
            var pageItems = matched.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                TotalMatched = totalMatched,
                Page = page,
                PageSize = pageSize,
                TotalPages = totalPages,
                Items = pageItems,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/cosmetics/save")
        {
            var req = await ReadJsonAsync<CosmeticsPetsConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid cosmetics config payload" }).ConfigureAwait(false);
                return true;
            }
            if (req.Pets is { } pets && (pets.PickupDelaySeconds is < 0 or > 10 || !double.IsFinite(pets.PickupDelaySeconds)
                || pets.MapFilter is { MinMapTier: < 1 or > 16 }
                || pets.ItemRules is { } rules && (rules.Count > PetAutoLootConfig.MaxItemRules
                    || rules.Any(pair => !PetAutoLootConfig.ValidRule(pair.Key, pair.Value))
                    || PetAutoLootConfig.NormalizeRules(rules).Count != rules.Count)))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid pickup delay, map tier or item rules.", Code = "pet_rules_invalid" });
                return true;
            }
            _state.SetCosmeticsConfig(req);
            var saved = _state.Current.Cosmetics;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = saved,
                Catalog = BuildCosmeticsCatalogMeta(saved),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/cosmetics/reset")
        {
            _state.ResetAllCosmetics();
            var fresh = _state.Current.Cosmetics;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = fresh,
                Catalog = BuildCosmeticsCatalogMeta(fresh),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/cosmetics/accounts")
        {
            await WriteJsonAsync(ctx, 200, new { Ok = true, Accounts = GatherAllCosmeticAccounts() }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/cosmetics/account")
        {
            string account = (ctx.Request.QueryString["name"] ?? "").Trim();
            if (string.IsNullOrWhiteSpace(account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account name is required" }).ConfigureAwait(false);
                return true;
            }

            string filter = (ctx.Request.QueryString["filter"] ?? "all").Trim().ToLowerInvariant();
            string sourceFilter = (ctx.Request.QueryString["source"] ?? "").Trim().ToLowerInvariant();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            string tierQuery = (ctx.Request.QueryString["tier"] ?? ctx.Request.QueryString["petTier"] ?? "").Trim();
            TryParseTierFilter(tierQuery, out int? tierFilter, out bool onlyExcluded);
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int lim) ? Math.Clamp(lim, 20, 300) : 120;

            var d = _state.Current.Cosmetics.Drops;
            var p = _state.Current.Cosmetics.Pets;
            var save = _cosmeticsDrops.SaveOfAccount(account);
            var stats = _cosmeticsDrops.GetAccountStats(account);
            var tierSummary = _petAutoLoot.GetAccountTierSummary(account);
            int ownedBoxes = _cosmeticsDrops.CountOwnedBoxes(account);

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
                        if (c.IsFakeMysteryBox) continue;
                        bool isBox = _cosmeticsDrops.IsMysteryBox(c);
                        bool isPet = CosmeticsDropsEngine.IsPet(c);
                        if (filter == "pets" && !isPet) continue;
                        if (filter == "boxes" && !isBox) continue;

                        var resTier = _cosmeticsDrops.ResolveCosmeticTier(c, d, p);
                        if (onlyExcluded && !resTier.Excluded) continue;
                        if (tierFilter is int wantTier && (resTier.Excluded || resTier.Tier != wantTier)) continue;

                        bool free = _cosmeticsDrops.Free(c, d);
                        int boxCount = isBox && save.Cosmetics.Contains(c.Hash) ? Math.Max(1, save.Counts.GetValueOrDefault(c.Hash, 1)) : 0;
                        bool owned = isBox ? boxCount > 0 : (free || save.Cosmetics.Contains(c.Hash));
                        if (filter == "owned" && !owned) continue;
                        if (filter == "missing" && owned) continue;

                        string? srcId = _cosmeticsDrops.SourceOf(c, d);
                        if (!isBox && !MatchesSource(srcId)) continue;
                        if (isBox && !string.IsNullOrEmpty(sourceFilter)) continue;

                        var srcObj = _cosmeticsDrops.SourceById(srcId);
                        string srcLabel = isBox ? "Mystery Box" : (srcObj?.Label ?? (srcId ?? ""));
                        if (!string.IsNullOrEmpty(q)
                            && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !c.ShopTagId.Contains(q, StringComparison.OrdinalIgnoreCase)
                            && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                            continue;

                        string? thematicBonus = isPet && p.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                            ? srcObj.Label
                            : null;

                        totalMatched++;
                        bool isUtility = CosmeticsDropsEngine.IsUtilityCatalogEntry(c);
                        if (!isUtility ? items.Count < limit : (items.Count + utilityItems.Count) < limit)
                        {
                            int? petTier = isPet ? resTier.Tier : null;
                            var dto = new
                            {
                                Type = isBox ? "box" : "cosmetic",
                                c.Hash,
                                Row = 0,
                                c.Name,
                                IconArt = IconCatalog.ForCosmetic(c.Name),
                                c.Kind,
                                c.Value,
                                c.ShopTagId,
                                c.ShopTagGroup,
                                Source = srcId ?? "",
                                SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                                Owned = owned,
                                Available = !d.Enabled || owned,
                                Free = free,
                                IsPet = isPet,
                                IsMysteryBox = isBox,
                                BoxCount = boxCount,
                                Tier = resTier.Tier,
                                TierLabel = resTier.TierLabel,
                                TierOrigin = resTier.Origin,
                                TierOriginDetail = resTier.OriginDetail,
                                IsUncertain = resTier.IsUncertain,
                                PetTier = petTier,
                                PetTierName = petTier is int pt ? PetAutoLootEngine.PetTierName(pt, false) : "",
                                ThematicLeague = thematicBonus,
                            };
                            if (isUtility) utilityItems.Add(dto);
                            else items.Add(dto);
                        }
                    }
                }

                if (filter is "all" or "owned" or "missing" or "hideouts")
                {
                    var coreRows = _cosmeticsDrops.ReadCoreUnlockedHideoutRows(account);
                    foreach (var h in _cosmeticsDrops.Hideouts)
                    {
                        var resTier = _cosmeticsDrops.ResolveHideoutTier(h, d);
                        if (onlyExcluded && !resTier.Excluded) continue;
                        if (tierFilter is int wantTier && (resTier.Excluded || resTier.Tier != wantTier)) continue;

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
                                IconArt = IconCatalog.ForCosmetic(h.Name),
                                Kind = "Hideout",
                                h.Value,
                                ShopTagId = "",
                                ShopTagGroup = "unknown",
                                Source = srcId ?? "",
                                SourceLabel = effectiveSourceLabel,
                                Owned = owned,
                                Available = (!d.Enabled && _cosmeticsDrops.IsMtxHideoutRow(h.Row)) || owned,
                                Free = free,
                                IsPet = false,
                                IsMysteryBox = false,
                                BoxCount = 0,
                                Tier = resTier.Tier,
                                TierLabel = resTier.TierLabel,
                                TierOrigin = resTier.Origin,
                                TierOriginDetail = resTier.OriginDetail,
                                IsUncertain = resTier.IsUncertain,
                                PetTier = (int?)null,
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
                Ok = true,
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
                    OwnedBoxes = ownedBoxes,
                    OwnTier = tierSummary.OwnTier,
                    EffectiveTier = tierSummary.EffectiveTier,
                    EstimatedTier = tierSummary.EffectiveTier,
                    tierSummary.IsOnline,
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
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account and Action are required" }).ConfigureAwait(false);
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
                    await WriteJsonAsync(ctx, 400, new { Ok = false, Error = $"Unknown action '{req.Action}'" }).ConfigureAwait(false);
                    return true;
            }

            var stats = _cosmeticsDrops.GetAccountStats(acc);
            var (ownTier, effTier, _) = _petAutoLoot.EstimateTiersForAccount(acc);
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
                    OwnedBoxes = _cosmeticsDrops.CountOwnedBoxes(acc),
                    OwnTier = ownTier,
                    EffectiveTier = effTier,
                    EstimatedTier = effTier,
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
        FilterPublicAccounts(_cosmeticsDrops.ListSavedAccounts());

    // ---- Public Read-Only Portal Cosmetics APIs (GET only, safe for isolated port 7076) -------

    static object ProjectPetProfilePublic(PetLootProfile t)
    {
        var ad = t.EffectiveAutoDeposit;
        return new
        {
            t.Tier,
            TierLabel = t.Tier is int ti ? CosmeticTierUtil.Label(ti) : "none",
            t.MinPrice,
            t.Range,
            t.SpeedMultiplier,
            t.AllowInstant,
            Categories = PetAutoLootEngine.ListEnabledCategories(t),
            AutoDeposit = new
            {
                Enabled = t.Tier.HasValue && ad.Enabled,
                Categories = t.Tier.HasValue ? PetAutoLootEngine.ListEffectiveAutoDepositCategories(t) : [],
                RawCategories = t.Tier.HasValue ? ad.ListEnabledCategories() : [],
            },
        };
    }

    static object ProjectAutoDepositGlobalPublic(PetAutoLootConfig p) => new
    {
        Enabled = p.AutoDepositEnabled,
        AllowInSsf = p.AutoDepositAllowInSsf,
        RequirePlayerOptIn = p.AutoDepositRequirePlayerOptIn,
        Fallback = p.AutoDepositFallback,
        NormalTabFallback = p.AutoDepositNormalTabFallback,
    };

    object BuildPortalCosmeticsAccountsPayload()
    {
        var snap = _state.Current.Cosmetics;
        var d = snap.Drops;
        var p = snap.Pets;
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        var mb = d.MysteryBoxes ?? new MysteryBoxConfig();
        var tierRules = (ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers())
            .Select(r => new { r.Tier, TierLabel = CosmeticTierUtil.Label(r.Tier), r.MinValue, r.Weight })
            .ToList();
        var profiles = (p.Profiles is { Count: CosmeticTierUtil.TierCount } ? p.Profiles : PetAutoLootConfig.DefaultProfiles())
            .Select(ProjectPetProfilePublic)
            .ToList();

        return new
        {
            Ok = true,
            Accounts = GatherPortalCosmeticAccounts(),
            Rules = new
            {
                SchemaVersion = snap.SchemaVersion,
                CharacterModel = snap.CharacterModel.Enabled ? snap.CharacterModel : null,
                DropsEnabled = d.Enabled,
                DropMode = d.Mode,
                RollMode = ts.RollMode,
                AllowMysteryBoxes = d.AllowMysteryBoxes,
                ScaleWithIiq = d.ScaleWithIiq,
                TargetUberBoss = d.TargetUberBoss,
                TargetPinnacle = d.TargetPinnacle,
                TargetMapBoss = d.TargetMapBoss,
                TargetRare = d.TargetRare,
                TargetStrongbox = d.TargetStrongbox,
                TierRules = tierRules,
                MysteryBoxes = new
                {
                    Enabled = d.Enabled && d.AllowMysteryBoxes,
                    mb.DefaultBoxTier,
                    mb.RewardMinTier,
                    mb.RewardMaxTier,
                    mb.PreventDuplicates,
                    mb.AllowPets,
                    mb.AllowHideouts,
                },
                FirstPetBoost = new
                {
                    d.FirstPetBoost.Enabled,
                    d.FirstPetBoost.TargetPetCount,
                    d.FirstPetBoost.BossChanceOneIn,
                    d.FirstPetBoost.RareChanceOneIn,
                    d.FirstPetBoost.StrongboxChanceOneIn,
                },
                PetsEnabled = p.Enabled,
                PickupDelaySeconds = p.Enabled ? p.PickupDelaySeconds : 0,
                ItemRuleCount = p.Enabled ? p.ItemRules.Count : 0,
                NoPetAura = p.Enabled && (p.NoPetAura ?? p.NoPet?.AllowInstant == true),
                ProgressionMode = p.ProgressionMode,
                PickupMode = p.PickupMode,
                ParallelDualPets = p.ParallelDualPets,
                IgnoreScrollsByDefault = p.IgnoreScrollsByDefault,
                ThematicBonusEnabled = p.ThematicBonusEnabled,
                ThematicRangeBonusPct = p.ThematicRangeBonusPct,
                ThematicSpeedBonusPct = p.ThematicSpeedBonusPct,
                AutoDeposit = ProjectAutoDepositGlobalPublic(p),
                NoPet = ProjectPetProfilePublic(p.NoPet ?? PetAutoLootConfig.DefaultNoPet()),
                FreeMode = ProjectPetProfilePublic(p.FreeMode ?? PetAutoLootConfig.DefaultFreeMode()),
                Profiles = profiles,
            },
        };
    }

    readonly object collectionGate = new();
    BalanceSnapshot? collectionState;
    object[]? collectionItems;
    string collectionVersion = "";

    object BuildPortalCosmeticsTrackerPayload(StudioHttpContext ctx)
    {
        if (ctx.Request.QueryString["view"] == "collection")
        {
            var state = _state.Current;
            var config = state.Cosmetics;
            var dCfg = config.Drops;
            var pCfg = config.Pets;
            var ts = dCfg.TierSystem ?? new CosmeticTierSystemConfig();
            string selected = GatherPortalCosmeticAccounts().FirstOrDefault(a =>
                string.Equals(a, ctx.Request.QueryString["account"], StringComparison.OrdinalIgnoreCase)) ?? "";
            var collection = _cosmeticsDrops.ReadPortalCollection(selected);

            var petProfiles = (pCfg.Profiles is { Count: CosmeticTierUtil.TierCount } ? pCfg.Profiles : PetAutoLootConfig.DefaultProfiles())
                .Select(ProjectPetProfilePublic)
                .ToList();
            var tierRules = (ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers())
                .Select(r => new { r.Tier, TierLabel = CosmeticTierUtil.Label(r.Tier), r.MinValue, r.Weight })
                .ToList();

            object MakeCosmeticDto(CosmeticEntry c)
            {
                bool isBox = _cosmeticsDrops.IsMysteryBox(c);
                bool isPet = CosmeticsDropsEngine.IsPet(c);
                var resTier = _cosmeticsDrops.ResolveCosmeticTier(c, dCfg, pCfg);
                string? srcId = _cosmeticsDrops.SourceOf(c, dCfg);
                var srcObj = _cosmeticsDrops.SourceById(srcId);
                string srcLabel = isBox ? "Mystery Box" : (srcObj?.Label ?? (srcId ?? ""));
                bool free = _cosmeticsDrops.Free(c, dCfg);
                string? thematic = isPet && pCfg.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                    ? srcObj.Label
                    : null;
                int? petTier = isPet ? resTier.Tier : null;
                return new
                {
                    c.Name,
                    IconArt = IconCatalog.ForCosmetic(c.Name),
                    Kind = isBox ? "Mystery Box" : c.Kind,
                    c.Value,
                    Free = free,
                    Id = "c" + c.Hash,
                    IsPet = isPet,
                    IsMysteryBox = isBox,
                    Tier = resTier.Tier,
                    TierLabel = resTier.TierLabel,
                    TierOrigin = resTier.Origin,
                    TierOriginDetail = resTier.OriginDetail,
                    IsUncertain = resTier.IsUncertain,
                    c.ShopTagId,
                    c.ShopTagGroup,
                    PetTier = petTier,
                    PetTierName = petTier is int pt ? PetAutoLootEngine.PetTierName(pt, false) : "",
                    Source = srcId ?? "",
                    SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                    ThematicLeague = thematic,
                };
            }

            object MakeHideoutDto(HideoutEntry h)
            {
                var resTier = _cosmeticsDrops.ResolveHideoutTier(h, dCfg);
                string? srcId = _cosmeticsDrops.ResolveSource(h.Source, dCfg);
                string srcLabel = _cosmeticsDrops.SourceById(srcId)?.Label ?? (srcId ?? "");
                bool free = _cosmeticsDrops.IsHideoutFree(h, dCfg);
                bool inDropPool = _cosmeticsDrops.Locked(h, dCfg);
                string effectiveSourceLabel = free
                    ? "Always owned"
                    : !inDropPool && !_cosmeticsDrops.IsMtxHideoutRow(h.Row)
                        ? "In-game discovery"
                        : (srcLabel.Length > 0 ? srcLabel : "Random / Box");
                return new
                {
                    h.Name,
                    IconArt = IconCatalog.ForCosmetic(h.Name),
                    Kind = "Hideout",
                    h.Value,
                    Free = free,
                    Id = "h" + h.Row,
                    IsPet = false,
                    IsMysteryBox = false,
                    Tier = resTier.Tier,
                    TierLabel = resTier.TierLabel,
                    TierOrigin = resTier.Origin,
                    TierOriginDetail = resTier.OriginDetail,
                    IsUncertain = resTier.IsUncertain,
                    ShopTagId = "",
                    ShopTagGroup = "unknown",
                    PetTier = (int?)null,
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
                        .Where(c => !c.IsFakeMysteryBox && !CosmeticsDropsEngine.IsUtilityCatalogEntry(c))
                        .Select(MakeCosmeticDto)
                        .Concat(_cosmeticsDrops.Hideouts.Select(MakeHideoutDto))
                        .Concat(_cosmeticsDrops.Cosmetics.Where(c => !c.IsFakeMysteryBox && CosmeticsDropsEngine.IsUtilityCatalogEntry(c))
                            .Select(MakeCosmeticDto)).ToArray();
                    collectionVersion = Guid.NewGuid().ToString("N");
                    collectionState = state;
                }
                version = collectionVersion;
                items = ctx.Request.QueryString["catalog"] == version ? null : collectionItems;
            }

            var boxCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (uint hash in collection.Cosmetics)
            {
                if (_cosmeticsDrops.IsMysteryBoxHash(hash))
                    boxCounts["c" + hash] = Math.Max(1, collection.Counts.GetValueOrDefault(hash, 1));
            }

            var tierSummary = selected.Length > 0
                ? _petAutoLoot.GetAccountTierSummary(selected, collection)
                : ((int?)null, (int?)null, false, pCfg.NoPet ?? PetAutoLootConfig.DefaultNoPet(), (IReadOnlyList<string>)[], new List<string>());

            return new
            {
                Ok = true,
                Account = selected,
                Catalog = version,
                Items = items,
                Saved = collection.Cosmetics.Select(id => "c" + id)
                    .Concat(collection.Hideouts.Select(id => "h" + id)).ToArray(),
                BoxCounts = boxCounts,
                DropsEnabled = dCfg.Enabled,
                CharacterModel = config.CharacterModel.Enabled ? config.CharacterModel : null,
                RollMode = ts.RollMode,
                AllowMysteryBoxes = dCfg.AllowMysteryBoxes,
                PetsEnabled = pCfg.Enabled,
                PickupDelaySeconds = pCfg.Enabled ? pCfg.PickupDelaySeconds : 0,
                ItemRuleCount = pCfg.Enabled ? pCfg.ItemRules.Count : 0,
                NoPetAura = pCfg.Enabled && (pCfg.NoPetAura ?? pCfg.NoPet?.AllowInstant == true),
                ProgressionMode = pCfg.ProgressionMode,
                AutoDeposit = ProjectAutoDepositGlobalPublic(pCfg),
                OwnTier = tierSummary.Item1,
                EffectiveTier = tierSummary.Item2,
                TierRules = tierRules,
                NoPet = ProjectPetProfilePublic(pCfg.NoPet ?? PetAutoLootConfig.DefaultNoPet()),
                FreeMode = ProjectPetProfilePublic(pCfg.FreeMode ?? PetAutoLootConfig.DefaultFreeMode()),
                PetProfiles = petProfiles,
                PetTiers = petProfiles,
            };
        }

        string requestedAccount = (ctx.Request.QueryString["account"] ?? "").Trim();
        string account = GatherPortalCosmeticAccounts().FirstOrDefault(a =>
            string.Equals(a, requestedAccount, StringComparison.OrdinalIgnoreCase)) ?? "";
        string filter = (ctx.Request.QueryString["filter"] ?? "all").Trim().ToLowerInvariant();
        string sourceFilter = (ctx.Request.QueryString["source"] ?? "").Trim().ToLowerInvariant();
        string q = (ctx.Request.QueryString["q"] ?? "").Trim();
        string tierRaw = (ctx.Request.QueryString["tier"] ?? ctx.Request.QueryString["petTier"] ?? "").Trim();
        TryParseTierFilter(tierRaw, out int? tierFilter, out bool onlyExcluded);
        int page = int.TryParse(ctx.Request.QueryString["page"], out int pg) ? Math.Max(1, pg) : 1;
        const int pageSize = 60;

        var d = _state.Current.Cosmetics.Drops;
        var p = _state.Current.Cosmetics.Pets;
        bool hasAccount = !string.IsNullOrWhiteSpace(account);
        var save = _cosmeticsDrops.ReadPortalCollection(account);
        (int OwnedCosmetics, int TotalCosmetics, int OwnedHideouts, int TotalHideouts, int OwnedPets, int TotalPets) stats = hasAccount
            ? _cosmeticsDrops.GetAccountStats(account, save)
            : (0, _cosmeticsDrops.Cosmetics.Count(c => !_cosmeticsDrops.IsMysteryBox(c) && !c.IsFakeMysteryBox && !_cosmeticsDrops.Free(c, d)), 0, _cosmeticsDrops.Hideouts.Count(h => !_cosmeticsDrops.IsHideoutFree(h, d)), 0, _cosmeticsDrops.Cosmetics.Count(c => CosmeticsDropsEngine.IsPet(c) && !CosmeticsDropsEngine.IsExpiredPet(c)));
        var tierSummaryPaged = hasAccount
            ? _petAutoLoot.GetAccountTierSummary(account, save)
            : ((int?)null, (int?)null, false, p.NoPet ?? PetAutoLootConfig.DefaultNoPet(), (IReadOnlyList<string>)[], new List<string>());

        var srcTotal = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var srcOwned = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var allMatched = new List<object>();
        var utilityMatched = new List<object>();

        lock (save)
        {
            foreach (var c in _cosmeticsDrops.Cosmetics)
            {
                if (c.IsFakeMysteryBox) continue;
                bool isBox = _cosmeticsDrops.IsMysteryBox(c);
                bool free = _cosmeticsDrops.Free(c, d);
                bool owned = free || (hasAccount && save.Cosmetics.Contains(c.Hash));
                string? srcId = _cosmeticsDrops.SourceOf(c, d);

                if (_cosmeticsDrops.Droppable(c, d, p) && !string.IsNullOrWhiteSpace(srcId))
                {
                    srcTotal[srcId] = srcTotal.GetValueOrDefault(srcId) + 1;
                    if (owned) srcOwned[srcId] = srcOwned.GetValueOrDefault(srcId) + 1;
                }

                if (filter == "hideouts") continue;
                bool isPet = CosmeticsDropsEngine.IsPet(c);
                if (filter == "pets" && !isPet) continue;
                if (filter == "boxes" && !isBox) continue;
                if (filter == "owned" && !owned) continue;
                if (filter == "missing" && owned) continue;

                if (!string.IsNullOrEmpty(sourceFilter) && !string.Equals(srcId, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var resTier = _cosmeticsDrops.ResolveCosmeticTier(c, d, p);
                if (onlyExcluded && !resTier.Excluded) continue;
                if (tierFilter is int wantTier && (resTier.Excluded || resTier.Tier != wantTier)) continue;

                var srcObj = _cosmeticsDrops.SourceById(srcId);
                string srcLabel = isBox ? "Mystery Box" : (srcObj?.Label ?? (srcId ?? ""));
                if (!string.IsNullOrEmpty(q)
                    && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !srcLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;

                int? petTier = isPet ? resTier.Tier : null;
                string? thematicBonus = isPet && p.ThematicBonusEnabled && srcObj is not null && srcObj.Kind is "monster" or "boss" or "area"
                    ? srcObj.Label
                    : null;

                var dto = new
                {
                    Type = isBox ? "box" : "cosmetic",
                    c.Name,
                    IconArt = IconCatalog.ForCosmetic(c.Name),
                    Kind = isBox ? "Mystery Box" : c.Kind,
                    c.Value,
                    Source = srcId ?? "",
                    SourceLabel = free ? "Always owned" : (srcLabel.Length > 0 ? srcLabel : "Random / Box"),
                    Owned = owned,
                    Free = free,
                    IsPet = isPet,
                    IsMysteryBox = isBox,
                    Tier = resTier.Tier,
                    TierLabel = resTier.TierLabel,
                    TierOrigin = resTier.Origin,
                    TierOriginDetail = resTier.OriginDetail,
                    IsUncertain = resTier.IsUncertain,
                    c.ShopTagId,
                    c.ShopTagGroup,
                    PetTier = petTier,
                    PetTierName = petTier is int pt ? PetAutoLootEngine.PetTierName(pt, false) : "",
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

                if (filter is not ("all" or "owned" or "missing" or "hideouts")) continue;
                if (filter == "owned" && !owned) continue;
                if (filter == "missing" && owned) continue;
                if (!string.IsNullOrEmpty(sourceFilter) && !string.Equals(srcId, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var resTier = _cosmeticsDrops.ResolveHideoutTier(h, d);
                if (onlyExcluded && !resTier.Excluded) continue;
                if (tierFilter is int wantTier && (resTier.Excluded || resTier.Tier != wantTier)) continue;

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
                    IconArt = IconCatalog.ForCosmetic(h.Name),
                    Kind = "Hideout",
                    h.Value,
                    Source = srcId ?? "",
                    SourceLabel = effectiveSourceLabel,
                    Owned = owned,
                    Free = free,
                    IsPet = false,
                    IsMysteryBox = false,
                    Tier = resTier.Tier,
                    TierLabel = resTier.TierLabel,
                    TierOrigin = resTier.Origin,
                    TierOriginDetail = resTier.OriginDetail,
                    IsUncertain = resTier.IsUncertain,
                    ShopTagId = "",
                    ShopTagGroup = "unknown",
                    PetTier = (int?)null,
                    PetTierName = "",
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
            Ok = true,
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
                OwnedBoxes = hasAccount ? _cosmeticsDrops.CountOwnedBoxes(account, save) : 0,
                OwnTier = tierSummaryPaged.Item1,
                EffectiveTier = tierSummaryPaged.Item2,
                Tier = tierSummaryPaged.Item2,
                IsOnline = tierSummaryPaged.Item3,
                WornPets = tierSummaryPaged.Item5,
                TierRange = tierSummaryPaged.Item4.Range,
                TierSpeed = tierSummaryPaged.Item4.SpeedMultiplier,
                UnlockedCategories = tierSummaryPaged.Item6,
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
