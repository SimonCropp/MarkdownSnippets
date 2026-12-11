static class RelativeFile
{
    static bool InnerFind(IReadOnlyList<string> allFiles, RepositoryBoundary boundary, string targetDirectory, string key, string? relativePath, string? linePath, out string path)
    {
        if (!key.Contains('.'))
        {
            path = null!;
            return false;
        }

        // The first existing file that was skipped for being outside the repository. Only reported
        // when no file inside the repository matches the key.
        string? outside = null;

        var relativeToRoot = Path.Combine(targetDirectory, key);
        if (IsUsable(relativeToRoot, boundary, ref outside))
        {
            path = relativeToRoot;
            return true;
        }

        var documentDirectory = Path.GetDirectoryName(relativePath);
        if (documentDirectory != null)
        {
            var relativeToDocument = Path.Combine(targetDirectory, documentDirectory.Trim('/', '\\'), key);
            if (IsUsable(relativeToDocument, boundary, ref outside))
            {
                path = relativeToDocument;
                return true;
            }
        }

        var lineDirectory = Path.GetDirectoryName(linePath);
        if (lineDirectory != null)
        {
            var relativeToLine = Path.Combine(lineDirectory, key);
            if (IsUsable(relativeToLine, boundary, ref outside))
            {
                path = relativeToLine;
                return true;
            }
        }

        if (IsUsable(key, boundary, ref outside))
        {
            path = Path.GetFullPath(key);
            return true;
        }

        // allFiles came from scanning the target directory, which already excluded links that lead
        // outside the repository.
        var suffix = FileEx.PrependSlash(key);
        string? endWith = null;
        foreach (var file in allFiles)
        {
            if (file.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                endWith = file;
                break;
            }
        }
        if (endWith != null)
        {
            path = endWith;
            return true;
        }

        if (outside != null)
        {
            var source = linePath == null ? "" : $" Path: {linePath}.";
            throw new SnippetException($"'{key}' resolves to '{outside}', which is outside the repository root '{boundary.Root}'. Files used by `include:` or `snippet:` must be within the repository.{source}");
        }

        path = null!;
        return false;
    }

    static bool IsUsable(string candidate, RepositoryBoundary boundary, ref string? outside)
    {
        if (!File.Exists(candidate))
        {
            return false;
        }

        if (boundary.Contains(candidate, out var resolved))
        {
            return true;
        }

        outside ??= resolved;
        return false;
    }

    public static bool Find(
        IReadOnlyList<string> allFiles,
        RepositoryBoundary boundary,
        string targetDirectory,
        string key,
        string? relativePath,
        string? linePath,
        [NotNullWhen(true)] out string? path)
    {
        if (!InnerFind(allFiles, boundary, targetDirectory, key, relativePath, linePath, out path))
        {
            return false;
        }

        path = FileEx.FixFileCapitalization(path);
        return true;
    }
}
