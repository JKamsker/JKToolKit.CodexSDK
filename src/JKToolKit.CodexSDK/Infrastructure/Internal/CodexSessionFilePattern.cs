using System.Text.RegularExpressions;

namespace JKToolKit.CodexSDK.Infrastructure.Internal;

internal static partial class CodexSessionFilePattern
{
#if NETSTANDARD2_0
    private static readonly Regex CachedCreateCore = new(@"^(rollout-.*\.jsonl|.*-[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\.jsonl)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static Regex CreateCore() => CachedCreateCore;
#else
    [GeneratedRegex(@"^(rollout-.*\.jsonl|.*-[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\.jsonl)$", RegexOptions.IgnoreCase)]
    private static partial Regex CreateCore();
#endif

    internal static Regex Create() => CreateCore();
}

