namespace BalanceStudio;

/// <summary>
/// NeverSink-grade categorical style resolver for all 6 themes and 14 semantic item families.
/// Stepped typography: 45 (T0–T1), 44 (T2), 42 (T3), 38 (T4), 36 (T5), 34 (T6), 32–26 (Supplies), 18 (Hide + DisableDropSound).
/// </summary>
internal static class LootFilterStyles
{
    internal const int ThemeCount = 6;

    internal static readonly string[] Families =
    [
        "currency", "unique", "card", "scarab", "map", "gem", "craft",
        "gold", "league329", "quest", "leveling", "vendor", "hidden", "unknown"
    ];

    static readonly int[] SteppedFonts = [45, 45, 44, 42, 38, 36, 34, 32, 30, 28, 26, 18];

    readonly record struct Rgb(byte R, byte G, byte B);

    readonly record struct FamilyAccent(
        Rgb Text, Rgb Border, Rgb Bg,
        string Beam, string Icon, string Shape,
        bool BeamT2 = true, bool SoundT3 = true);

    static int[] Rgba(Rgb c, int a = 255) => [c.R, c.G, c.B, a];

    static Rgb Hex(uint value) => new((byte)(value >> 16), (byte)(value >> 8), (byte)value);

    static Rgb Mix(Rgb a, Rgb b, double t) => new(
        (byte)Math.Clamp((int)Math.Round(a.R + (b.R - a.R) * t), 0, 255),
        (byte)Math.Clamp((int)Math.Round(a.G + (b.G - a.G) * t), 0, 255),
        (byte)Math.Clamp((int)Math.Round(a.B + (b.B - a.B) * t), 0, 255));

    static Rgb Dim(Rgb c, double factor) => new(
        (byte)Math.Clamp((int)Math.Round(c.R * factor), 0, 255),
        (byte)Math.Clamp((int)Math.Round(c.G * factor), 0, 255),
        (byte)Math.Clamp((int)Math.Round(c.B * factor), 0, 255));

    readonly record struct ThemeBase(
        Rgb T0Text, Rgb T0Border, Rgb T0Bg, string T0Beam,
        Rgb T1Text, Rgb T1Border, Rgb T1Bg, string T1Beam,
        Rgb DarkBg, Rgb HideText, Rgb HideBorder, Rgb HideBg,
        Rgb UnknownText, Rgb UnknownBorder, Rgb UnknownBg);

    static readonly ThemeBase[] ThemeBases =
    [
        // 0: NeverSink Default
        new(Hex(0xFF0000), Hex(0xFF0000), Hex(0xFFFFFF), "Red",
            Hex(0xFFFFFF), Hex(0xFFFFFF), Hex(0xC80000), "Red",
            Hex(0x141418), Hex(0x909090), Hex(0x454545), Hex(0x0E0E12),
            Hex(0xE8E8E8), Hex(0xB4B4B4), Hex(0x1C1C22)),
        // 1: Velvet (Dark)
        new(Hex(0xFFE6EC), Hex(0xFF6B8A), Hex(0x6E1032), "Pink",
            Hex(0xFFF0E0), Hex(0xD8769C), Hex(0x42142B), "Pink",
            Hex(0x120E16), Hex(0x7E7088), Hex(0x362C40), Hex(0x0C090F),
            Hex(0xD9CEE3), Hex(0x8B7BA0), Hex(0x1A1320)),
        // 2: Azurite
        new(Hex(0x0A121F), Hex(0x47FFFA), Hex(0x47FFFA), "Cyan",
            Hex(0xE8F8FF), Hex(0x46BAFF), Hex(0x0D3D63), "Cyan",
            Hex(0x08131E), Hex(0x698296), Hex(0x284052), Hex(0x060C14),
            Hex(0xC8E4F4), Hex(0x5292B8), Hex(0x0E2030)),
        // 3: Crimson
        new(Hex(0xFFF4D4), Hex(0xFFE07A), Hex(0xB8141C), "Red",
            Hex(0xFFE090), Hex(0xFF6161), Hex(0x661016), "Red",
            Hex(0x180C0E), Hex(0x8E6C6E), Hex(0x462225), Hex(0x100809),
            Hex(0xECD4D0), Hex(0x9E5E5E), Hex(0x221012)),
        // 4: Minimalist
        new(Hex(0x101012), Hex(0xFFFFFF), Hex(0xFFFFFF), "White",
            Hex(0xFFFFFF), Hex(0xD8D8DC), Hex(0x2E2E34), "White",
            Hex(0x111114), Hex(0x6E6E74), Hex(0x2C2C32), Hex(0x0A0A0D),
            Hex(0xDCDCE0), Hex(0x8E8E96), Hex(0x18181C)),
        // 5: High Contrast
        new(Hex(0x000000), Hex(0xFF00FF), Hex(0xFFFF00), "Yellow",
            Hex(0x000000), Hex(0xFFFF00), Hex(0x00FFFF), "Cyan",
            Hex(0x000000), Hex(0xA8A8A8), Hex(0x505050), Hex(0x000000),
            Hex(0xFFFFFF), Hex(0xFFFF00), Hex(0x000000)),
    ];

