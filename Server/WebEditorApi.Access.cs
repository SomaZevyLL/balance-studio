using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandlePublicAccessAndPortalApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (await TryHandlePublicTreesAsync(ctx, method, path)) return true;
        if (method == "GET" && path == "/api/auth/status")
        {
            var (authorized, isLocal, externalNoPass) = CheckAuthorization(ctx);
            var cfg = _access.Current;
            string? token = GetSessionCookie(ctx);
            bool sessionActive = _access.ValidateSession(token);
            await WriteJsonAsync(ctx, 200, new
            {
                Authorized = authorized,
                IsLocal = isLocal,
                HasPassword = cfg.HasPassword,
                BypassLocalhost = cfg.BypassPasswordOnLocalhost,
                SessionActive = sessionActive,
                ExternalLockedNoPassword = externalNoPass,
                Port = _port,
                PortalTitle = cfg.PortalTitle,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/auth/login")
        {
            var req = await ReadJsonAsync<LoginRequest>(ctx).ConfigureAwait(false);
            var cfg = _access.Current;
            if (!cfg.HasPassword)
            {
                bool isLocal = IsLocalRequest(ctx);
                await WriteJsonAsync(ctx, isLocal ? 200 : 403, new
                {
                    Ok = isLocal,
                    Error = isLocal ? null : "Set an admin password locally before logging in remotely.",
                }).ConfigureAwait(false);
                return true;
            }

            if (req is null || !_access.VerifyPassword(req.Password ?? ""))
            {
                _access.RecordLogRaw(ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "web", "-", "web:login", "blocked", "bad_password");
                await WriteJsonAsync(ctx, 401, new { Ok = false, Error = "Invalid password" }).ConfigureAwait(false);
                return true;
            }

            string token = _access.CreateSession();
            ctx.Response.Headers.Add("Set-Cookie", $"{AccessControl.SessionCookieName}={token}; Path=/; HttpOnly; SameSite=Lax; Max-Age=86400");
            _access.RecordLogRaw(ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "web", "-", "web:login", "admin", "login_ok");
            await WriteJsonAsync(ctx, 200, new { Ok = true }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/auth/logout")
        {
            string? token = GetSessionCookie(ctx);
            _access.RevokeSession(token);
            if (ctx.Request.Cookies[PrivateCookie]?.Value is { } local)
                _v14Engine?.Inspect?.Revoke(ctx.Request.RemoteEndPoint?.Address + "/" + local);
            ctx.Response.Headers.Add("Set-Cookie", $"{AccessControl.SessionCookieName}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0");
            await WriteJsonAsync(ctx, 200, new { Ok = true }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/patchnotes")
        {
            bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
            await WritePatchNotesAsync(ctx, ru).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/v14/rules")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalV14RulesPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/v14/variants")
        {
            await WritePortalV14VariantsAsync(ctx).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/v14/seeds")
        {
            await WritePortalV14SeedsAsync(ctx).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/v14/economy")
        {
            await WritePortalV14EconomyAsync(ctx).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/icon")
        {
            await WriteIconAsync(ctx).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/loot/bosses/catalog")
        {
            await WriteBossCatalog(ctx);
            return true;
        }

        if (method == "GET" && path == "/api/portal/summary")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalSummary(ctx.Request.QueryString["view"])).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/cosmetics/accounts")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalCosmeticsAccountsPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/cosmetics/tracker")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalCosmeticsTrackerPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/crafting")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalCraftingPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/leagues")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalLeaguesPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/difficulty")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalDifficultyPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/challenges")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalChallengesPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/ladder")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalLadderPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/ladder/character")
        {
            var (status, payload) = await BuildPortalLadderCharacterPayload(ctx);
            await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/ladder/pob")
        {
            var (status, payload) = BuildPortalLadderPobPayload(ctx);
            await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/drop-feed")
        {
            await WriteJsonAsync(ctx, 200, BuildPortalDropFeedPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/portal/deaths")
        {
            await WriteDeathsAsync(ctx, true).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/faustus/catalog")
        {
            await WriteJsonAsync(ctx, 200, BuildFaustusCatalogPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/crafting/lab-orb/config")
        {
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/crafting/lab-orb/pool")
        {
            await WriteJsonAsync(ctx, 200, BuildLabEnchantOrbPoolPayload(ctx)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/restored/cadiro-fated/config")
        {
            await WriteJsonAsync(ctx, 200, BuildCadiroFatedConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/restored/mirage/config")
        {
            await WriteJsonAsync(ctx, 200, BuildMirageRestoredConfigPayload()).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    async Task<bool> TryHandleAccessAdminApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/access/config")
        {
            await WriteJsonAsync(ctx, 200, BuildAccessConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/access/save")
        {
            var req = await ReadJsonAsync<AccessSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }

            bool prevExternal = _access.Current.ListenExternal;
            bool prevPortalEnabled = _access.Current.PortalPortEnabled;
            int prevPortalPort = _access.Current.PortalPort;

            int requestedPortalPort = req.PortalPort ?? prevPortalPort;
            bool requestedPortalEnabled = req.PortalPortEnabled ?? prevPortalEnabled;
            if (requestedPortalPort is < 1024 or > 65535)
            {
                await WriteJsonAsync(ctx, 400, new { Code = "portal_range", Error = "Invalid portal port." }).ConfigureAwait(false);
                return true;
            }
            if (requestedPortalEnabled && requestedPortalPort == _port)
            {
                await WriteJsonAsync(ctx, 400, new { Code = "portal_conflict", Error = $"Guest portal port ({requestedPortalPort}) cannot match admin port ({_port})." }).ConfigureAwait(false);
                return true;
            }

            var updated = _access.Update(cur => cur with
            {
                CommandFirewallEnabled = req.CommandFirewallEnabled ?? cur.CommandFirewallEnabled,
                AllowLockoutWithEmptyAdmins = req.AllowLockoutWithEmptyAdmins ?? cur.AllowLockoutWithEmptyAdmins,
                FirewallMode = req.FirewallMode ?? cur.FirewallMode,
                AdminAccounts = req.AdminAccounts ?? cur.AdminAccounts,
                WhitelistCommands = req.WhitelistCommands ?? cur.WhitelistCommands,
                BlacklistCommands = req.BlacklistCommands ?? cur.BlacklistCommands,
                BypassPasswordOnLocalhost = req.BypassPasswordOnLocalhost ?? cur.BypassPasswordOnLocalhost,
                ListenExternal = req.ListenExternal ?? cur.ListenExternal,
                PortalPortEnabled = req.PortalPortEnabled ?? cur.PortalPortEnabled,
                PortalPort = req.PortalPort ?? cur.PortalPort,
                PortalTitle = req.PortalTitle ?? cur.PortalTitle,
                PortalWelcome = req.PortalWelcome ?? cur.PortalWelcome,
                PublicHostHint = req.PublicHostHint ?? cur.PublicHostHint,
                BugCommandAccess = req.BugCommandAccess ?? cur.BugCommandAccess,
                RespecCommandAccess = req.RespecCommandAccess ?? cur.RespecCommandAccess,
                InGameLanguage = req.InGameLanguage ?? cur.InGameLanguage,
            });

            await ReplyToAccessChange(ctx, updated, prevExternal, prevPortalEnabled, prevPortalPort).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/access/password")
        {
            var req = await ReadJsonAsync<PasswordChangeRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }

            if (req.Clear)
            {
                _access.ClearPassword();
                ctx.Response.Headers.Add("Set-Cookie", $"{AccessControl.SessionCookieName}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0");
                await WriteJsonAsync(ctx, 200, new { Ok = true, HasPassword = false, Data = BuildAccessConfigPayload() }).ConfigureAwait(false);
                return true;
            }

            string newPass = req.NewPassword ?? "";
            if (newPass.Length < 4)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Password must be at least 4 characters" }).ConfigureAwait(false);
                return true;
            }

            _access.SetPassword(newPass);
            // Issue a fresh session for the current admin so they don't get kicked out immediately
            string token = _access.CreateSession();
            ctx.Response.Headers.Add("Set-Cookie", $"{AccessControl.SessionCookieName}={token}; Path=/; HttpOnly; SameSite=Lax; Max-Age=86400");
            await WriteJsonAsync(ctx, 200, new { Ok = true, HasPassword = true, Data = BuildAccessConfigPayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/access/reset")
        {
            var prevExternal = _access.Current.ListenExternal;
            var prevPortalEnabled = _access.Current.PortalPortEnabled;
            var prevPortalPort = _access.Current.PortalPort;
            var next = _access.ResetToDefaults(keepPassword: true);
            await ReplyToAccessChange(ctx, next, prevExternal, prevPortalEnabled, prevPortalPort).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/access/log/clear")
        {
            _access.ClearAuditLog();
            await WriteJsonAsync(ctx, 200, new { Ok = true, AuditLog = _access.GetAuditLog() }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    async Task ReplyToAccessChange(StudioHttpContext ctx, AccessConfig saved, bool external, bool portal, int port)
    {
        bool rebind = external != saved.ListenExternal && IsAdminListening;
        if (IsAdminListening && !rebind && (portal != saved.PortalPortEnabled || port != saved.PortalPort))
            ApplyListenerMode(saved.ListenExternal, saved.PortalPortEnabled, saved.PortalPort, keepAdmin: true);
        // Listener.Stop aborts a pending response. Send the acknowledgement
        // before changing this connection's binding, then refresh the live status.
        try { await WriteJsonAsync(ctx, 200, BuildAccessConfigPayload(rebind)).ConfigureAwait(false); }
        finally
        {
            if (rebind && IsAdminListening)
            {
                var current = _access.Current;
                ApplyListenerMode(current.ListenExternal, current.PortalPortEnabled, current.PortalPort);
            }
        }
    }

    object BuildAccessConfigPayload(bool rebinding = false)
    {
        var cfg = _access.Current;
        var (accounts, dbFound, dbNote) = _access.ReadAuthDbAccounts();
        return new
        {
            Rebinding = rebinding,
            Config = new
            {
                cfg.CommandFirewallEnabled,
                cfg.AllowLockoutWithEmptyAdmins,
                cfg.EmptyAdminsSafetyActive,
                cfg.FirewallMode,
                cfg.AdminAccounts,
                cfg.WhitelistCommands,
                cfg.BlacklistCommands,
                HasPassword = cfg.HasPassword,
                cfg.BypassPasswordOnLocalhost,
                cfg.ListenExternal,
                cfg.PortalPortEnabled,
                cfg.PortalPort,
                cfg.PortalTitle,
                cfg.PortalWelcome,
                cfg.PublicHostHint,
                cfg.BugCommandAccess,
                cfg.RespecCommandAccess,
                cfg.InGameLanguage,
            },
            Defaults = new
            {
                Whitelist = AccessConfig.DefaultWhitelist,
                Blacklist = AccessConfig.DefaultBlacklist,
            },
            Network = new
            {
                Port = _port,
                ListeningExternal = _listeningExternal,
                TcpFallback = _usingTcpFallback,
                BoundPrefix = _boundPrefix,
                FallbackError = _listenerFallbackError,
                NetshCommand = NetshUrlAclCommand,
                Portal = new
                {
                    Enabled = cfg.PortalPortEnabled,
                    Port = cfg.PortalPort,
                    Running = _portalRunning,
                    ListeningExternal = _portalListeningExternal,
                    TcpFallback = _portalUsingTcpFallback,
                    BoundPrefix = _portalBoundPrefix,
                    FallbackError = _portalFallbackError,
                    NetshCommand = PortalNetshUrlAclCommand(cfg.PortalPort),
                    PortConflict = cfg.PortalPort == _port,
                },
                LocalIps = DetectLocalIpv4Addresses(),
            },
            AuthAccounts = accounts,
            AuthDbFound = dbFound,
            AuthDbNote = dbNote,
            AuditLog = _access.GetAuditLog(),
        };
    }

    // ---- Read-only Guest Portal Summary (/api/portal/summary) ---------------------------------

    internal object BuildPortalSummary(string? view)
    {
        var snap = _state.Current;
        var acc = _access.Current;

        bool compact = view == "compatibility";
        if (view == "mirage") return PortalWishes(snap);
        if (view == "uniques") return PortalUniques(snap);
        if (view == "header")
            return new
            {
                Portal = new { Title = acc.PortalTitle, Welcome = acc.PortalWelcome },
                Overview = PortalHighlights(snap),
                Counts = new
                {
                    LadderEnabled = snap.Ladder.Enabled,
                    DropFeedEnabled = snap.EffectiveDropFeed.Enabled && snap.EffectiveDropFeed.ShowOnPortal,
                    EconomyFlowsEnabled = IsPlayerPublicationEnabled() && (_v14Engine?.Economy?.IsPublishing == true),
                }
            };

        // 1. Gems (only modified)
        var gemsOut = new List<object>();
        foreach (var g in _catalog.All)
        {
            if (!snap.GemsByEffectId.TryGetValue(g.EffectId, out var ov) || ov.IsEmpty)
                continue;
            if (compact)
            {
                gemsOut.Add(new { g.Name, IconArt = IconCatalog.ForGem(g.Name), Override = ov });
                continue;
            }
            gemsOut.Add(new
            {
                IconArt = IconCatalog.ForGem(g.Name),
                g.EffectId,
                g.Name,
                g.Colour,
                g.Category,
                g.IsSupport,
                g.IsAwakened,
                g.IsExceptional,
                g.MaxLevel,
                Override = ov,
                Preview = BuildPreview(g, ov),
            });
        }

        // 2. Awakened (only changed drop chances & changed/disabled gems)
        var awkDef = new AwakenedDropConfig();
        var awk = snap.Awakened;
        var awkSources = new List<object>();
        void AddAwkSource(string key, double before, double after, bool? beforeBool = null, bool? afterBool = null)
        {
            bool changed = Math.Abs(before - after) > 1e-6 || beforeBool != afterBool;
            if (!changed) return;
            awkSources.Add(new { Key = key, Before = before, After = after, BeforeEnabled = beforeBool, AfterEnabled = afterBool });
        }
        AddAwkSource("atlas10", awkDef.Atlas10BossChancePct, awk.Atlas10BossChancePct);
        AddAwkSource("endgameInv", awkDef.EndgameInvitationChancePct, awk.EndgameInvitationChancePct);
        AddAwkSource("normalMaven", awkDef.NormalMavenChancePct, awk.NormalMavenChancePct);
        AddAwkSource("uberMaven", awkDef.UberMavenChancePct, awk.UberMavenChancePct);
        AddAwkSource("excUber", awkDef.ExceptionalUberMavenChancePct, awk.ExceptionalUberMavenChancePct);
        AddAwkSource("excNormal", awkDef.ExceptionalNormalMavenChancePct, awk.ExceptionalNormalMavenChancePct, awkDef.ExceptionalAllowNormalMaven, awk.ExceptionalAllowNormalMaven);
        AddAwkSource("regBoss", awkDef.RegularAtlasBossChancePct, awk.RegularAtlasBossChancePct, awkDef.RegularAtlasBossesEnabled, awk.RegularAtlasBossesEnabled);

        var awkGems = new List<object>();
        foreach (var g in _catalog.Awakened)
        {
            var e = awk.ForGem(g.Name);
            if (e.Enabled && Math.Abs(e.Weight - 1.0) < 1e-6) continue;
            awkGems.Add(new
            {
                IconArt = IconCatalog.ForGem(g.Name),
                g.Name,
                g.Colour,
                g.IsExceptional,
                e.Enabled,
                e.Weight,
            });
        }
        int awkChangeCount = awkSources.Count + awkGems.Count + (awk.DropsEnabled != awkDef.DropsEnabled ? 1 : 0);

        // 3. Uniques (only modified, excluding unique idols which also show in Idols, or keep all uniques here)
        var uniqueIdolKeys = new HashSet<string>(_idolCatalog.UniqueIdols.Select(u => u.Key), StringComparer.OrdinalIgnoreCase);
        var resolvedUniques = _uniqueCatalog.ResolveOverrideMap(snap.UniquesByKey);
        var uniquesOut = new List<object>();
        var uniqueIdolsOut = new List<object>();
        foreach (var u in _uniqueCatalog.All)
        {
            if (!resolvedUniques.TryGetValue(u.Key, out var ov) || ov.IsEmpty)
                continue;
            var card = BuildPortalUniqueCard(u, ov, compact);
            if (uniqueIdolKeys.Contains(u.Key))
                uniqueIdolsOut.Add(card);
            else
                uniquesOut.Add(card);
        }

        // 4. Idols
        var idolCfg = snap.Idols;
        bool externalRelics = AfflictionEngine.External;
        if (compact)
        {
            var weights = snap.Loot.UniqueWeights.Where(x => x.Value is { IsEmpty: false }).Select(x =>
            {
                var desc = _lootCatalog.Uniques.FirstOrDefault(u => string.Equals(u.Key, x.Key, StringComparison.OrdinalIgnoreCase));
                string name = desc?.Name ?? x.Key;
                return new { Name = name, IconArt = IconCatalog.ForUnique(name, null, desc?.BaseName),
                    Weights = new { x.Value.GlobalFactor } };
            }).ToArray();
            return new
            {
                Ok = true,
                Gems = gemsOut, Awakened = new { Gems = awkGems }, Uniques = uniquesOut,
                Idols = new { idolCfg.Enabled, idolCfg.DropRate, UniqueIdols = uniqueIdolsOut },
                Loot = new { UniqueWeights = weights, BossTables = BossCatalog(snap.Loot, true) },
                Affliction = new { Config = new { snap.Affliction.Enabled, snap.Affliction.EnablePrimalist, snap.Affliction.EnableWarden, snap.Affliction.EnableWarlock } }
            };
        }
        bool idolSettingsChanged = idolCfg.Enabled || !idolCfg.EnableAtlasTree || !idolCfg.FaustusGambleEnabled
            || Math.Abs(idolCfg.DropRate - 0.2) > 1e-6 || Math.Abs(idolCfg.UniqueDropChance - 0.005) > 1e-6
            || idolCfg.MinDropAreaLevel != 68 || idolCfg.DropOnlyInNightmareMaps || !idolCfg.EnableUniqueIdols;
        var idolModsOut = new List<object>();
        bool hasGlobalScale = Math.Abs(idolCfg.GlobalRollScalePct - 100.0) > 1e-6;
        foreach (var m in _idolCatalog.Mods)
        {
            bool hasOv = idolCfg.ModsById.TryGetValue(m.ModId, out var ov) && !ov.IsEmpty;
            if (!hasOv) continue;
            idolModsOut.Add(new
            {
                m.ModId,
                m.ModName,
                m.Side,
                m.SizeTags,
                BeforeDescription = m.DefaultDescription,
                AfterDescription = _idolCatalog.FormatEffectiveDescription(m, idolCfg),
                Disabled = ov!.Disabled,
            });
        }
        var idolScenarios = idolCfg.MapScaling.Enabled ? BuildIdolScalingScenarios(idolCfg.MapScaling) : [];
        int idolChangeCount = (hasGlobalScale ? 1 : 0) + (idolCfg.MapScaling.Enabled ? 1 : 0) + idolModsOut.Count + uniqueIdolsOut.Count;

        // 5. Loot
        var loot = snap.Loot;
        var lootScenarios = BuildLootScenarios(loot);
        var lootProfilesOut = new List<object>();
        foreach (string key in LootBalanceConfig.ProfileKeys)
        {
            if (loot.MonsterProfiles.TryGetValue(key, out var prof) && !prof.IsDefault)
            {
                lootProfilesOut.Add(new { Key = key, Profile = prof });
            }
        }
        var lootItemWeightsOut = new List<object>();
        foreach (var (id, factor) in loot.ItemWeights)
        {
            if (Math.Abs(factor - 1.0) < 1e-6) continue;
            var desc = _lootCatalog.Items.FirstOrDefault(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase));
            lootItemWeightsOut.Add(new
            {
                Id = id,
                Name = desc?.Name ?? id,
                Category = desc?.Category ?? "item",
                BaseWeight = desc?.BaseWeight ?? 0,
                Factor = factor,
            });
        }
        var lootUniqueWeightsOut = new List<object>();
        foreach (var (key, w) in loot.UniqueWeights)
        {
            if (w is null || w.IsEmpty) continue;
            var desc = _lootCatalog.Uniques.FirstOrDefault(u => string.Equals(u.Key, key, StringComparison.OrdinalIgnoreCase));
            lootUniqueWeightsOut.Add(new
            {
                IconArt = IconCatalog.ForUnique(desc?.Name ?? key, null, desc?.BaseName),
                Key = key,
                Name = desc?.Name ?? key,
                BaseName = desc?.BaseName ?? "",
                BaseWeight = desc?.BaseWeight ?? 0,
                Weights = w,
            });
        }
        int lootChangeCount =
            (!loot.Global.IsDefault ? 1 : 0)
            + (!loot.Categories.IsDefault ? 1 : 0)
            + (!loot.IndependentMultipliers.IsDefault ? 1 : 0)
            + lootProfilesOut.Count
            + (loot.RareAffixScaling.Enabled ? 1 : 0)
            + (loot.RareAffixScaling.DangerousMods?.Count ?? 0)
            + (!loot.Chests.IsDefault ? 1 : 0)
            + (loot.TierBoosts.RareCurrency.IsActive ? 1 : 0)
            + (loot.TierBoosts.RareCards.IsActive ? 1 : 0)
            + (loot.TierBoosts.RareScarabs.IsActive ? 1 : 0)
            + (loot.TierBoosts.RareUniques.IsActive ? 1 : 0)
            + (!(loot.FullStackDrops?.IsEmpty ?? true) ? loot.FullStackDrops!.ActiveRuleCount : 0)
            + (loot.AntiClutter?.ActiveCount ?? 0)
            + (loot.SmartIdentify?.ActiveCount ?? 0)
            + lootItemWeightsOut.Count
            + loot.BossTables.Count
            + lootUniqueWeightsOut.Count;

        // 6. Exciting & Well-Rolled
        var exc = snap.Exciting.WithoutExtras();
        var excScenarios = exc.AnyActive ? BuildExcitingScenarios(exc) : [];
        int excChangeCount =
            (exc.WellRolled.IsActive ? 1 : 0)
            + (exc.AffixTierWindow.IsActive ? 1 : 0)
            + (exc.PerfectRolls.IsActive ? 1 : 0)
            + (exc.SpecialMods.Fractured.Enabled ? 1 : 0)
            + (exc.SpecialMods.Alva.Enabled ? 1 : 0)
            + (exc.SpecialMods.Veiled.Enabled ? 1 : 0)
            + (exc.SpecialMods.Delve.Enabled ? 1 : 0)
            + (exc.Implicits.Enabled ? 1 : 0)
            + (exc.Empowered.Enabled ? 1 : 0)
            + (exc.ExtraFractured.Enabled ? 1 : 0);

        // 7. Gamba
        var gamba = snap.Gamba;
        var gambaChanceWeights = gamba.Chance.UniqueWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv =>
            {
                var u = _gambaCatalog.ChanceUniques.FirstOrDefault(x => string.Equals(x.NameKey, kv.Key, StringComparison.OrdinalIgnoreCase));
                return new { Key = kv.Key, Name = u?.Name ?? kv.Key, BaseName = u?.BaseName ?? "", Factor = kv.Value };
            }).ToList();
        var gambaAncientWeights = gamba.Ancient.UniqueWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv =>
            {
                var u = _gambaCatalog.AncientUniques.FirstOrDefault(x => string.Equals(x.NameKey, kv.Key, StringComparison.OrdinalIgnoreCase));
                return new { Key = kv.Key, Name = u?.Name ?? kv.Key, BaseName = u?.BaseName ?? "", Factor = kv.Value };
            }).ToList();
        var gambaVoidbornWeights = gamba.Voidborn.UniqueWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv =>
            {
                var u = _gambaCatalog.VoidbornUniques.FirstOrDefault(x => string.Equals(x.Name, kv.Key, StringComparison.OrdinalIgnoreCase));
                return new { Key = kv.Key, Name = u?.Name ?? kv.Key, BaseName = "", Factor = kv.Value };
            }).ToList();
        var gambaStackedWeights = gamba.StackedDeck.CardWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv =>
            {
                var c = _gambaCatalog.StackedCards.FirstOrDefault(x => string.Equals(x.Id, kv.Key, StringComparison.OrdinalIgnoreCase));
                return new { Key = kv.Key, Name = c?.Name ?? kv.Key, Factor = kv.Value };
            }).ToList();
        var gambaValdoWeights = gamba.Valdo.RewardWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv => new { Key = kv.Key, Name = kv.Key, Factor = kv.Value }).ToList();
        var gambaValdoModWeights = gamba.Valdo.MapModWeights
            .Where(kv => Math.Abs(kv.Value - 1.0) > 1e-6)
            .Select(kv =>
            {
                var m = _gambaCatalog.ValdoMapModById(kv.Key);
                return new { Key = kv.Key, Name = m?.Label ?? kv.Key, Factor = kv.Value };
            }).ToList();

        int gambaChangeCount =
            (gamba.PriceByCharacterLevel ? 1 : 0)
            + (!gamba.Chance.IsDefault ? 1 : 0)
            + (!gamba.Ancient.IsDefault ? 1 : 0)
            + (gamba.Voidborn.IsActive ? 1 : 0)
            + (gamba.StackedDeck.IsActive ? 1 : 0)
            + (gamba.Valdo.IsActive ? 1 : 0)
            + (snap.EffectiveCurrencyExchange.Enabled ? 1 : 0);

        var fxCfg = snap.EffectiveCurrencyExchange;
        object? currencyExchangeSummary = fxCfg.Enabled
            ? new
            {
                fxCfg.Enabled,
                fxCfg.StrictAllowlist,
                AllowedCount = fxCfg.AllowedItemIds.Count,
                AllowedPayCount = fxCfg.AllowedPayItemIds.Count,
                fxCfg.GoldFeeMultiplier,
                OrderSlots = fxCfg.OrderSlots > 0 ? fxCfg.OrderSlots : CurrencyExchangeConfig.VanillaOrderSlots,
                fxCfg.SpreadScale,
                fxCfg.VolumeShare,
                fxCfg.PatientRange, fxCfg.PatientSpeed, fxCfg.CatchUpHours, fxCfg.MaxRateAgeDays,
                fxCfg.MaxOrdersPerDayPerAccount,
                fxCfg.MaxQuantityPerOrder,
                AllowedItems = fxCfg.AllowedItemIds.Select(id =>
                {
                    var item = EffectiveCurrencyExchangeCatalog.ById.GetValueOrDefault(id);
                    return new { Id = id, Name = item?.Name ?? id, Category = item?.CategoryName ?? "" };
                }).ToList(),
                AllowedPayItems = fxCfg.AllowedPayItemIds.Select(id =>
                {
                    var item = EffectiveCurrencyExchangeCatalog.ById.GetValueOrDefault(id);
                    return new { Id = id, Name = item?.Name ?? id, Category = item?.CategoryName ?? "" };
                }).ToList(),
            }
            : null;

        var (ladderChars, ladderOnline) = _ladderService?.GetPortalQuickCounts() ?? (0, 0);

        var summary = new
        {
            Ok = true,
            Portal = new
            {
                Title = acc.PortalTitle,
                Welcome = acc.PortalWelcome,
                Version = _state.Version,
            },
            Counts = new
            {
                Gems = gemsOut.Count,
                Awakened = awkChangeCount,
                Uniques = uniquesOut.Count,
                Idols = idolChangeCount + (idolSettingsChanged ? 1 : 0) + (snap.Affliction.Enabled || externalRelics ? 1 : 0) + (snap.EffectiveCadiroFated.CadiroEnabled ? 1 : 0) + (snap.EffectiveMirageRestored.Enabled ? 1 : 0),
                Loot = lootChangeCount,
                Exciting = excChangeCount,
                Gamba = gambaChangeCount,
                Cosmetics = (snap.Cosmetics.Drops.Enabled ? 1 : 0) + (snap.Cosmetics.Pets.Enabled ? 1 : 0),
                Crafting = (snap.Crafting.Vaal.Enabled ? 1 : 0)
                    + (snap.Crafting.Synthesis.Enabled ? 1 : 0)
                    + (snap.Crafting.Pools.Enabled ? 1 : 0)
                    + (snap.Crafting.Bench.Enabled ? 1 : 0)
                    + (snap.Crafting.ClassicHarvest.Enabled ? 1 : 0),
                Leagues = CountActiveLeagueGroups(snap.Leagues),
                Difficulty = CountActiveDifficultyRules(new() { Monsters = snap.Difficulty.Monsters }),
                Campaign = CountActiveDifficultyRules(new() { Campaign = snap.Difficulty.Campaign, Paragon = snap.Difficulty.Paragon })
                    + (snap.FastCampaign.Enabled || _campaignEngine?.OriginalFastCampaignActive == true ? 1 : 0)
                    + (snap.SkipCampaign.Enabled ? 1 : 0),
                Challenges = snap.Challenges.Enabled ? snap.Challenges.Challenges.Count(c => c.Status == "active") : 0,
                Ladder = ladderChars,
                LadderOnline = ladderOnline,
                LadderEnabled = snap.Ladder.Enabled,
                DropFeedEnabled = snap.EffectiveDropFeed.Enabled && snap.EffectiveDropFeed.ShowOnPortal,
                DropFeed = snap.EffectiveDropFeed.Enabled && snap.EffectiveDropFeed.ShowOnPortal ? (_dropFeed?.GetStats(publicOnly: true).TotalEntries ?? 0) : 0,
                EconomyFlowsEnabled = IsPlayerPublicationEnabled() && (_v14Engine?.Economy?.IsPublishing == true),
                DeathRecapEnabled = snap.EffectiveDeathRecap.Enabled && snap.EffectiveDeathRecap.ShowOnPortal,
                DeathRecap = snap.EffectiveDeathRecap.Enabled && snap.EffectiveDeathRecap.ShowOnPortal ? (_deathRecap?.GetStats(publicOnly: true).TotalEntries ?? 0) : 0,
            },
            Gems = gemsOut,
            Awakened = new
            {
                Enabled = snap.AwakenedDropsEnabled,
                Sources = awkSources,
                Gems = awkGems,
            },
            Uniques = uniquesOut,
            Affliction = AfflictionEngine.Status(snap.Affliction, externalRelics),
            Idols = new
            {
                idolCfg.Enabled, idolCfg.DropRate, idolCfg.UniqueDropChance, idolCfg.EnableAtlasTree, idolCfg.FaustusGambleEnabled,
                idolCfg.MinDropAreaLevel, idolCfg.DropOnlyInNightmareMaps, idolCfg.EnableUniqueIdols,
                GlobalRollScalePct = idolCfg.GlobalRollScalePct,
                HasGlobalScale = hasGlobalScale,
                MapScaling = idolCfg.MapScaling.Enabled ? idolCfg.MapScaling : null,
                Scenarios = idolScenarios,
                Mods = idolModsOut,
                UniqueIdols = uniqueIdolsOut,
            },
            Loot = new
            {
                HasChanges = lootChangeCount > 0,
                Scenarios = lootScenarios,
                Global = !loot.Global.IsDefault ? loot.Global : null,
                Categories = !loot.Categories.IsDefault ? loot.Categories : null,
                IndependentMultipliers = !loot.IndependentMultipliers.IsDefault ? loot.IndependentMultipliers : null,
                Profiles = lootProfilesOut,
                RareAffixes = loot.RareAffixScaling.Enabled || (loot.RareAffixScaling.DangerousMods?.Count ?? 0) > 0 ? loot.RareAffixScaling : null,
                Chests = !loot.Chests.IsDefault ? loot.Chests : null,
                TierBoosts = !loot.TierBoosts.IsDefault ? loot.TierBoosts : null,
                FullStackDrops = !(loot.FullStackDrops?.IsEmpty ?? true) ? loot.FullStackDrops : null,
                AntiClutter = !(loot.AntiClutter?.IsEmpty ?? true) ? loot.AntiClutter : null,
                SmartIdentify = !(loot.SmartIdentify?.IsEmpty ?? true) ? loot.SmartIdentify : null,
                ItemWeights = lootItemWeightsOut,
                BossTables = BossCatalog(loot, changedOnly: true),
                UniqueWeights = lootUniqueWeightsOut,
            },
            Exciting = new
            {
                HasChanges = exc.AnyActive,
                WellRolled = exc.WellRolled.IsActive ? exc.WellRolled : null,
                AffixTierWindow = exc.AffixTierWindow.IsActive ? exc.AffixTierWindow : null,
                PerfectRolls = exc.PerfectRolls.IsActive ? exc.PerfectRolls : null,
                Fractured = exc.SpecialMods.Fractured.Enabled ? exc.SpecialMods.Fractured : null,
                Alva = exc.SpecialMods.Alva.Enabled ? exc.SpecialMods.Alva : null,
                Veiled = exc.SpecialMods.Veiled.Enabled ? exc.SpecialMods.Veiled : null,
                Delve = exc.SpecialMods.Delve.Enabled ? exc.SpecialMods.Delve : null,
                UniqueImplicits = exc.Implicits.Enabled ? exc.Implicits : null,
                Empowered = exc.Empowered.Enabled ? exc.Empowered : null,
                ExtraFractured = exc.ExtraFractured.Enabled ? exc.ExtraFractured : null,
                Presentation = exc.Presentation,
                Scenarios = excScenarios,
                FilterRule = BuildLootFilterRule(exc),
            },
            Gamba = new
            {
                HasChanges = gambaChangeCount > 0,
                gamba.PriceByCharacterLevel,
                Chance = !gamba.Chance.IsDefault ? new
                {
                    gamba.Chance.BaseUniqueChancePct,
                    DefaultChancePct = ChanceGambaConfig.ServerChancePct,
                    gamba.Chance.UseLootWeights,
                    RareUniques = gamba.Chance.RareUniques.IsActive ? gamba.Chance.RareUniques : null,
                    Weights = gambaChanceWeights,
                } : null,
                Ancient = !gamba.Ancient.IsDefault ? new
                {
                    gamba.Ancient.UseLootWeights,
                    RareUniques = gamba.Ancient.RareUniques.IsActive ? gamba.Ancient.RareUniques : null,
                    Weights = gambaAncientWeights,
                } : null,
                Voidborn = gamba.Voidborn.IsActive ? new
                {
                    RareUniques = gamba.Voidborn.RareUniques.IsActive ? gamba.Voidborn.RareUniques : null,
                    Weights = gambaVoidbornWeights,
                } : null,
                StackedDeck = gamba.StackedDeck.IsActive ? new
                {
                    gamba.StackedDeck.UseLootWeights,
                    RareCards = gamba.StackedDeck.RareCards.IsActive ? gamba.StackedDeck.RareCards : null,
                    Weights = gambaStackedWeights,
                } : null,
                Valdo = gamba.Valdo.IsActive ? new
                {
                    gamba.Valdo.UseLootWeights,
                    gamba.Valdo.MapModsMin,
                    gamba.Valdo.MapModsMax,
                    gamba.Valdo.VoidMapChancePct,
                    gamba.Valdo.FoilOverride,
                    RareRewards = gamba.Valdo.RareRewards.IsActive ? gamba.Valdo.RareRewards : null,
                    Weights = gambaValdoWeights,
                    MapModWeights = gambaValdoModWeights,
                } : null,
                CurrencyExchange = currencyExchangeSummary,
            },
            CurrencyExchange = currencyExchangeSummary,
            Cosmetics = new
            {
                HasChanges = snap.Cosmetics.AnyActive,
                Drops = snap.Cosmetics.Drops.Enabled ? new
                {
                    snap.Cosmetics.Drops.Mode,
                    snap.Cosmetics.Drops.ScaleWithIiq,
                    snap.Cosmetics.Drops.TargetUberBoss,
                    snap.Cosmetics.Drops.TargetPinnacle,
                    snap.Cosmetics.Drops.TargetMapBoss,
                    snap.Cosmetics.Drops.TargetRare,
                    snap.Cosmetics.Drops.TargetStrongbox,
                    snap.Cosmetics.Drops.FirstPetBoost,
                } : null,
                Pets = snap.Cosmetics.Pets.Enabled ? new
                {
                    snap.Cosmetics.Pets.ProgressionMode,
                    snap.Cosmetics.Pets.PickupMode,
                    snap.Cosmetics.Pets.ParallelDualPets,
                    snap.Cosmetics.Pets.IgnoreScrollsByDefault,
                    snap.Cosmetics.Pets.ThematicBonusEnabled,
                    snap.Cosmetics.Pets.ThematicRangeBonusPct,
                    snap.Cosmetics.Pets.ThematicSpeedBonusPct,
                    snap.Cosmetics.Pets.Tiers,
                } : null,
            },
            Crafting = new
            {
                HasChanges = snap.Crafting.AnyActive || snap.EffectiveLabEnchantOrb.Enabled,
                Vaal = snap.Crafting.Vaal.Enabled ? new
                {
                    snap.Crafting.Vaal.ApplyToCorruptedDrops,
                    snap.Crafting.Vaal.Equipment,
                    snap.Crafting.Vaal.Jewels,
                    snap.Crafting.Vaal.Gems,
                    snap.Crafting.Vaal.DoubleCorrupt,
                    PoolOverridesCount = snap.Crafting.Vaal.PoolOverrides.Count,
                    InjectedModsCount = snap.Crafting.Vaal.InjectedMods.Count(x => x.Enabled),
                } : null,
                Synthesis = snap.Crafting.Synthesis.Enabled ? new
                {
                    snap.Crafting.Synthesis.MinAreaLevel,
                    snap.Crafting.Synthesis.Sources,
                    snap.Crafting.Synthesis.AllowOnUniques,
                    snap.Crafting.Synthesis.UniqueChancePct,
                    snap.Crafting.Synthesis.Weight1Implicit,
                    snap.Crafting.Synthesis.Weight2Implicits,
                    snap.Crafting.Synthesis.Weight3Implicits,
                    snap.Crafting.Synthesis.KeepRegularAffixes,
                    snap.Crafting.Synthesis.AllowSynthRerollCommand,
                    PoolOverridesCount = snap.Crafting.Synthesis.PoolOverrides.Count,
                    InjectedModsCount = snap.Crafting.Synthesis.InjectedMods.Count(x => x.Enabled),
                } : null,
                LabEnchantOrb = snap.EffectiveLabEnchantOrb.Enabled ? new
                {
                    snap.EffectiveLabEnchantOrb.Enabled,
                    snap.EffectiveLabEnchantOrb.AllowHelmet,
                    snap.EffectiveLabEnchantOrb.AllowGloves,
                    snap.EffectiveLabEnchantOrb.AllowBoots,
                    snap.EffectiveLabEnchantOrb.AllowBelt,
                    snap.EffectiveLabEnchantOrb.AllowCorrupted,
                    snap.EffectiveLabEnchantOrb.TierMode,
                    snap.EffectiveLabEnchantOrb.PreventRepeatCurrentEnchant,
                    snap.EffectiveLabEnchantOrb.EquippedSkillBiasMultiplier,
                    snap.EffectiveLabEnchantOrb.DropFromLabBosses,
                    snap.EffectiveLabEnchantOrb.LabBossDropChancePct,
                    snap.EffectiveLabEnchantOrb.DropFromLabChests,
                    snap.EffectiveLabEnchantOrb.LabChestDropChancePct,
                    snap.EffectiveLabEnchantOrb.GlobalDropChancePct,
                    TotalPoolCount = EffectiveLabEnchantCatalog.All.Count,
                } : null,
            },
            LabEnchantOrb = snap.EffectiveLabEnchantOrb.Enabled ? new
            {
                snap.EffectiveLabEnchantOrb.Enabled,
                snap.EffectiveLabEnchantOrb.AllowHelmet,
                snap.EffectiveLabEnchantOrb.AllowGloves,
                snap.EffectiveLabEnchantOrb.AllowBoots,
                snap.EffectiveLabEnchantOrb.AllowBelt,
                snap.EffectiveLabEnchantOrb.AllowCorrupted,
                snap.EffectiveLabEnchantOrb.TierMode,
                snap.EffectiveLabEnchantOrb.EquippedSkillBiasMultiplier,
                snap.EffectiveLabEnchantOrb.DropFromLabBosses,
                snap.EffectiveLabEnchantOrb.LabBossDropChancePct,
                snap.EffectiveLabEnchantOrb.DropFromLabChests,
                snap.EffectiveLabEnchantOrb.LabChestDropChancePct,
                snap.EffectiveLabEnchantOrb.GlobalDropChancePct,
                TotalPoolCount = EffectiveLabEnchantCatalog.All.Count,
            } : null,
            CadiroFated = snap.EffectiveCadiroFated.CadiroEnabled ? new
            {
                snap.EffectiveCadiroFated.CadiroEnabled,
                snap.EffectiveCadiroFated.FatedUniquesEnabled,
                snap.EffectiveCadiroFated.MapSpawnChancePct,
                snap.EffectiveCadiroFated.OffersPerSpawn,
                snap.EffectiveCadiroFated.SpawnGuards,
                snap.EffectiveCadiroFated.PerandusGoldChestsEnabled,
                snap.EffectiveCadiroFated.PriceMultiplier,
                FatedTotalCount = EffectiveCadiroFatedCatalog.FatedUniques.Count,
                FatedEnabledCount = EffectiveCadiroFatedCatalog.FatedUniques.Count(e => EffectiveCadiroFatedCatalog.EffectiveFatedWeight(snap.EffectiveCadiroFated, e) > 0.0),
            } : null,
            MirageRestored = snap.EffectiveMirageRestored.Enabled ? new
            {
                snap.EffectiveMirageRestored.Enabled,
                snap.EffectiveMirageRestored.BaseChancePct,
                snap.EffectiveMirageRestored.MinAreaLevel,
                snap.EffectiveMirageRestored.GuaranteeOnMaps,
                snap.EffectiveMirageRestored.WishChoicesCount,
                snap.EffectiveMirageRestored.EnableFaridunDaemon,
                snap.EffectiveMirageRestored.AstralChainCount,
                snap.EffectiveMirageRestored.RewardMultiplier,
                snap.EffectiveMirageRestored.ApplyFaridunLeagueVariants,
                snap.EffectiveMirageRestored.BlackBaryaDropChancePct,
                snap.EffectiveMirageRestored.WishCoinsDropMultiplier,
                snap.EffectiveMirageRestored.DjinnVaalOrbDropMultiplier,
                snap.EffectiveMirageRestored.HarvestSeedDropMultiplier,
                snap.EffectiveMirageRestored.AstrolabeDropMultiplier,
                snap.EffectiveMirageRestored.EnableWishCoins,
                snap.EffectiveMirageRestored.ZarokhAnomaliesCount,
                snap.EffectiveMirageRestored.ZarokhCacheChancePct,
                snap.EffectiveMirageRestored.AfarudUniqueDropMultiplier,
                snap.EffectiveMirageRestored.EnableExtendedWishes,
                snap.EffectiveMirageRestored.SigilWeightBonusPct,
                snap.EffectiveMirageRestored.EnableSpecialEncounters,
                snap.EffectiveMirageRestored.RidanBossChancePct,
            } : null,
            Leagues = BuildPortalLeaguesPayload(),
            Difficulty = BuildPortalDifficultyPayload(),
            ChatHub = snap.EffectiveChatHub.Enabled ? new
            {
                snap.EffectiveChatHub.Enabled,
                snap.EffectiveChatHub.MergeLanguages,
                snap.EffectiveChatHub.AutoJoinGlobal,
                snap.EffectiveChatHub.DefaultGlobalChannel,
                snap.EffectiveChatHub.AutoJoinTrade,
                snap.EffectiveChatHub.DefaultTradeChannel,
                snap.EffectiveChatHub.AutoJoinOnSay,
                snap.EffectiveChatHub.AllowWhisperAcrossLanguages,
                snap.EffectiveChatHub.BroadcastJoinNotice,
                Running = _chatHub?.IsRunning ?? false,
            } : null,
            DropFeed = snap.EffectiveDropFeed.Enabled && snap.EffectiveDropFeed.ShowOnPortal ? new
            {
                snap.EffectiveDropFeed.Enabled,
                snap.EffectiveDropFeed.AnnounceInChat,
                snap.EffectiveDropFeed.PublishToWebFeed,
                snap.EffectiveDropFeed.ShowOnPortal,
                snap.EffectiveDropFeed.IncludeUniques,
                snap.EffectiveDropFeed.MaxUniqueTier,
                snap.EffectiveDropFeed.IncludeUniqueAllowlistEnabled,
                UniqueCount = snap.EffectiveDropFeed.IncludeUniqueAllowlist.Count,
                snap.EffectiveDropFeed.IncludeBossUniques,
                snap.EffectiveDropFeed.IncludeUberUniques,
                snap.EffectiveDropFeed.IncludeFoulbornAndVestigial,
                snap.EffectiveDropFeed.IncludeReliquaryKeys,
                snap.EffectiveDropFeed.IncludeUberFragments,
                snap.EffectiveDropFeed.IncludeIdols,
                snap.EffectiveDropFeed.IncludeLeagueSpecial,
                snap.EffectiveDropFeed.IncludeSixLinks,
                snap.EffectiveDropFeed.IncludeFractured,
                snap.EffectiveDropFeed.IncludeSynthesised,
                snap.EffectiveDropFeed.IncludeInfluencedDoubleCorrupt,
                snap.EffectiveDropFeed.IncludeRareJewelsAndMaps,
                snap.EffectiveDropFeed.IncludeAwakenedAndFoil,
                snap.EffectiveDropFeed.IncludeHighLevelGems,
                snap.EffectiveDropFeed.IncludeCosmetics,
                CurrencyCount = snap.EffectiveDropFeed.IncludeCurrencyAllowlist.Count,
                CardCount = snap.EffectiveDropFeed.IncludeCardAllowlist.Count,
                ScarabCount = snap.EffectiveDropFeed.IncludeScarabAllowlist.Count,
                TotalEntries = _dropFeed?.GetStats(publicOnly: true).TotalEntries ?? 0,
            } : null,
            DeathRecap = snap.EffectiveDeathRecap.Enabled && snap.EffectiveDeathRecap.ShowOnPortal ? new
            {
                snap.EffectiveDeathRecap.Enabled,
                snap.EffectiveDeathRecap.ShowOnPortal,
                snap.EffectiveDeathRecap.MaskAccountNames,
                snap.EffectiveDeathRecap.MaskCharacterNames,
                snap.EffectiveDeathRecap.WindowSeconds,
                snap.EffectiveDeathRecap.MaxHistoryEntries,
                TotalEntries = _deathRecap?.GetStats(publicOnly: true).TotalEntries ?? 0,
            } : null,
        };
        if (snap.Trees is not { IsEmpty: false } trees) return summary;
        var result = JsonSerializer.SerializeToNode(summary, JsonOptions)!.AsObject();
        result["counts"]!["trees"] = trees.Count;
        result["trees"] = JsonSerializer.SerializeToNode(new
        {
            characterNodes = trees.CharacterNodes.Count, masteryEffects = trees.MasteryEffects.Count,
            atlasNodes = trees.AtlasNodes.Count, breach = trees.Breach.Count, breachNodes = trees.Breach.NodeOverrides.Count
        });
        return result;
    }

    object BuildPortalUniqueCard(UniqueDescriptor u, UniqueOverride ov, bool compact)
    {
        var disImp = new HashSet<int>(ov.DisabledImplicits ?? []);
        var disExp = new HashSet<int>(ov.DisabledExplicits ?? []);
        var impRanges = (ov.ImplicitRanges ?? []).ToDictionary(r => (r.ModIndex, r.Stat));
        var expRanges = (ov.ExplicitRanges ?? []).ToDictionary(r => (r.ModIndex, r.Stat));

        if (compact)
        {
            static int CountChanged(IReadOnlyList<UniqueModLine> lines, HashSet<int> disabled,
                Dictionary<(int, int), UniqueModRangeOverride> ranges) =>
                lines.Count(line => disabled.Contains(line.Index) || line.Stats.Any(s =>
                    ranges.TryGetValue((line.Index, s.StatIndex), out var r) && (r.Min != s.DefaultMin || r.Max != s.DefaultMax)));
            return new
            {
                u.Name, IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName), ov.RequiredLevel,
                ModCount = CountChanged(u.StockImplicits, disImp, impRanges) + CountChanged(u.StockExplicits, disExp, expRanges)
                    + (ov.AddedImplicits?.Count ?? 0) + (ov.AddedExplicits?.Count ?? 0)
            };
        }

        List<object> MapChangedNative(IReadOnlyList<UniqueModLine> lines, HashSet<int> disabled, Dictionary<(int, int), UniqueModRangeOverride> ranges)
        {
            var result = new List<object>();
            foreach (var line in lines)
            {
                bool isDis = disabled.Contains(line.Index);
                bool hasRangeChange = false;
                var customList = new List<UniqueStatRange>(line.Stats.Count);
                foreach (var s in line.Stats)
                {
                    if (ranges.TryGetValue((line.Index, s.StatIndex), out var r) && (r.Min != s.DefaultMin || r.Max != s.DefaultMax))
                    {
                        hasRangeChange = true;
                        customList.Add(new UniqueStatRange(s.StatIndex, r.Min, r.Max));
                    }
                    else
                    {
                        customList.Add(new UniqueStatRange(s.StatIndex, s.DefaultMin, s.DefaultMax));
                    }
                }
                if (!isDis && !hasRangeChange) continue;
                string afterDesc = isDis ? line.Description : _uniqueCatalog.FormatModWithRanges(line.ModId, customList);
                result.Add(new
                {
                    Kind = isDis ? "disabled" : "modified",
                    Before = line.Description,
                    After = afterDesc,
                });
            }
            return result;
        }

        List<object> MapAdded(List<UniqueAddedMod>? added)
        {
            var result = new List<object>();
            if (added is null) return result;
            foreach (var a in added)
            {
                string desc = _uniqueCatalog.FormatModWithRanges(a.ModId, a.Ranges);
                result.Add(new { Kind = "added", Before = (string?)null, After = desc });
            }
            return result;
        }

        var implicits = MapChangedNative(u.StockImplicits, disImp, impRanges);
        implicits.AddRange(MapAdded(ov.AddedImplicits));

        var explicits = MapChangedNative(u.StockExplicits, disExp, expRanges);
        explicits.AddRange(MapAdded(ov.AddedExplicits));

        return new
        {
            IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName),
            u.Key,
            u.Name,
            u.BaseName,
            u.Category,
            DefaultRequiredLevel = u.DefaultRequiredLevel,
            RequiredLevel = ov.RequiredLevel,
            Implicits = implicits,
            Explicits = explicits,
        };
    }

    static List<object> BuildIdolScalingScenarios(IdolMapScalingConfig s)
    {
        var cases = new (string Key, double Mods, double Cells, double Count, double SizeWeight)[]
        {
            ("scen1", 4, 1, 1, s.Weight1x1),
            ("scen10", 12, 10, 3, s.Weight2x2 * 2 + s.Weight2Cell),
            ("scen16", 16, 16, 4, s.Weight2x2 * 4),
            ("scen32", 44, 32, 12, s.Weight2x2 * 4 + s.Weight3Cell * 2 + s.Weight2Cell * 4 + s.Weight1x1 * 2),
        };
        var result = new List<object>(cases.Length);
        foreach (var c in cases)
        {
            double units = s.Mode.ToLowerInvariant() switch
            {
                "size" => c.SizeWeight,
                "cells" => c.Cells,
                "count" => c.Count,
                _ => c.Mods,
            };
            double eff = Math.Max(0, units - s.FreeThreshold);
            double factor = eff > 0 ? Math.Pow(eff, Math.Max(0.1, s.Exponent)) : 0;
            double life = eff > 0 ? Math.Round(s.BaseLifePct + s.PerUnitLifePct * factor, 1) : 0;
            double dmg = eff > 0 ? Math.Round(s.BaseDamagePct + s.PerUnitDamagePct * factor, 1) : 0;
            double spd = eff > 0 ? Math.Round(s.BaseSpeedPct + s.PerUnitSpeedPct * factor, 1) : 0;
            double extra = eff > 0 && !string.Equals(s.ExtraStat, "none", StringComparison.OrdinalIgnoreCase)
                ? Math.Round(s.BaseExtraValue + s.PerUnitExtraValue * factor, 1)
                : 0;
            result.Add(new
            {
                c.Key,
                Units = Math.Round(units, 1),
                EffectiveUnits = Math.Round(eff, 1),
                LifePct = life,
                DamagePct = dmg,
                SpeedPct = spd,
                ExtraValue = extra,
                s.ExtraStat,
            });
        }
        return result;
    }

    static List<object> BuildLootScenarios(LootBalanceConfig loot)
    {
        var defs = new (string Key, string ProfileKey, int Affixes)[]
        {
            ("normal", "normal", 0),
            ("rare4", "rare", 4),
            ("mapBoss", "map_boss", 0),
            ("uber", "uber_boss", 0),
        };
        var result = new List<object>(defs.Length);
        foreach (var d in defs)
        {
            var p = loot.MonsterProfiles.TryGetValue(d.ProfileKey, out var prof) ? prof : new MonsterLootProfile();
            int extraAff = d.Affixes > 0 && loot.RareAffixScaling.Enabled ? Math.Max(0, d.Affixes - loot.RareAffixScaling.MinAffixes) : 0;
            double iiq = loot.Global.Quantity * p.Quantity * (1.0 + extraAff * loot.RareAffixScaling.IiqPerAffix / 100.0);
            double iir = loot.Global.Rarity * p.Rarity * (1.0 + extraAff * loot.RareAffixScaling.IirPerAffix / 100.0);
            double gold = loot.Global.Gold * p.Gold * (1.0 + extraAff * loot.RareAffixScaling.GoldPerAffix / 100.0);
            double maps = loot.Global.Maps * p.Maps;
            var ind = LootBalanceHooks.EffectiveIndependent(loot);
            double cards = ind.DivinationCards * p.Cards * (1.0 + extraAff * loot.RareAffixScaling.CardsPerAffix / 100.0);
            double scarabs = ind.Scarabs * p.Scarabs * (1.0 + extraAff * loot.RareAffixScaling.ScarabsPerAffix / 100.0);
            result.Add(new
            {
                d.Key,
                Iiq = Math.Round(iiq, 2),
                Iir = Math.Round(iir, 2),
                Gold = Math.Round(gold, 2),
                Maps = Math.Round(maps, 2),
                Cards = Math.Round(cards, 2),
                Scarabs = Math.Round(scarabs, 2),
            });
        }
        return result;
    }

    static List<object> BuildExcitingScenarios(ExcitingBalanceConfig exc)
    {
        double MultFor(string key, int affixes)
        {
            double baseM = exc.Scaling.MonsterMultipliers.TryGetValue(key, out double v) && v > 0 ? v : 1.0;
            if (affixes > 0 && exc.Scaling.RareAffixBonusPct > 0)
                baseM *= 1.0 + affixes * (exc.Scaling.RareAffixBonusPct / 100.0);
            return baseM;
        }
        static double Pct(bool enabled, int oneIn, double mult) =>
            !enabled || oneIn <= 0 ? 0.0 : Math.Round(Math.Min(100.0, (100.0 / oneIn) * mult), 3);

        var defs = new (string Key, string ProfileKey, int Affixes)[]
        {
            ("normal", "normal", 0),
            ("rare4", "rare", 4),
            ("mapBoss", "map_boss", 0),
            ("uber", "uber_boss", 0),
        };
        var result = new List<object>(defs.Length);
        foreach (var d in defs)
        {
            double m = MultFor(d.ProfileKey, d.Affixes);
            result.Add(new
            {
                d.Key,
                Multiplier = Math.Round(m, 2),
                FracturedPct = Pct(exc.SpecialMods.Fractured.Enabled, exc.SpecialMods.Fractured.ChanceOneIn, m),
                AlvaPct = Pct(exc.SpecialMods.Alva.Enabled, exc.SpecialMods.Alva.ChanceOneIn, m),
                VeiledPct = Pct(exc.SpecialMods.Veiled.Enabled, exc.SpecialMods.Veiled.ChanceOneIn, m),
                DelvePct = Pct(exc.SpecialMods.Delve.Enabled, exc.SpecialMods.Delve.ChanceOneIn, m),
                UniqueImplicitPct = Pct(exc.Implicits.Enabled, exc.Implicits.ChanceOne, m),
                EmpoweredPct = Pct(exc.Empowered.Enabled, exc.Empowered.ChanceOneIn, m),
                ExtraFracturedPct = Pct(exc.ExtraFractured.Enabled, exc.ExtraFractured.ChanceOneIn, m),
            });
        }
        return result;
    }

    static string BuildLootFilterRule(ExcitingBalanceConfig exc)
    {
        var lines = new List<string>
        {
            "# Balance Studio — Highlight Exciting / Special Drops",
        };
        if (exc.Presentation.MarkSynthesised)
        {
            lines.Add("Show");
            lines.Add("    SynthesisedItem True");
            lines.Add("    SetFontSize 42");
            lines.Add("    SetTextColor 255 215 110 255");
            lines.Add("    SetBorderColor 255 200 60 255");
            lines.Add("    SetBackgroundColor 40 28 10 245");
            lines.Add("    PlayAlertSound 6 300");
            lines.Add("    MinimapIcon 0 Yellow Star");
            lines.Add("    PlayEffect Yellow");
            lines.Add("");
        }
        if (exc.SpecialMods.Fractured.Enabled || exc.ExtraFractured.Enabled)
        {
            lines.Add("Show");
            lines.Add("    FracturedItem True");
            lines.Add("    SetFontSize 38");
            lines.Add("    SetTextColor 162 145 98 255");
            lines.Add("    SetBorderColor 162 145 98 255");
            lines.Add("    SetBackgroundColor 24 22 18 240");
            lines.Add("    PlayAlertSound 2 220");
            lines.Add("    MinimapIcon 1 Brown Diamond");
            lines.Add("    PlayEffect Brown");
        }
        return string.Join(Environment.NewLine, lines).TrimEnd();
    }

    sealed record LoginRequest(string? Password);
    sealed record PasswordChangeRequest(string? NewPassword, bool Clear = false);
    sealed record AccessSaveRequest(
        bool? CommandFirewallEnabled,
        bool? AllowLockoutWithEmptyAdmins,
        string? FirewallMode,
        List<string>? AdminAccounts,
        List<string>? WhitelistCommands,
        List<string>? BlacklistCommands,
        bool? BypassPasswordOnLocalhost,
        bool? ListenExternal,
        bool? PortalPortEnabled,
        int? PortalPort,
        string? PortalTitle,
        string? PortalWelcome,
        string? PublicHostHint,
        string? BugCommandAccess = null,
        string? RespecCommandAccess = null,
        string? InGameLanguage = null);
}
