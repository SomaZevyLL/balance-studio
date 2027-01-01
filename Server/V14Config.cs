using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public enum V14SheetKind
{
    F,
    R,
    O,
}

public sealed record V14PublicRule(
    string Slug,
    string TitleRu,
    string TitleEn,
    string ValueRu,
    string ValueEn,
    bool RequiresPlayerPublication = false)
{
    public const int MaxTextLength = 96;

    public static bool TryNormalize(V14PublicRule? raw, out V14PublicRule normalized)
    {
        normalized = default!;
        if (raw is null || !V14Config.IsValidSlug(raw.Slug)) return false;

        string? titleRu = CleanRuleText(raw.TitleRu);
        string? titleEn = CleanRuleText(raw.TitleEn);
        string? valueRu = CleanRuleText(raw.ValueRu);
        string? valueEn = CleanRuleText(raw.ValueEn);
        if (titleRu is null || titleEn is null || valueRu is null || valueEn is null)
            return false;
        if (V14JsonStrict.HasCyrillic(titleEn) || V14JsonStrict.HasCyrillic(valueEn))
            return false;

        normalized = new V14PublicRule(
            raw.Slug,
            titleRu,
            titleEn,
            valueRu,
            valueEn,
            raw.RequiresPlayerPublication);
        return true;
    }

    static string? CleanRuleText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var sb = new StringBuilder(Math.Min(value.Length, MaxTextLength));
        bool prevSpace = false;
        foreach (char ch in value.Trim())
        {
            if (char.IsControl(ch) || char.IsWhiteSpace(ch))
            {
                if (!prevSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
                continue;
            }
            if (sb.Length >= MaxTextLength) break;
            sb.Append(ch);
            prevSpace = false;
        }
        string clean = sb.ToString().Trim();
        return clean.Length is >= 1 and <= MaxTextLength ? clean : null;
    }
}

public sealed record V14ValidationResult(
    bool Ok,
    JsonElement NormalizedConfig,
    bool IsActive,
    int ErrorStatus = 400,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static V14ValidationResult Success(JsonElement normalized, bool isActive) =>
        new(true, normalized.Clone(), isActive);

    public static V14ValidationResult Fail(int status, string code, string message) =>
        new(false, default, false, status, code, message);
}

public sealed record V14PatchEntry(
    string Slug,
    string ParentTab,
    string TargetKey,
    string TitleRu,
    string TitleEn,
    string DetailRu,
    string DetailEn);

public sealed record V14SectionDescriptor
{
    public required string Slug { get; init; }
    public required string ParentTab { get; init; }
    public string? PresetScope { get; init; }
    public required string TargetKey { get; init; }
    public required string TitleRu { get; init; }
    public required string TitleEn { get; init; }
    public V14SheetKind Kind { get; init; } = V14SheetKind.F;
    public bool IsPrivate { get; init; } = false;
    public bool PublishRules { get; init; } = false;
    public bool RequiresPlayerPublication { get; init; } = false;
    public bool? AllowSettingsRevision { get; init; }
    public string? CompatibilitySubsystem { get; init; }
    public Func<JsonElement>? DefaultConfig { get; init; }
    public Func<JsonElement, bool, V14ValidationResult>? Validate { get; init; }
    public Func<JsonElement, bool>? IsActive { get; init; }
    public Func<BalanceSnapshot, object?>? BuildMeta { get; init; }
    public Func<StudioHttpContext?, BalanceSnapshot, object?>? BuildMetaForContext { get; init; }
    public Func<StudioHttpContext, BalanceSnapshot, Task<(int Status, object Payload)>>? HandleReadAsync { get; init; }
    public Func<StudioHttpContext, BalanceSnapshot, JsonElement, Task<(int Status, object Payload)>>? HandleOperationAsync { get; init; }
    public Func<JsonElement, IReadOnlyList<V14PublicRule>>? BuildRules { get; init; }
    public Func<JsonElement, (string DetailRu, string DetailEn)?>? DescribeChange { get; init; }
    public Func<JsonElement, bool>? HasGuestChanges { get; init; }
    public Func<JsonElement, string, object?>? PrepareActivation { get; init; }
    public Func<object?, string, IDisposable?>? CommitActivation { get; init; }