    static FamilyAccent DefaultAccent(int theme, string family) => theme switch
    {
        1 => VelvetAccent(family),
        2 => AzuriteAccent(family),
        3 => CrimsonAccent(family),
        4 => MinimalistAccent(family),
        5 => HighContrastAccent(family),
        _ => NeverSinkAccent(family),
    };

    static FamilyAccent NeverSinkAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xF9E0A4), Hex(0xE8B85C), Hex(0x2B2112), "Yellow", "Yellow", "Circle"),
        "unique"    => new(Hex(0xAF6025), Hex(0xAF6025), Hex(0x32140A), "Orange", "Brown",  "Star"),
        "card"      => new(Hex(0x122633), Hex(0x0E9FE0), Hex(0xD2EEFA), "Cyan",   "Blue",   "Square"),
        "scarab"    => new(Hex(0xE6C8FF), Hex(0xA64DFF), Hex(0x2E1442), "Purple", "Purple", "Hexagon"),
        "map"       => new(Hex(0xFFFFFF), Hex(0xE63B2E), Hex(0x2E1515), "Red",    "Red",    "Square"),
        "gem"       => new(Hex(0x1BA29B), Hex(0x1BA29B), Hex(0x0D2426), "Cyan",   "Cyan",   "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0xB9D5FF), Hex(0x5A8DEE), Hex(0x162238), "Blue",   "Blue",   "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xFFE066), Hex(0xE6B800), Hex(0x29200A), "Yellow", "Yellow", "Moon",     BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0xA6FFF6), Hex(0x2CE6D8), Hex(0x0C2D30), "Cyan",   "Cyan",   "Pentagon"),
        "quest"     => new(Hex(0x4AE64A), Hex(0x4AE64A), Hex(0x0A260E), "Green",  "Green",  "Star"),
        "leveling"  => new(Hex(0xD8E8C8), Hex(0x7FA660), Hex(0x192114), "",       "Green",  "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xE0E0E0), Hex(0x9E9E9E), Hex(0x242429), "",       "White",  "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xE8E8E8), Hex(0xB4B4B4), Hex(0x1C1C22), "",       "",       "Diamond",  BeamT2: false, SoundT3: false),
    };

    static FamilyAccent VelvetAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xF6D9A6), Hex(0xC99E67), Hex(0x261B1A), "Orange", "Orange", "Circle"),
        "unique"    => new(Hex(0xE69A6B), Hex(0xB56840), Hex(0x2A1614), "Orange", "Brown",  "Star"),
        "card"      => new(Hex(0xD4D4FF), Hex(0x8884E0), Hex(0x1F1C3A), "Purple", "Purple", "Square"),
        "scarab"    => new(Hex(0xE8B8FF), Hex(0xB862E0), Hex(0x2B1638), "Pink",   "Pink",   "Hexagon"),
        "map"       => new(Hex(0xFFD8E4), Hex(0xD45B82), Hex(0x301422), "Red",    "Red",    "Square"),
        "gem"       => new(Hex(0x8CE8DE), Hex(0x42A8A0), Hex(0x12262A), "Cyan",   "Cyan",   "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0xB4C2FF), Hex(0x6D7CD4), Hex(0x191B30), "Blue",   "Blue",   "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xF5D27E), Hex(0xC4963D), Hex(0x261D12), "Yellow", "Yellow", "Moon",     BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0x98F5EC), Hex(0x4BC7BA), Hex(0x10282C), "Cyan",   "Cyan",   "Pentagon"),
        "quest"     => new(Hex(0x96F2A6), Hex(0x4AC968), Hex(0x122819), "Green",  "Green",  "Star"),
        "leveling"  => new(Hex(0xD5C8E0), Hex(0x7F6E94), Hex(0x1A1522), "",       "Purple", "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xCEC6D6), Hex(0x7C7088), Hex(0x1C1722), "",       "Grey",   "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xD9CEE3), Hex(0x8B7BA0), Hex(0x1A1320), "",       "",       "Diamond",  BeamT2: false, SoundT3: false),
    };

    static FamilyAccent AzuriteAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xB8F5FF), Hex(0x38D4F5), Hex(0x0B2C3D), "Cyan",   "Cyan",   "Circle"),
        "unique"    => new(Hex(0xFFB380), Hex(0xE07840), Hex(0x241B26), "Orange", "Orange", "Star"),
        "card"      => new(Hex(0xE0EEFF), Hex(0x5C9EFF), Hex(0x0F264A), "Blue",   "Blue",   "Square"),
        "scarab"    => new(Hex(0xD4B8FF), Hex(0x8A66FF), Hex(0x191642), "Purple", "Purple", "Hexagon"),
        "map"       => new(Hex(0xFFFFFF), Hex(0x47FFFA), Hex(0x0C344D), "Cyan",   "Cyan",   "Square"),
        "gem"       => new(Hex(0x73FFE0), Hex(0x28C4A8), Hex(0x082A2A), "Green",  "Cyan",   "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0xA8C8FF), Hex(0x4688E0), Hex(0x0C1E38), "Blue",   "Blue",   "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xFFE58A), Hex(0xD9A836), Hex(0x1E2228), "Yellow", "Yellow", "Moon",     BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0x47FFFA), Hex(0x20D6FF), Hex(0x083042), "Cyan",   "Cyan",   "Pentagon"),
        "quest"     => new(Hex(0x7CFF9E), Hex(0x32E064), Hex(0x0A2B1C), "Green",  "Green",  "Star"),
        "leveling"  => new(Hex(0xB4D2E6), Hex(0x5282A3), Hex(0x0E1F2E), "",       "Blue",   "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xB8CDD9), Hex(0x5C788C), Hex(0x0E1C28), "",       "Grey",   "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xC8E4F4), Hex(0x5292B8), Hex(0x0E2030), "",       "",       "Diamond",  BeamT2: false, SoundT3: false),
    };

    static FamilyAccent CrimsonAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xFFE090), Hex(0xE89E3C), Hex(0x331B12), "Orange", "Orange", "Circle"),
        "unique"    => new(Hex(0xFF9452), Hex(0xD65224), Hex(0x36130C), "Red",    "Red",    "Star"),
        "card"      => new(Hex(0xFFE0EE), Hex(0xE06090), Hex(0x331424), "Pink",   "Pink",   "Square"),
        "scarab"    => new(Hex(0xE5B0FF), Hex(0xB048E0), Hex(0x2C1232), "Purple", "Purple", "Hexagon"),
        "map"       => new(Hex(0xFFFFFF), Hex(0xFF4242), Hex(0x451214), "Red",    "Red",    "Square"),
        "gem"       => new(Hex(0x9EE8D8), Hex(0x4AA698), Hex(0x182424), "Cyan",   "Cyan",   "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0xFFD0C4), Hex(0xC96658), Hex(0x2B1514), "Orange", "Orange", "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xFFD666), Hex(0xD9961E), Hex(0x2E1C0C), "Yellow", "Yellow", "Moon",     BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0xFFADCC), Hex(0xFF5288), Hex(0x381224), "Pink",   "Pink",   "Pentagon"),
        "quest"     => new(Hex(0x8CF28C), Hex(0x46CC52), Hex(0x142614), "Green",  "Green",  "Star"),
        "leveling"  => new(Hex(0xE0C8C4), Hex(0x946260), Hex(0x211214), "",       "Red",    "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xDAC8C8), Hex(0x8C6868), Hex(0x221415), "",       "Grey",   "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xECD4D0), Hex(0x9E5E5E), Hex(0x221012), "",       "",       "Diamond",  BeamT2: false, SoundT3: false),
    };

    static FamilyAccent MinimalistAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xF5F5F7), Hex(0xCFCFD6), Hex(0x222228), "White", "White", "Circle"),
        "unique"    => new(Hex(0xE6A972), Hex(0xB88252), Hex(0x201A16), "Orange", "Orange", "Star"),
        "card"      => new(Hex(0xDCEAF5), Hex(0x9AB4C8), Hex(0x1A2128), "Blue",  "Blue",  "Square"),
        "scarab"    => new(Hex(0xE4DCF0), Hex(0xA698BA), Hex(0x1E1A24), "Purple", "Purple", "Hexagon"),
        "map"       => new(Hex(0xFFFFFF), Hex(0xD8D8E0), Hex(0x26262C), "White", "White", "Square"),
        "gem"       => new(Hex(0xCBEAE6), Hex(0x80B0AA), Hex(0x162222), "Cyan",  "Cyan",  "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0xD8DCE4), Hex(0x8E94A0), Hex(0x1C1E24), "",      "Grey",  "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xEFE3B8), Hex(0xB5A266), Hex(0x201E16), "Yellow", "Yellow", "Moon",    BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0xD0F0EC), Hex(0x7ABAB2), Hex(0x162424), "Cyan",  "Cyan",  "Pentagon"),
        "quest"     => new(Hex(0xC2F0C2), Hex(0x6CC46C), Hex(0x162418), "Green", "Green", "Star"),
        "leveling"  => new(Hex(0xD0D0D6), Hex(0x787882), Hex(0x1A1A1F), "",      "Grey",  "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xC8C8CE), Hex(0x707078), Hex(0x18181D), "",      "Grey",  "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xDCDCE0), Hex(0x8E8E96), Hex(0x18181C), "",      "",      "Diamond",  BeamT2: false, SoundT3: false),
    };

    static FamilyAccent HighContrastAccent(string family) => family switch
    {
        "currency"  => new(Hex(0xFFFF00), Hex(0xFFFF00), Hex(0x000000), "Yellow", "Yellow", "Circle"),
        "unique"    => new(Hex(0xFF9900), Hex(0xFF9900), Hex(0x1A0C00), "Orange", "Orange", "Star"),
        "card"      => new(Hex(0x00FFFF), Hex(0x00FFFF), Hex(0x00141A), "Cyan",   "Cyan",   "Square"),
        "scarab"    => new(Hex(0xFF66FF), Hex(0xFF66FF), Hex(0x1A001A), "Pink",   "Pink",   "Hexagon"),
        "map"       => new(Hex(0xFFFFFF), Hex(0xFF3333), Hex(0x1A0000), "Red",    "Red",    "Square"),
        "gem"       => new(Hex(0x00FFCC), Hex(0x00FFCC), Hex(0x001A14), "Cyan",   "Cyan",   "Triangle", BeamT2: false, SoundT3: false),
        "craft"     => new(Hex(0x99CCFF), Hex(0x99CCFF), Hex(0x001020), "Blue",   "Blue",   "Cross",    BeamT2: false, SoundT3: false),
        "gold"      => new(Hex(0xFFE600), Hex(0xFFE600), Hex(0x1A1600), "Yellow", "Yellow", "Moon",     BeamT2: true,  SoundT3: false),
        "league329" => new(Hex(0x00FFFF), Hex(0xFF00FF), Hex(0x001824), "Cyan",   "Cyan",   "Pentagon"),
        "quest"     => new(Hex(0x00FF00), Hex(0x00FF00), Hex(0x001A00), "Green",  "Green",  "Star"),
        "leveling"  => new(Hex(0xCCFF66), Hex(0x99CC33), Hex(0x0A1400), "",       "Green",  "Triangle", BeamT2: false, SoundT3: false),
        "vendor"    => new(Hex(0xFFFFFF), Hex(0xCCCCCC), Hex(0x121212), "",       "White",  "Circle",   BeamT2: false, SoundT3: false),
        _           => new(Hex(0xFFFFFF), Hex(0xFFFF00), Hex(0x000000), "",       "",       "Diamond",  BeamT2: false, SoundT3: false),
    };

    internal static string FamilyForGroup(string group) => group switch
    {
        "currency" => "currency",
        "unique" => "unique",
        "card" => "card",
        "scarab" or "fragment" => "scarab",
        "map" => "map",
        "gem" or "awakened" or "quality" => "gem",
        "craft" or "cluster" or "jewel" or "base" or "chance" => "craft",
        "gold" => "gold",
        "league" or "affliction" => "league329",
        "quest" => "quest",
        "campaign" => "leveling",
        "vendor" => "vendor",
        "hidden" => "hidden",
        _ => "unknown",
    };

    internal static FilterStyle ResolveStyle(int theme, string styleFamily, int tier)
    {
        int t = Math.Clamp(theme, 0, ThemeCount - 1);
        int i = Math.Clamp(tier, 0, 11);
        var tb = ThemeBases[t];

        if (styleFamily == "hidden" || i == 11)
        {
            return new FilterStyle(
                Rgba(tb.HideText, 210),
                Rgba(tb.HideBorder, 140),
                Rgba(tb.HideBg, 190),
                18,
                Beam: "",
                Temp: false,
                Icon: "",
                Size: 2,
                Shape: "Diamond",
                Sound: 0,
                Volume: 0,
                Custom: "",
                DisableDropSound: true);
        }

        if (styleFamily == "unknown")
        {
            return new FilterStyle(
                Rgba(tb.UnknownText, 255),
                Rgba(tb.UnknownBorder, 200),
                Rgba(tb.UnknownBg, 225),
                28,
                Beam: "",
                Temp: false,
                Icon: "",
                Size: 2,
                Shape: "Diamond",
                Sound: 0,
                Volume: 0,
                Custom: "",
                DisableDropSound: false);
        }

        var acc = DefaultAccent(t, styleFamily);
        int font = SteppedFonts[i];

        if (styleFamily == "quest")
        {
            return new FilterStyle(
                Rgba(acc.Text, 255),
                Rgba(acc.Border, 255),
                Rgba(acc.Bg, 245),
                Math.Max(font, 36),
                Beam: "Green",
                Temp: false,
                Icon: "Green",
                Size: 0,
                Shape: "Star",
                Sound: 3,
                Volume: 250);
        }

        // T0 maps (regular Map Tier 16 / T14-T16): light card, red border, PlayAlertSound 5 300, 1 Red Square (no Mirror shing).
        if (styleFamily == "map" && i == 0)
        {
            var fg = t == 5 ? Hex(0x000000) : Hex(0xB40F0F);
            var bd = t == 2 ? Hex(0x47FFFA) : Hex(0xDC1E1E);
            var bg = t == 1 ? Hex(0xF6ECF0) : t == 2 ? Hex(0xE8F8FF) : Hex(0xFAF2F2);
            return new FilterStyle(
                Rgba(fg, 255),
                Rgba(bd, 255),
                Rgba(bg, 255),
                font,
                Beam: t == 2 ? "Cyan" : "Red",
                Temp: false,
                Icon: "Red",
                Size: 1,
                Shape: "Square",
                Sound: 5,
                Volume: 300);
        }

        // T0 (S Tier): unmistakable global alert across all 6 themes (PlayAlertSound 6 300).
        if (i == 0)
        {
            return new FilterStyle(
                Rgba(tb.T0Text, 255),
                Rgba(tb.T0Border, 255),
                Rgba(tb.T0Bg, 255),
                font,
                Beam: tb.T0Beam,
                Temp: false,
                Icon: tb.T0Beam,
                Size: 0,
                Shape: acc.Shape,
                Sound: 6,
                Volume: 300);
        }

        // T1 (A Tier): high-value permanent beam + loud alert.
        if (i == 1)
        {
            bool useFamilyAccent = styleFamily is "card" or "scarab" or "league329" or "gold";
            var bg = useFamilyAccent ? Mix(acc.Bg, acc.Border, 0.55) : tb.T1Bg;
            var fg = useFamilyAccent && t == 0 && styleFamily == "card" ? acc.Text : tb.T1Text;
            var bd = useFamilyAccent ? acc.Border : tb.T1Border;
            string beam = useFamilyAccent && acc.Beam != "" ? acc.Beam : tb.T1Beam;
            return new FilterStyle(
                Rgba(fg, 255),
                Rgba(bd, 255),
                Rgba(bg, 250),
                font,
                Beam: beam,
                Temp: false,
                Icon: beam,
                Size: 0,
                Shape: acc.Shape,
                Sound: 1,
                Volume: 300);
        }

        // T2 (B Tier): bright family identity, temp beam, medium-high sound.
        if (i == 2)
        {
            var bg = Mix(tb.DarkBg, acc.Bg, 0.9);
            return new FilterStyle(
                Rgba(acc.Text, 255),
                Rgba(acc.Border, 255),
                Rgba(bg, 245),
                font,
                Beam: acc.BeamT2 ? acc.Beam : "",
                Temp: acc.BeamT2,
                Icon: acc.Icon,
                Size: 1,
                Shape: acc.Shape,
                Sound: 2,
                Volume: 250);
        }

        // T3 (C Tier): clear border, smaller icon, optional soft alert.
        if (i == 3)
        {
            var bg = Mix(tb.DarkBg, acc.Bg, 0.72);
            return new FilterStyle(
                Rgba(acc.Text, 255),
                Rgba(acc.Border, 235),
                Rgba(bg, 235),
                font,
                Beam: acc.SoundT3 ? acc.Beam : "",
                Temp: acc.SoundT3,
                Icon: acc.Icon,
                Size: 1,
                Shape: acc.Shape,
                Sound: acc.SoundT3 ? 3 : 0,
                Volume: acc.SoundT3 ? 200 : 0);
        }

        // T4 (D Tier): readable compact plate without beam.
        if (i == 4)
        {
            var bg = Mix(tb.DarkBg, acc.Bg, 0.5);
            return new FilterStyle(
                Rgba(Mix(acc.Text, Hex(0xCCCCCC), 0.15), 255),
                Rgba(acc.Border, 195),
                Rgba(bg, 225),
                font,
                Beam: "",
                Temp: false,
                Icon: acc.Icon,
                Size: 2,
                Shape: acc.Shape,
                Sound: styleFamily is "map" or "league329" ? 4 : 0,
                Volume: styleFamily is "map" or "league329" ? 200 : 0);
        }

        // T5..T10 (E+, E-, Supplies 1..4): progressively dimmer utility styling.
        double fade = i switch { 5 => 0.90, 6 => 0.80, 7 => 0.72, 8 => 0.64, 9 => 0.56, _ => 0.50 };
        int bgAlpha = i switch { 5 => 218, 6 => 205, 7 => 195, 8 => 185, 9 => 175, _ => 165 };
        int borderAlpha = i switch { 5 => 160, 6 => 130, 7 => 110, 8 => 95, 9 => 80, _ => 70 };
        int snd = i == 5 && styleFamily is "map" or "league329" ? 5 : 0;
        return new FilterStyle(
            Rgba(Dim(acc.Text, fade), 245),
            Rgba(Dim(acc.Border, fade), borderAlpha),
            Rgba(Mix(tb.DarkBg, acc.Bg, 0.30 * fade), bgAlpha),
            font,
            Beam: "",
            Temp: false,
            Icon: i == 5 && styleFamily is "map" or "league329" ? acc.Icon : "",
            Size: 2,
            Shape: acc.Shape,
            Sound: snd,
            Volume: snd > 0 ? 200 : 0);
    }

    // Chase endgame maps (Valdo, Nightmare, Shaper Guardian, Vaal Temple): white bg, purple text/border (100 0 122), PlayAlertSound 1 300, 0 Red Square.
    internal static FilterStyle ResolveEndgameMapStyle(int theme)
    {
        int t = Math.Clamp(theme, 0, ThemeCount - 1);
        string beam = t == 2 ? "Cyan" : "Purple";
        return new FilterStyle(
            [100, 0, 122, 255],
            [100, 0, 122, 255],
            [255, 255, 255, 255],
            45,
            Beam: beam,
            Temp: false,
            Icon: "Red",
            Size: 0,
            Shape: "Square",
            Sound: 1,
            Volume: 300);
    }

    internal static IReadOnlyDictionary<string, FilterStyle[]> CategoryPalettes(int theme)
    {
        var map = new Dictionary<string, FilterStyle[]>(Families.Length, StringComparer.Ordinal);
        foreach (var fam in Families)
            map[fam] = Enumerable.Range(0, 12).Select(t => ResolveStyle(theme, fam, t)).ToArray();
        return map;
    }
}
