using System.Text.RegularExpressions;

namespace JKToolKit.CodexSDK.Exec.Internal;

internal static partial class CodexClientRegexes
{
#if NETSTANDARD2_0
    private static readonly Regex CachedSessionIdRegex = new("(?<![A-Za-z0-9_\\\\-])\"?(?:session(?:[_\\s-]?id)?|thread(?:[_\\s-]?id)?|sid)\"?\\s*[:=]\\s*\"?([^\\s\\\"',}]+)\"?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    internal static Regex SessionIdRegex() => CachedSessionIdRegex;
#else
    [GeneratedRegex("(?<![A-Za-z0-9_\\\\-])\"?(?:session(?:[_\\s-]?id)?|thread(?:[_\\s-]?id)?|sid)\"?\\s*[:=]\\s*\"?([^\\s\\\"',}]+)\"?", RegexOptions.IgnoreCase)]
    internal static partial Regex SessionIdRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedEmailRegex = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}");
    internal static Regex EmailRegex() => CachedEmailRegex;
#else
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")]
    internal static partial Regex EmailRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedBearerRegex = new(@"(authorization\s*[:=]\s*bearer\s+)([^\s""]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    internal static Regex BearerRegex() => CachedBearerRegex;
#else
    [GeneratedRegex(@"(authorization\s*[:=]\s*bearer\s+)([^\s""]+)", RegexOptions.IgnoreCase)]
    internal static partial Regex BearerRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedKeyValueSecretRegex = new(@"\b(api[_-]?key|token|access[_-]?token|refresh[_-]?token|openai[_-]?api[_-]?key|github[_-]?token)\b\s*[:=]\s*([^\s""]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    internal static Regex KeyValueSecretRegex() => CachedKeyValueSecretRegex;
#else
    [GeneratedRegex(@"\b(api[_-]?key|token|access[_-]?token|refresh[_-]?token|openai[_-]?api[_-]?key|github[_-]?token)\b\s*[:=]\s*([^\s""]+)", RegexOptions.IgnoreCase)]
    internal static partial Regex KeyValueSecretRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedOpenAiSkRegex = new(@"\bsk-[A-Za-z0-9]{20,}\b");
    internal static Regex OpenAiSkRegex() => CachedOpenAiSkRegex;
#else
    [GeneratedRegex(@"\bsk-[A-Za-z0-9]{20,}\b")]
    internal static partial Regex OpenAiSkRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedGitHubTokenRegex = new(@"\b(gho|ghp|ghu|ghs|ghr)_[A-Za-z0-9_]{20,}\b|\bgithub_pat_[A-Za-z0-9_]{20,}\b");
    internal static Regex GitHubTokenRegex() => CachedGitHubTokenRegex;
#else
    [GeneratedRegex(@"\b(gho|ghp|ghu|ghs|ghr)_[A-Za-z0-9_]{20,}\b|\bgithub_pat_[A-Za-z0-9_]{20,}\b")]
    internal static partial Regex GitHubTokenRegex();
#endif

#if NETSTANDARD2_0
    private static readonly Regex CachedAwsAccessKeyRegex = new(@"\bAKIA[0-9A-Z]{16}\b");
    internal static Regex AwsAccessKeyRegex() => CachedAwsAccessKeyRegex;
#else
    [GeneratedRegex(@"\bAKIA[0-9A-Z]{16}\b")]
    internal static partial Regex AwsAccessKeyRegex();
#endif
}