    [JsonIgnore]
    public string EffectivePresetScope =>
        string.IsNullOrWhiteSpace(PresetScope) ? ParentTab : PresetScope.Trim().ToLowerInvariant();

    [JsonIgnore]
    public bool AllowsPresets =>
        Kind == V14SheetKind.F
        && !IsPrivate
        && !string.Equals(EffectivePresetScope, "access", StringComparison.OrdinalIgnoreCase)
        && PresetManager.ValidScopes.Contains(EffectivePresetScope);

    [JsonIgnore]
    public bool AllowsBalanceRevision => Kind == V14SheetKind.F && (AllowSettingsRevision ?? !IsPrivate);

    [JsonIgnore]
    public bool AllowsGuestPatchNotes => Kind == V14SheetKind.F && !IsPrivate;

    [JsonIgnore]
    public bool AllowsPublicRules => Kind == V14SheetKind.F && !IsPrivate && PublishRules;
}

public static class V14JsonStrict
{
    static readonly JsonReaderOptions StrictReaderOptions = new()
    {
        CommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
        MaxDepth = 32,
    };

    static readonly JsonDocumentOptions StrictDocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
        MaxDepth = 32,
    };

    public static readonly JsonElement EmptyObjectElement = ParseConstant("{}");

    static JsonElement ParseConstant(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    public static bool HasCyrillic(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (char ch in text)
        {
            if (ch is >= (char)0x0400 and <= (char)0x052F)
                return true;
        }
        return false;
    }

    public static bool IsStrictCamelCase(string? name)
    {
        if (string.IsNullOrEmpty(name) || !char.IsAsciiLetterLower(name[0]))
            return false;
        for (int i = 1; i < name.Length; i++)
        {
            if (!char.IsAsciiLetterOrDigit(name[i]))
                return false;
        }
        return true;
    }

    public static bool TryParseStrictObject(ReadOnlySpan<byte> utf8, out JsonElement root, out string error)
    {
        root = default;
        if (utf8.IsEmpty)
        {
            error = "Request body is empty.";
            return false;
        }

        if (!ValidateNoDuplicateKeys(utf8, out error))
            return false;

        try
        {
            using var doc = JsonDocument.Parse(utf8.ToArray(), StrictDocOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = "JSON root must be an object.";
                return false;
            }
            root = doc.RootElement.Clone();
            error = "";
            return true;
        }
        catch (JsonException)
        {
            error = "Invalid JSON payload.";
            return false;
        }
    }

    public static bool ValidateNoDuplicateKeys(ReadOnlySpan<byte> utf8, out string error)
    {
        try
        {
            var reader = new Utf8JsonReader(utf8, StrictReaderOptions);
            var objectKeys = new Stack<HashSet<string>>();
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                        objectKeys.Push(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                        break;
                    case JsonTokenType.EndObject:
                        if (objectKeys.Count > 0) objectKeys.Pop();
                        break;
                    case JsonTokenType.PropertyName:
                        string propName = reader.GetString() ?? "";
                        if (objectKeys.Count > 0 && !objectKeys.Peek().Add(propName))
                        {
                            error = $"Duplicate JSON property '{propName}'.";
                            return false;
                        }
                        break;
                }
            }
            error = "";
            return true;
        }
        catch (JsonException)
        {
            error = "Invalid JSON payload.";
            return false;
        }
    }

    public static bool CheckAllowedKeys(JsonElement obj, IReadOnlySet<string> allowedExactKeys, out string? unknownKey)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            unknownKey = "";
            return false;
        }
        foreach (var prop in obj.EnumerateObject())
        {
            if (!allowedExactKeys.Contains(prop.Name))
            {
                unknownKey = prop.Name;
                return false;
            }
        }
        unknownKey = null;
        return true;
    }

    public static bool TryGetStrictInt64(JsonElement el, out long value)
    {
        value = 0;
        return el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out value);
    }

    public static bool TryGetStrictInt32(JsonElement el, out int value)
    {
        value = 0;
        return el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out value);
    }

    public static bool TryGetStrictDouble(JsonElement el, out double value)
    {
        value = 0;
        return el.ValueKind == JsonValueKind.Number
            && el.TryGetDouble(out value)
            && double.IsFinite(value);
    }

    public static bool TryGetStrictBool(JsonElement el, out bool value)
    {
        if (el.ValueKind == JsonValueKind.True) { value = true; return true; }
        if (el.ValueKind == JsonValueKind.False) { value = false; return true; }
        value = false;
        return false;
    }

    public static bool TryGetStrictString(JsonElement el, out string value)
    {
        if (el.ValueKind == JsonValueKind.String)
        {
            value = el.GetString() ?? "";
            return true;
        }
        value = "";
        return false;
    }
}

