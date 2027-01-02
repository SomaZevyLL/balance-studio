using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandlePresetsApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/profiles")
        {
            var currentV14 = V14Registry.Shared.ProjectForPresetScope("all", _state.Current.EffectiveV14) ?? V14Config.Empty;
            var current = JsonSerializer.SerializeToElement(_state.Current with { V14 = currentV14 }, JsonOptions);
            var profiles = BuiltInLeagueProfiles.All.Select(p => new
            {
                p.Id, p.Name, p.NameEn, p.Description, p.DescriptionEn, p.BuiltIn,
                Iiq = p.IIQ, Iir = p.IIR, p.Gold, p.Chest, p.Hp, p.Damage, p.Xp, p.Speed, Wildwood = p.Forest, p.Wisps,
                p.Divine, p.Fracture, Sacred = p.Fracture, p.Mirror, HinekorasLock = p.Mirror,
                p.Rare, p.Chance, p.Uber, p.Rolls, p.Gamble,
                Matches = JsonElement.DeepEquals(current, JsonSerializer.SerializeToElement(p.Build() with { V14 = V14Config.Empty }, JsonOptions)),
            }).ToArray();
            await WriteJsonAsync(ctx, 200, new { Profiles = profiles }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/profiles/apply")
        {
            if (ctx.Request.LocalEndPoint?.Port != _port)
            {
                await WriteJsonAsync(ctx, 403, new { Error = $"Только порт {_port} / Port {_port} only" }).ConfigureAwait(false);
                return true;
            }
            PresetIdRequest? req;
            try { req = await ReadJsonAsync<PresetIdRequest>(ctx).ConfigureAwait(false); }
            catch (JsonException) { req = null; }
            if (BuiltInLeagueProfiles.Find(req?.Id) is not { } profile)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Неизвестный профиль / Unknown profile" }).ConfigureAwait(false);
                return true;
            }
            var safety = _state.ApplyProfile(profile.Build(), _revisions);
            await SyncBalanceAsync().ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new { Ok = true, profile.Id, Version = _state.Version, SafetyRevision = safety }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/presets")
        {
            string? scope = ctx.Request.QueryString["scope"];
            var list = _presets.List(scope).Select(p => new
            {
                p.Id,
                p.Scope,
                CombinedDifficulty = p.Scope == "difficulty" && p.Data.Difficulty is not null,
                p.Name,
                p.NameEn,
                p.Description,
                p.DescriptionEn,
                p.BuiltIn,
                p.UpdatedAt,
            }).ToList();

            await WriteJsonAsync(ctx, 200, new { Scope = scope ?? "all", Presets = list }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/presets/export")
        {
            string? id = ctx.Request.QueryString["id"];
            var preset = !string.IsNullOrWhiteSpace(id) ? _presets.Find(id) : null;
            if (preset is null)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Preset not found" }).ConfigureAwait(false);
                return true;
            }
            if (preset.Data.TreeMultipliers != null && !IsLocalRequest(ctx))
                preset = preset with { Data = preset.Data with { TreeMultipliers = null } };
            await WriteJsonAsync(ctx, 200, preset).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/presets/save")
        {
            var req = await ReadJsonAsync<PresetSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Scope) || string.IsNullOrWhiteSpace(req.Name))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Scope and Name are required" }).ConfigureAwait(false);
                return true;
            }
            if (BuiltInLeagueProfiles.Find(req.OverwriteId) is not null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Профиль защищён / Read-only profile" }).ConfigureAwait(false);
                return true;
            }
            var saved = _presets.SaveFromCurrent(req.Scope, req.Name, req.OverwriteId, req.Description);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Preset = new
                {
                    saved.Id,
                    saved.Scope,
                    saved.Name,
                    saved.NameEn,
                    saved.Description,
                    saved.DescriptionEn,
                    saved.BuiltIn,
                    saved.UpdatedAt,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/presets/apply")
        {
            PresetIdRequest? req;
            try { req = await ReadJsonAsync<PresetIdRequest>(ctx).ConfigureAwait(false); }
            catch (JsonException) { req = null; }
            if (req is null || string.IsNullOrWhiteSpace(req.Id))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Preset id is required" }).ConfigureAwait(false);
                return true;
            }
            if (!IsLocalRequest(ctx) && _presets.Find(req.Id)?.Data.TreeMultipliers is { } tree && tree != _state.Current.EffectiveTreeMultipliers)
            {
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "local_only" });
                return true;
            }
            var applied = await _presets.ApplyAsync(req.Id).ConfigureAwait(false);
            if (applied is null)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Preset not found" }).ConfigureAwait(false);
                return true;
            }
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                AppliedScope = applied.Scope,
                AppliedName = applied.Name,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/presets/delete")
        {
            var req = await ReadJsonAsync<PresetIdRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Id))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Preset id is required" }).ConfigureAwait(false);
                return true;
            }
            bool ok = _presets.Delete(req.Id);
            if (!ok)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Cannot delete preset (not found or built-in)" }).ConfigureAwait(false);
                return true;
            }
            await WriteJsonAsync(ctx, 200, new { Ok = true }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/presets/import")
        {
            PresetImportRequest? req;
            PresetPayload? payload;
            try
            {
                req = await ReadJsonAsync<PresetImportRequest>(ctx).ConfigureAwait(false);
                payload = req is null || string.IsNullOrWhiteSpace(req.Name)
                    ? null : ParsePresetData(req.Scope, req.Data);
            }
            catch (JsonException)
            {
                req = null;
                payload = null;
            }
            if (req is null || payload is null)
            {
                await WriteJsonAsync(ctx, 400, new
                {
                    Ok = false, Code = "invalid_preset",
                    Error = "Invalid preset JSON. Check name, scope and matching data sections.",
                }).ConfigureAwait(false);
                return true;
            }
            if (payload.TreeMultipliers != null && !IsLocalRequest(ctx))
            {
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "local_only" });
                return true;
            }
            var saved = _presets.SavePayload(req.Scope, req.Name, payload, overwriteId: null, description: req.Description);
            if (req.ApplyImmediately)
                await _presets.ApplyAsync(saved.Id).ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Preset = new
                {
                    saved.Id,
                    saved.Scope,
                    saved.Name,
                    saved.NameEn,
                    saved.Description,
                    saved.DescriptionEn,
                    saved.BuiltIn,
                    saved.UpdatedAt,
                },
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    static PresetPayload? ParsePresetData(string? scope, JsonElement data)
    {
        if (string.IsNullOrWhiteSpace(scope) || !PresetManager.ValidScopes.Contains(scope.Trim())
            || data.ValueKind != JsonValueKind.Object) return null;

        string target = scope.Trim().ToLowerInvariant();
        var payload = data.Deserialize<PresetPayload>(JsonOptions);
        var sections = JsonOptions.GetTypeInfo(typeof(PresetPayload)).Properties;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var section in data.EnumerateObject())
        {
            if (section.Value.ValueKind == JsonValueKind.Null) continue; // Older exports include null siblings.
            var field = sections.FirstOrDefault(p => p.Name.Equals(section.Name, StringComparison.OrdinalIgnoreCase));
            if (field is null || !seen.Add(field.Name) || section.Value.ValueKind != JsonValueKind.Object)
                return null;
            if (!PresetManager.Allows(target, field.Name))
            {
                // Earlier gamba exports also included two unrelated sections.
                if (target == "gamba" && field.Name is "labEnchantOrb" or "cadiroFated")
                {
                    payload = payload! with { LabEnchantOrb = null, CadiroFated = null };
                    continue;
                }
                return null;
            }

            // Empty override maps are valid exports. Config objects must contain a recognized setting.
            if (field.Name is "gems" or "uniques")
            {
                Type entryType = field.Name == "gems" ? typeof(GemOverride) : typeof(UniqueOverride);
                foreach (var entry in section.Value.EnumerateObject())
                    if (string.IsNullOrWhiteSpace(entry.Name) || !HasSetting(entry.Value, entryType)) return null;
            }
            else if (field.Name == "v14")
            {
                if (!V14Config.TryParsePresetSection(target, section.Value, V14Registry.Shared, out var parsedV14))
                    return null;
                payload = payload! with { V14 = parsedV14 };
            }
            else if (!HasSetting(section.Value, field.PropertyType)) return null;
        }
        if (seen.Contains("paragon") && !seen.Contains("campaign")) return null;
        if (seen.Contains("difficulty") && (seen.Contains("monsters") || seen.Contains("campaign"))) return null;
        if (payload?.Trees is { } trees)
        {
            try { payload = payload with { Trees = PassiveTreesConfig.Normalize(trees, strict: true) }; }
            catch (ArgumentException) { return null; }
        }
        if (payload?.Cosmetics is { } cosmetics)
            payload = payload with { Cosmetics = BalanceStudioState.NormalizeCosmetics(cosmetics) };
        if (payload?.Affliction is { InRange: false }) return null;
        if (payload?.FastCampaign is { InRange: false }) return null;
        bool hasNonEmptyV14 = payload?.V14 is { Sections.Count: > 0 };
        if (seen.Count == 1 && seen.Contains("v14") && !hasNonEmptyV14) return null;
        return seen.Count > 0 && (target == "all" || seen.Contains(target)
            || (seen.Contains("v14") && hasNonEmptyV14)
            || target == "cadiro" && seen.Contains("cadiroFated")
            || target == "mirage" && seen.Contains("mirageRestored")
            || target == "gems" && seen.Contains("awakened")
            || target == "difficulty" && seen.Contains("monsters")) ? payload : null;
    }

    static bool HasSetting(JsonElement value, Type type)
    {
        if (value.ValueKind != JsonValueKind.Object) return false;
        var fields = JsonOptions.GetTypeInfo(type).Properties;
        return value.EnumerateObject().Any(item => item.Value.ValueKind != JsonValueKind.Null
            && fields.Any(p => p.Set is not null && p.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)));
    }

    sealed record PresetSaveRequest(string Scope, string Name, string? OverwriteId = null, string? Description = null);
    sealed record PresetIdRequest(string Id);
    sealed record PresetImportRequest(string Scope, string Name, JsonElement Data, string? Description = null, bool ApplyImmediately = false);
}
