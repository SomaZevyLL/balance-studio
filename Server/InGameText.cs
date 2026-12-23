namespace BalanceStudio;

/// <summary>
/// Centralized language resolver for all in-game chat messages, command replies, and notifications.
/// Defaults strictly to English ("en", 0 Cyrillic characters) on a clean install or when unset;
/// switches to Russian ("ru") only when explicitly configured in Access settings.
/// </summary>
public static class InGameText
{
    public const string DefaultLanguage = "en";

    static volatile Func<string>? _languageProvider;

    public static string Normalize(string? lang) =>
        string.Equals(lang?.Trim(), "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : DefaultLanguage;

    public static string CurrentLanguage => Normalize(_languageProvider?.Invoke());

    public static bool IsRu => string.Equals(CurrentLanguage, "ru", StringComparison.OrdinalIgnoreCase);

    public static string L(string ru, string en) => IsRu ? ru : en;

    public static string L(bool ru, string ruText, string enText) => ru ? ruText : enText;

    public static IDisposable BindProvider(Func<string> provider)
    {
        var previous = _languageProvider;
        _languageProvider = provider;
        return new Scope(previous, provider);
    }

    sealed class Scope(Func<string>? previous, Func<string> owned) : IDisposable
    {
        int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            if (ReferenceEquals(_languageProvider, owned))
                _languageProvider = previous;
        }
    }
}