[JsonConverter(typeof(V14ConfigJsonConverter))]
public sealed record V14Config
{
    public const int CurrentSchema = 1;
    public static readonly V14Config Empty = new(CurrentSchema, ImmutableDictionary<string, JsonElement>.Empty);

    static readonly JsonSerializerOptions SerializeOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    static readonly JsonDocumentOptions DiskDocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        MaxDepth = 32,
    };

    public int Schema { get; }
    public ImmutableDictionary<string, JsonElement> Sections { get; }

    public V14Config(int schema, ImmutableDictionary<string, JsonElement>? sections)
    {
        Schema = schema <= 0 ? CurrentSchema : schema;
        Sections = sections is null
            ? ImmutableDictionary<string, JsonElement>.Empty
            : sections.KeyComparer == StringComparer.Ordinal
                ? sections
                : sections.WithComparers(StringComparer.Ordinal);
    }

    [JsonIgnore]
    public bool IsEmpty => Sections.Count == 0;

    public bool Equals(V14Config? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null || Schema != other.Schema || Sections.Count != other.Sections.Count)
            return false;
        foreach (var (k, v) in Sections)
        {
            if (!other.Sections.TryGetValue(k, out var ov) || !JsonElement.DeepEquals(v, ov))
                return false;
        }
        return true;
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Schema);
        hc.Add(Sections.Count);
        foreach (string key in Sections.Keys.OrderBy(k => k, StringComparer.Ordinal))
            hc.Add(key, StringComparer.Ordinal);
        return hc.ToHashCode();
    }

    public static bool IsValidSlug(string? slug)
    {
        if (string.IsNullOrEmpty(slug) || slug.Length > 48)
            return false;
        if (!char.IsAsciiLetterLower(slug[0]) && !char.IsAsciiDigit(slug[0]))
            return false;
        for (int i = 1; i < slug.Length; i++)
        {
            char ch = slug[i];
            if (!(char.IsAsciiLetterLower(ch) || char.IsAsciiDigit(ch) || ch is '_' or '-'))
                return false;
        }
        return true;
    }

    public V14Config WithSection(string slug, JsonElement? config)
    {
        if (!IsValidSlug(slug))
            throw new ArgumentException($"Invalid V14 section slug '{slug}'.", nameof(slug));
        var next = config is { } el
            ? Sections.SetItem(slug, el.Clone())
            : Sections.Remove(slug);
        return new V14Config(CurrentSchema, next);
    }

    public V14Config MergeSections(IReadOnlyDictionary<string, JsonElement> sectionsToMerge, V14Registry registry)
    {
        if (sectionsToMerge.Count == 0) return this;
        var builder = Sections.ToBuilder();
        foreach (var (slug, raw) in sectionsToMerge)
        {
            if (!IsValidSlug(slug)) continue;
            var desc = registry.Find(slug);
            if (desc is null || desc.Kind != V14SheetKind.F) continue;
            if (raw.ValueKind == JsonValueKind.Null)
            {
                builder.Remove(slug);
                continue;
            }
            if (desc.Validate is not null)
            {
                var res = desc.Validate(raw, false);
                if (!res.Ok) continue;
                var def = desc.DefaultConfig?.Invoke() ?? V14JsonStrict.EmptyObjectElement;
                if (!res.IsActive && JsonElement.DeepEquals(res.NormalizedConfig, def))
                    builder.Remove(slug);
                else
                    builder[slug] = res.NormalizedConfig.Clone();
            }
            else if (raw.ValueKind == JsonValueKind.Object)
            {
                builder[slug] = raw.Clone();
            }
        }
        return new V14Config(CurrentSchema, builder.ToImmutable());
    }

    public static V14Config Normalize(V14Config? cfg, V14Registry registry, bool strict = false)
    {
        if (cfg is null || cfg.Sections.Count == 0)
            return Empty;

        var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        foreach (var (slug, raw) in cfg.Sections)
        {
            if (!IsValidSlug(slug))
            {
                if (strict) throw new ArgumentException($"Invalid V14 section slug '{slug}'.");
                continue;
            }
            if (raw.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                continue;

            var desc = registry.Find(slug);
            if (desc is null)
            {
                if (strict) throw new ArgumentException($"Unknown V14 section '{slug}'.");
                // Unknown sections loaded from disk are preserved without activation.
                if (raw.ValueKind == JsonValueKind.Object)
                    builder[slug] = raw.Clone();
                continue;
            }
            if (desc.Kind != V14SheetKind.F)
            {
                if (strict) throw new ArgumentException($"Section '{slug}' is not a configurable F section.");
                continue;
            }
            if (desc.Validate is not null)
            {
                var res = desc.Validate(raw, strict);
                if (!res.Ok)
                {
                    if (strict) throw new ArgumentException(res.ErrorMessage ?? $"Invalid section '{slug}'.");
                    continue;
                }
                var def = desc.DefaultConfig?.Invoke() ?? V14JsonStrict.EmptyObjectElement;
                if (!res.IsActive && JsonElement.DeepEquals(res.NormalizedConfig, def))
                    continue;
                builder[slug] = res.NormalizedConfig.Clone();
            }
            else if (raw.ValueKind == JsonValueKind.Object)
            {
                builder[slug] = raw.Clone();
            }
            else if (strict)
            {
                throw new ArgumentException($"Section '{slug}' must be a JSON object.");
            }
        }
        return builder.Count == 0 ? Empty : new V14Config(CurrentSchema, builder.ToImmutable());
    }

    public static V14Config ParseFromDisk(string? json, V14Registry registry, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Empty;
        try
        {
            using var doc = JsonDocument.Parse(json, DiskDocOptions);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                log("[v14] ignoring non-object config file");
                return Empty;
            }

            if (root.TryGetProperty("schema", out var schemaEl))
            {
                if (schemaEl.ValueKind != JsonValueKind.Number || !schemaEl.TryGetInt32(out int schema) || schema <= 0)
                {
                    log("[v14] ignoring config file with invalid schema");
                    return Empty;
                }
                if (schema > CurrentSchema)
                {
                    log($"[v14] unsupported future schema {schema}; falling back to defaults");
                    return Empty;
                }
            }

            if (!TryGetPropertyIgnoreCase(root, "sections", out var sectionsEl) || sectionsEl.ValueKind == JsonValueKind.Null)
                return Empty;
            if (sectionsEl.ValueKind != JsonValueKind.Object)
            {
                log("[v14] ignoring config file with non-object sections");
                return Empty;
            }

            var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
            foreach (var prop in sectionsEl.EnumerateObject())
            {
                string slug = prop.Name;
                if (!IsValidSlug(slug))
                    continue;
                var val = prop.Value;
                if (val.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    continue;

                var desc = registry.Find(slug);
                if (desc is null)
                {
                    // Preserve unknown sections on disk without activating them.
                    if (val.ValueKind == JsonValueKind.Object)
                        builder[slug] = val.Clone();
                    continue;
                }
                if (desc.Kind != V14SheetKind.F)
                    continue;

                if (desc.Validate is not null)
                {
                    var res = desc.Validate(val, false);
                    if (!res.Ok)
                    {
                        log($"[v14] invalid section '{slug}' on disk ({res.ErrorMessage}); resetting to off");
                        continue;
                    }
                    var def = desc.DefaultConfig?.Invoke() ?? V14JsonStrict.EmptyObjectElement;
                    if (!res.IsActive && JsonElement.DeepEquals(res.NormalizedConfig, def))
                        continue;
                    builder[slug] = res.NormalizedConfig.Clone();
                }
                else if (val.ValueKind == JsonValueKind.Object)
                {
                    builder[slug] = val.Clone();
                }
            }
            return builder.Count == 0 ? Empty : new V14Config(CurrentSchema, builder.ToImmutable());
        }
        catch (JsonException ex)
        {
            log($"[v14] failed to parse config JSON ({ex.GetType().Name}); using defaults");
            return Empty;
        }
    }

    public static bool TryParsePresetSection(string scope, JsonElement element, V14Registry registry, out V14Config? parsed)
    {
        parsed = null;
        if (element.ValueKind != JsonValueKind.Object)
            return false;

        string targetScope = (scope ?? "").Trim().ToLowerInvariant();
        if (!PresetManager.ValidScopes.Contains(targetScope))
            return false;

        JsonElement sectionsEl = default;
        bool hasSections = false;
        foreach (var prop in element.EnumerateObject())
        {
            if (prop.Name.Equals("schema", StringComparison.Ordinal))
            {
                if (!V14JsonStrict.TryGetStrictInt32(prop.Value, out int schema) || schema != CurrentSchema)
                    return false;
            }
            else if (prop.Name.Equals("sections", StringComparison.Ordinal))
            {
                if (prop.Value.ValueKind != JsonValueKind.Object)
                    return false;
                sectionsEl = prop.Value;
                hasSections = true;
            }
            else
            {
                return false;
            }
        }
        if (!hasSections) return false;

        var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        foreach (var prop in sectionsEl.EnumerateObject())
        {
            string slug = prop.Name;
            if (!IsValidSlug(slug)) return false;
            if (prop.Value.ValueKind != JsonValueKind.Object) return false;

            var desc = registry.Find(slug);
            if (desc is null || !desc.AllowsPresets)
                return false;
            if (targetScope != "all" && !string.Equals(desc.EffectivePresetScope, targetScope, StringComparison.OrdinalIgnoreCase))
                return false;

            if (desc.Validate is not null)
            {
                var res = desc.Validate(prop.Value, true);
                if (!res.Ok) return false;
                builder[slug] = res.NormalizedConfig.Clone();
            }
            else
            {
                builder[slug] = prop.Value.Clone();
            }
        }

        parsed = builder.Count == 0 ? Empty : new V14Config(CurrentSchema, builder.ToImmutable());
        return true;
    }

    public static string Serialize(V14Config? cfg) =>
        JsonSerializer.Serialize(cfg ?? Empty, SerializeOptions);

    static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value)) return true;
        foreach (var prop in obj.EnumerateObject())
        {
            if (prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }
        value = default;
        return false;
    }
}

