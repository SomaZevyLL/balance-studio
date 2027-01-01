namespace BalanceStudio;

internal static class StudioPlainName
{
    // A small alphabet also excludes formatting commands, combining overlays, control and zero-width characters.
    internal static bool Valid(string? value, int max = 40)
    {
        if (string.IsNullOrEmpty(value) || value.Length > max || value[0] == ' ' || value[^1] == ' ') return false;
        bool letter = false;
        foreach (char c in value)
        {
            if (char.IsAsciiLetterOrDigit(c) || c is >= 'А' and <= 'я' or 'ё' or 'Ё'
                || c is >= '\u00C0' and <= '\u024F' && char.IsLetter(c)
                || c is >= '\u0400' and <= '\u052f' && char.IsLetter(c)) letter = true;
            else if (c is not (' ' or '-' or '\'' or '’' or ',')) return false;
        }
        return letter;
    }

    internal static string? Display(string? value, bool rare) =>
        rare ? Valid(value) ? value : null : string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
