using System.Runtime.InteropServices;

// Files read for `include:` and `snippet:`, and files found while scanning the target directory,
// must be inside the git repository that contains the target directory. When the target directory
// is not in a repository, the target directory itself is the boundary.
//
// On runtimes that can read link targets (.NET 6 and later) symbolic links and junctions are
// followed, so a link inside the repository that points outside it is also outside the boundary.
// Older runtimes check the path only.
class RepositoryBoundary
{
    static StringComparison comparison =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
        RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

    string rootPrefix;

    public RepositoryBoundary(string targetDirectory)
    {
        var fullTarget = Path.GetFullPath(targetDirectory);
        if (!Directory.Exists(fullTarget) ||
            !GitRepoDirectoryFinder.TryFindForDirectory(fullTarget, out var repository))
        {
            repository = fullTarget;
        }

        Root = Path.GetFullPath(repository);
        rootPrefix = Prefix(Normalize(Root));
    }

    public string Root { get; }

    // For a path built from an include or snippet key. resolvedPath is where the path leads, after
    // following any links, for reporting a path that is outside.
    public bool Contains(string path, out string resolvedPath)
    {
        resolvedPath = Path.GetFullPath(path);
        if (!IsUnder(Normalize(resolvedPath), rootPrefix))
        {
            return false;
        }

#if NET6_0_OR_GREATER
        try
        {
            if (!HasLinkBelowRoot(resolvedPath))
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        if (!TryResolveLinks(resolvedPath, out var resolved))
        {
            return false;
        }

        resolvedPath = resolved;
        return IsUnder(Normalize(resolved), ResolvedRootPrefix);
#else
        return true;
#endif
    }

    // For an entry found while scanning a directory that is already within the boundary. Only a
    // link can lead outside, so other entries need no further file system calls.
    public bool ContainsEntry(FileSystemInfo entry)
    {
#if NET6_0_OR_GREATER
        if ((entry.Attributes & FileAttributes.ReparsePoint) == 0)
        {
            return true;
        }

        try
        {
            // Some reparse points, such as cloud placeholder files, are not links.
            if (entry.LinkTarget == null)
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        return TryResolveLinks(entry.FullName, out var resolved) &&
               IsUnder(Normalize(resolved), ResolvedRootPrefix);
#else
        return true;
#endif
    }

#if NET6_0_OR_GREATER
    static char[] separators = ['/', '\\'];

    string? resolvedRootPrefix;

    // The root itself may be reached through a link (for example /tmp on macOS), so a resolved
    // path is compared to the resolved root. Only worked out once a link is found.
    string ResolvedRootPrefix =>
        resolvedRootPrefix ??= TryResolveLinks(Root, out var resolvedRoot)
            ? Prefix(Normalize(resolvedRoot))
            : rootPrefix;

    bool HasLinkBelowRoot(string fullPath)
    {
        var current = Root;
        var segments = fullPath[Root.Length..].Split(separators, StringSplitOptions.RemoveEmptyEntries);
        foreach (var segment in segments)
        {
            current = Path.Combine(current, segment);
            if (new FileInfo(current).LinkTarget != null)
            {
                return true;
            }
        }

        return false;
    }

    // Follows every link in the path, in the way realpath does. Gives up after 40 links, the limit
    // Linux uses, which also ends a link loop.
    static bool TryResolveLinks(string path, [NotNullWhen(true)] out string? resolved)
    {
        var current = Path.GetFullPath(path);
        try
        {
            for (var links = 0; links <= 40; links++)
            {
                if (!TryFindFirstLink(current, out var linkPath, out var linkTarget, out var remainder))
                {
                    resolved = current;
                    return true;
                }

                var linkDirectory = Path.GetDirectoryName(linkPath)!;
                current = Path.GetFullPath(Path.Combine(linkDirectory, linkTarget, remainder));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        resolved = null;
        return false;
    }

    static bool TryFindFirstLink(
        string path,
        [NotNullWhen(true)] out string? linkPath,
        [NotNullWhen(true)] out string? linkTarget,
        [NotNullWhen(true)] out string? remainder)
    {
        var pathRoot = Path.GetPathRoot(path)!;
        var segments = path[pathRoot.Length..].Split(separators, StringSplitOptions.RemoveEmptyEntries);
        var current = pathRoot;
        for (var i = 0; i < segments.Length; i++)
        {
            current = Path.Combine(current, segments[i]);
            var target = new FileInfo(current).LinkTarget;
            if (target != null)
            {
                linkPath = current;
                linkTarget = target;
                remainder = string.Join(Path.DirectorySeparatorChar, segments, i + 1, segments.Length - i - 1);
                return true;
            }
        }

        linkPath = null;
        linkTarget = null;
        remainder = null;
        return false;
    }
#endif

    static string Normalize(string path) =>
        path.Replace(Path.DirectorySeparatorChar, '/');

    static string Prefix(string root) =>
        root.EndsWith('/') ? root : root + '/';

    static bool IsUnder(string path, string prefix) =>
        path.StartsWith(prefix, comparison) ||
        string.Equals(path + '/', prefix, comparison);
}