sealed class V14ConfigJsonConverter : JsonConverter<V14Config>
{
    public override V14Config? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return V14Config.Empty;

        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("V14Config must be a JSON object.");

        int schema = V14Config.CurrentSchema;
        if (root.TryGetProperty("schema", out var schemaEl) && schemaEl.ValueKind == JsonValueKind.Number && schemaEl.TryGetInt32(out int parsedSchema) && parsedSchema > 0)
            schema = parsedSchema;

        var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        JsonElement sectionsEl = default;
        bool hasSections = root.TryGetProperty("sections", out sectionsEl);
        if (!hasSections)
        {
            foreach (var p in root.EnumerateObject())
            {
                if (p.Name.Equals("sections", StringComparison.OrdinalIgnoreCase))
                {
                    sectionsEl = p.Value;
                    hasSections = true;
                    break;
                }
            }
        }

        if (hasSections && sectionsEl.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in sectionsEl.EnumerateObject())
            {
                if (!V14Config.IsValidSlug(prop.Name)) continue;
                if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) continue;
                builder[prop.Name] = prop.Value.Clone();
            }
        }
        return builder.Count == 0 && schema == V14Config.CurrentSchema
            ? V14Config.Empty
            : new V14Config(schema, builder.ToImmutable());
    }

    public override void Write(Utf8JsonWriter writer, V14Config value, JsonSerializerOptions options)
    {
        var effective = value ?? V14Config.Empty;
        writer.WriteStartObject();
        writer.WriteNumber("schema", effective.Schema);
        writer.WritePropertyName("sections");
        writer.WriteStartObject();
        foreach (string key in effective.Sections.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            writer.WritePropertyName(key);
            effective.Sections[key].WriteTo(writer);
        }
        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}

