namespace JKToolKit.CodexSDK;

internal static class PathCompatibility
{
    internal static bool IsFullyQualified(string path)
    {
#if NETSTANDARD2_0
        if (Path.DirectorySeparatorChar == '/')
            return path.StartsWith("/", StringComparison.Ordinal);

        // A single leading slash or a drive-relative path still depends on the current directory.
        static bool IsSeparator(char c) => c is '/' or '\\';
        return (path.Length >= 2 && IsSeparator(path[0]) && IsSeparator(path[1])) ||
               (path.Length >= 3 && path[0] is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') &&
                path[1] == ':' && IsSeparator(path[2]));
#else
        return Path.IsPathFullyQualified(path);
#endif
    }
}
