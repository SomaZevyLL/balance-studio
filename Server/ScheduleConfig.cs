using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record ScheduleConfig(
    bool Enabled = false,
    int IntervalHours = ScheduleConfig.DefaultIntervalHours,
    int MaxSets = ScheduleConfig.DefaultMaxSets)
{
    public const int DefaultIntervalHours = 24;
    public const int MinIntervalHours = 1;
    public const int MaxIntervalHours = 168;

    public const int DefaultMaxSets = 14;
    public const int MinMaxSets = 1;
    public const int MaxMaxSets = 100;

    public static readonly ScheduleConfig Default = new();

    static readonly HashSet<string> AllowedKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "intervalHours",
        "maxSets",
    };

    static readonly JsonSerializerOptions SerializeOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    static readonly JsonDocumentOptions DiskDocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        MaxDepth = 16,
    };

    public static ScheduleConfig ParseFromDisk(string? json, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Default;

        try
        {
            using var doc = JsonDocument.Parse(json, DiskDocOptions);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                log("[v14-schedule] ignoring non-object schedule config; using defaults");
                return Default;
            }

            bool enabled = false;
            if (TryGetPropertyIgnoreCase(root, "enabled", out var enEl))
            {
                if (enEl.ValueKind == JsonValueKind.True) enabled = true;
                else if (enEl.ValueKind == JsonValueKind.False) enabled = false;
            }

            int intervalHours = DefaultIntervalHours;
            if (TryGetPropertyIgnoreCase(root, "intervalHours", out var intEl)
                && intEl.ValueKind == JsonValueKind.Number
                && intEl.TryGetInt32(out int parsedInterval))
            {
                intervalHours = Math.Clamp(parsedInterval, MinIntervalHours, MaxIntervalHours);
            }

            int maxSets = DefaultMaxSets;
            if (TryGetPropertyIgnoreCase(root, "maxSets", out var maxEl)
                && maxEl.ValueKind == JsonValueKind.Number
                && maxEl.TryGetInt32(out int parsedMax))
            {
                maxSets = Math.Clamp(parsedMax, MinMaxSets, MaxMaxSets);
            }

            return new ScheduleConfig(enabled, intervalHours, maxSets);
        }
        catch (JsonException ex)
        {
            log($"[v14-schedule] failed to parse schedule config ({ex.GetType().Name}); using defaults");
            return Default;
        }
    }

    public static bool TryValidateStrict(
        JsonElement raw,
        out ScheduleConfig normalized,
        out int errorStatus,
        out string errorCode,
        out string errorMessage)
    {
        normalized = Default;
        errorStatus = 400;
        errorCode = "invalid";
        errorMessage = "Invalid schedule configuration.";

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorMessage = "Schedule config must be a JSON object.";
            return false;
        }

        if (!V14JsonStrict.CheckAllowedKeys(raw, AllowedKeys, out string? unknownKey))
        {
            errorMessage = $"Unexpected property '{unknownKey}'.";
            return false;
        }

        if (!raw.TryGetProperty("enabled", out var enEl) || !V14JsonStrict.TryGetStrictBool(enEl, out bool enabled))
        {
            errorMessage = "Field 'enabled' must be a boolean.";
            return false;
        }

        if (!raw.TryGetProperty("intervalHours", out var intEl) || !V14JsonStrict.TryGetStrictInt32(intEl, out int intervalHours))
        {
            errorMessage = "Field 'intervalHours' must be an integer.";
            return false;
        }
        if (intervalHours is < MinIntervalHours or > MaxIntervalHours)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Field 'intervalHours' must be between {MinIntervalHours} and {MaxIntervalHours}.";
            return false;
        }

        if (!raw.TryGetProperty("maxSets", out var maxEl) || !V14JsonStrict.TryGetStrictInt32(maxEl, out int maxSets))
        {
            errorMessage = "Field 'maxSets' must be an integer.";
            return false;
        }
        if (maxSets is < MinMaxSets or > MaxMaxSets)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Field 'maxSets' must be between {MinMaxSets} and {MaxMaxSets}.";
            return false;
        }

        normalized = new ScheduleConfig(enabled, intervalHours, maxSets);
        errorStatus = 200;
        errorCode = "";
        errorMessage = "";
        return true;
    }

    public static string Serialize(ScheduleConfig cfg) =>
        JsonSerializer.Serialize(cfg ?? Default, SerializeOptions);

    public static string FormatUtc(DateTimeOffset dto) =>
        dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static bool TryParseUtc(string? text, out DateTimeOffset value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return DateTimeOffset.TryParse(
            text.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out value);
    }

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

public sealed record ScheduleStateMarker(
    string? EnabledUtc = null,
    string? RetryUtc = null)
{
    public static readonly ScheduleStateMarker Empty = new();

    static readonly JsonSerializerOptions SerializeOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    static readonly JsonDocumentOptions DiskDocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        MaxDepth = 16,
    };

    public static ScheduleStateMarker ParseFromDisk(string? json, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Empty;

        try
        {
            using var doc = JsonDocument.Parse(json, DiskDocOptions);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return Empty;

            string? enabledUtc = null;
            if (root.TryGetProperty("enabledUtc", out var enEl) && enEl.ValueKind == JsonValueKind.String
                && ScheduleConfig.TryParseUtc(enEl.GetString(), out var parsedEnabled))
            {
                enabledUtc = ScheduleConfig.FormatUtc(parsedEnabled);
            }

            string? retryUtc = null;
            if (root.TryGetProperty("retryUtc", out var rEl) && rEl.ValueKind == JsonValueKind.String
                && ScheduleConfig.TryParseUtc(rEl.GetString(), out var parsedRetry))
            {
                retryUtc = ScheduleConfig.FormatUtc(parsedRetry);
            }

            return new ScheduleStateMarker(enabledUtc, retryUtc);
        }
        catch (JsonException ex)
        {
            log($"[v14-schedule] failed to parse schedule state marker ({ex.GetType().Name}); ignoring");
            return Empty;
        }
    }

    public static string Serialize(ScheduleStateMarker marker) =>
        JsonSerializer.Serialize(marker ?? Empty, SerializeOptions);
}