public sealed class V14Registry
{
    public static V14Registry Shared { get; } = new();

    readonly object _lock = new();
    ImmutableDictionary<string, V14SectionDescriptor> _bySlug = ImmutableDictionary<string, V14SectionDescriptor>.Empty.WithComparers(StringComparer.Ordinal);
    long _revision;

    public long Revision => Volatile.Read(ref _revision);

    public int Count => Volatile.Read(ref _bySlug).Count;

    public bool TryRegister(V14SectionDescriptor descriptor)
    {
        if (!ValidateDescriptor(descriptor))
            return false;

        lock (_lock)
        {
            if (_bySlug.ContainsKey(descriptor.Slug))
                return false;
            var next = _bySlug.Add(descriptor.Slug, descriptor);
            Volatile.Write(ref _bySlug, next);
            Interlocked.Increment(ref _revision);
            return true;
        }
    }

    public IDisposable RegisterScoped(V14SectionDescriptor descriptor)
    {
        if (!TryRegister(descriptor))
            throw new InvalidOperationException($"Could not register V14 section '{descriptor?.Slug}'.");
        return new ScopedRegistration(this, descriptor);
    }

    internal bool Unregister(V14SectionDescriptor descriptor)
    {
        lock (_lock)
        {
            if (!_bySlug.TryGetValue(descriptor.Slug, out var current) || !ReferenceEquals(current, descriptor))
                return false;
            var next = _bySlug.Remove(descriptor.Slug);
            Volatile.Write(ref _bySlug, next);
            Interlocked.Increment(ref _revision);
            return true;
        }
    }

    public V14SectionDescriptor? Find(string? slug)
    {
        if (!V14Config.IsValidSlug(slug))
            return null;
        return Volatile.Read(ref _bySlug).TryGetValue(slug!, out var desc) ? desc : null;
    }

    public ImmutableArray<V14SectionDescriptor> SnapshotAll()
    {
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return ImmutableArray<V14SectionDescriptor>.Empty;
        return map.Values.OrderBy(d => d.Slug, StringComparer.Ordinal).ToImmutableArray();
    }

    public JsonElement GetEffectiveConfig(V14SectionDescriptor desc, V14Config? config)
    {
        if (config is not null && config.Sections.TryGetValue(desc.Slug, out var stored) && stored.ValueKind == JsonValueKind.Object)
            return stored.Clone();
        return (desc.DefaultConfig?.Invoke() ?? V14JsonStrict.EmptyObjectElement).Clone();
    }

    public bool IsSectionActive(V14SectionDescriptor desc, V14Config? config)
    {
        if (desc.Kind != V14SheetKind.F || config is null)
            return false;
        if (!config.Sections.TryGetValue(desc.Slug, out var stored) || stored.ValueKind != JsonValueKind.Object)
            return false;
        if (desc.IsActive is not null)
            return desc.IsActive(stored);
        if (desc.Validate is not null)
        {
            var res = desc.Validate(stored, false);
            return res.Ok && res.IsActive;
        }
        return false;
    }

    public int CountActiveSections(V14Config? config)
    {
        if (config is null || config.Sections.Count == 0)
            return 0;
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return 0;

        int count = 0;
        foreach (var (slug, stored) in config.Sections)
        {
            if (!map.TryGetValue(slug, out var desc) || desc.Kind != V14SheetKind.F)
                continue;
            if (stored.ValueKind != JsonValueKind.Object)
                continue;
            bool active = desc.IsActive is not null
                ? desc.IsActive(stored)
                : desc.Validate is not null && desc.Validate(stored, false) is { Ok: true, IsActive: true };
            if (active) count++;
        }
        return count;
    }

    public string[] GetActiveCompatibilitySubsystems(V14Config? config)
    {
        if (config is null || config.Sections.Count == 0)
            return [];
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return [];

        List<string>? active = null;
        foreach (var (slug, stored) in config.Sections)
        {
            if (!map.TryGetValue(slug, out var desc) || desc.Kind != V14SheetKind.F || string.IsNullOrWhiteSpace(desc.CompatibilitySubsystem))
                continue;
            if (!IsSectionActive(desc, config))
                continue;
            active ??= [];
            string key = desc.CompatibilitySubsystem.Trim();
            if (!active.Contains(key, StringComparer.OrdinalIgnoreCase))
                active.Add(key);
        }
        if (active is null) return [];
        active.Sort(StringComparer.OrdinalIgnoreCase);
        return [.. active];
    }

    public V14Config? ProjectForPresetScope(string scope, V14Config? config)
    {
        if (config is null || config.Sections.Count == 0)
            return null;
        string targetScope = (scope ?? "").Trim().ToLowerInvariant();
        if (!PresetManager.ValidScopes.Contains(targetScope))
            return null;
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return null;

        var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        foreach (var (slug, stored) in config.Sections)
        {
            if (!map.TryGetValue(slug, out var desc) || !desc.AllowsPresets)
                continue;
            if (targetScope != "all" && !string.Equals(desc.EffectivePresetScope, targetScope, StringComparison.OrdinalIgnoreCase))
                continue;
            if (stored.ValueKind == JsonValueKind.Object)
                builder[slug] = stored.Clone();
        }
        return builder.Count == 0 ? null : new V14Config(V14Config.CurrentSchema, builder.ToImmutable());
    }

    public V14Config RetainPrivateSections(V14Config? config)
    {
        if (config is null || config.Sections.Count == 0)
            return V14Config.Empty;
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return V14Config.Empty;

        var builder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        foreach (var (slug, stored) in config.Sections)
        {
            if (map.TryGetValue(slug, out var desc) && desc.Kind == V14SheetKind.F && desc.IsPrivate && stored.ValueKind == JsonValueKind.Object)
                builder[slug] = stored.Clone();
        }
        return builder.Count == 0 ? V14Config.Empty : new V14Config(V14Config.CurrentSchema, builder.ToImmutable());
    }

    public IReadOnlyList<V14PatchEntry> CollectPatchEntries(V14Config? config, bool ru)
    {
        if (config is null || config.Sections.Count == 0)
            return [];
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return [];

        var entries = new List<V14PatchEntry>();
        foreach (var desc in map.Values.OrderBy(d => d.Slug, StringComparer.Ordinal))
        {
            if (!desc.AllowsGuestPatchNotes || !IsSectionActive(desc, config))
                continue;
            var stored = config.Sections[desc.Slug];
            if (desc.HasGuestChanges?.Invoke(stored) == false) continue;
            string detailRu = "Активно";
            string detailEn = "Active";
            if (desc.DescribeChange?.Invoke(stored) is { } described)
            {
                if (!string.IsNullOrWhiteSpace(described.DetailRu)) detailRu = described.DetailRu.Trim();
                if (!string.IsNullOrWhiteSpace(described.DetailEn) && !V14JsonStrict.HasCyrillic(described.DetailEn))
                    detailEn = described.DetailEn.Trim();
            }
            else if (desc.BuildRules?.Invoke(stored) is { Count: > 0 } rules)
            {
                var ruParts = new List<string>(rules.Count);
                var enParts = new List<string>(rules.Count);
                foreach (var rule in rules)
                {
                    if (!V14PublicRule.TryNormalize(rule, out var clean)) continue;
                    ruParts.Add(clean.ValueRu);
                    enParts.Add(clean.ValueEn);
                }
                if (ruParts.Count > 0) detailRu = string.Join(" · ", ruParts);
                if (enParts.Count > 0) detailEn = string.Join(" · ", enParts);
            }
            string safeTitleEn = V14JsonStrict.HasCyrillic(desc.TitleEn) ? desc.Slug : desc.TitleEn.Trim();
            entries.Add(new V14PatchEntry(desc.Slug, desc.ParentTab, desc.TargetKey, desc.TitleRu.Trim(), safeTitleEn, detailRu, detailEn));
        }
        return entries;
    }

    public ImmutableArray<V14PublicRule> BuildPublicRules(V14Config? config, bool allowPlayerPublication)
    {
        if (config is null || config.Sections.Count == 0)
            return ImmutableArray<V14PublicRule>.Empty;
        var map = Volatile.Read(ref _bySlug);
        if (map.Count == 0) return ImmutableArray<V14PublicRule>.Empty;

        var builder = ImmutableArray.CreateBuilder<V14PublicRule>();
        foreach (var desc in map.Values.OrderBy(d => d.Slug, StringComparer.Ordinal))
        {
            if (!desc.AllowsPublicRules || desc.BuildRules is null)
                continue;
            if (desc.RequiresPlayerPublication && !allowPlayerPublication)
                continue;
            if (!IsSectionActive(desc, config))
                continue;

            var stored = config.Sections[desc.Slug];
            var rawRules = desc.BuildRules(stored);
            if (rawRules is null || rawRules.Count == 0)
                continue;
            foreach (var raw in rawRules)
            {
                var candidate = raw with
                {
                    Slug = desc.Slug,
                    RequiresPlayerPublication = raw.RequiresPlayerPublication || desc.RequiresPlayerPublication,
                };
                if (candidate.RequiresPlayerPublication && !allowPlayerPublication)
                    continue;
                if (V14PublicRule.TryNormalize(candidate, out var clean))
                    builder.Add(clean);
            }
        }
        return builder.Count == 0 ? ImmutableArray<V14PublicRule>.Empty : builder.ToImmutable();
    }

    static bool ValidateDescriptor(V14SectionDescriptor? desc)
    {
        if (desc is null) return false;
        if (!V14Config.IsValidSlug(desc.Slug)) return false;
        if (string.IsNullOrWhiteSpace(desc.ParentTab)) return false;
        if (string.IsNullOrWhiteSpace(desc.TargetKey)) return false;
        if (string.IsNullOrWhiteSpace(desc.TitleRu) || string.IsNullOrWhiteSpace(desc.TitleEn)) return false;
        if (V14JsonStrict.HasCyrillic(desc.TitleEn)) return false;
        return true;
    }

    sealed class ScopedRegistration(V14Registry owner, V14SectionDescriptor descriptor) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.Unregister(descriptor);
        }
    }
}
