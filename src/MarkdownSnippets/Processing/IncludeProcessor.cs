class IncludeProcessor
{
    DocumentConvention convention;
    Dictionary<string, Include> includesLookup;
    IReadOnlyDictionary<string, IReadOnlyList<Snippet>> snippets;
    IReadOnlyList<string> allFiles;
    string targetDirectory;
    RepositoryBoundary boundary;

    // Cache of Include instances built from snippets. The Lines() split on Snippet.Value
    // (and the Include allocation itself) are wasted work when the same snippet is used as
    // an include multiple times - across both repeats within a file and reuse across files.
    Dictionary<string, Include> snippetIncludeCache = new(StringComparer.Ordinal);

    public IncludeProcessor(
        DocumentConvention convention,
        IReadOnlyList<Include> includes,
        IReadOnlyDictionary<string, IReadOnlyList<Snippet>> snippets,
        string targetDirectory,
        RepositoryBoundary boundary,
        IReadOnlyList<string> allFiles)
    {
        targetDirectory = Path.GetFullPath(targetDirectory);
        this.targetDirectory = targetDirectory.Replace('\\', '/');
        this.boundary = boundary;
        this.convention = convention;
        includesLookup = includes.ToDictionary(_ => _.Key);
        this.snippets = snippets;
        this.allFiles = allFiles;
    }

    public bool TryProcessInclude(List<Line> lines, Line line, ICollection<Include> used, int index, List<MissingInclude> missing, string? relativePath)
    {
        var current = line.Current;

        if (current.StartsWith("include: "))
        {
            var includeKey = line.Current[9..];
            Inner(lines, line, used, index, missing, includeKey, relativePath);
            return true;
        }

        if (convention == DocumentConvention.SourceTransform)
        {
            return false;
        }

        static string GetIncludeKey(CharSpan substring)
        {
            var indexOfDotPath = substring.IndexOf(". path:", StringComparison.Ordinal);
            if (indexOfDotPath != -1)
            {
                return substring[..indexOfDotPath].ToString();
            }

            return substring[..^4].ToString();
        }

        var indexSingleLineInclude = current.IndexOf("<!-- singleLineInclude: ", StringComparison.Ordinal);
        if (indexSingleLineInclude > 0)
        {
            var substring = current.AsSpan()[(indexSingleLineInclude + 24)..];
            var includeKey = GetIncludeKey(substring);
            Inner(lines, line, used, index, missing, includeKey, relativePath);
            return true;
        }

        if (current.StartsWith("<!-- include: ", StringComparison.Ordinal))
        {
            var substring = current.AsSpan()[14..];
            var includeKey = GetIncludeKey(substring);
            lines.RemoveUntil(index + 1, "<!-- endInclude -->", line.Path, line);
            Inner(lines, line, used, index, missing, includeKey, relativePath);
            return true;
        }

        var indexOfInclude = current.IndexOf("<!-- include: ", StringComparison.Ordinal);
        if (indexOfInclude > 0)
        {
            var substring = current.AsSpan()[(indexOfInclude + 14)..];
            var includeKey = GetIncludeKey(substring);
            lines.RemoveUntil(index + 1, "<!-- endInclude -->", line.Path, line);
            Inner(lines, line, used, index, missing, includeKey, relativePath);
            return true;
        }

        return false;
    }

    void Inner(List<Line> lines, Line line, ICollection<Include> used, int index, List<MissingInclude> missing, string includeKey, string? relativePath)
    {
        if (includesLookup.TryGetValue(includeKey, out var include))
        {
            AddInclude(lines, line, used, index, include, true);
            return;
        }

        if (snippets.TryGetValue(includeKey, out var snippetsResult))
        {
            if (snippetsResult.Count > 1)
            {
                throw new("Only one snippet may be used as an include");
            }

            if (snippetsResult.Count == 1)
            {
                if (!snippetIncludeCache.TryGetValue(includeKey, out var snippetInclude))
                {
                    var snippet = snippetsResult[0];
                    snippetInclude = Include.Build(snippet.Key, snippet.Value.Lines(), snippet.Path);
                    snippetIncludeCache[includeKey] = snippetInclude;
                }
                AddInclude(lines, line, used, index, snippetInclude, true);
                return;
            }
        }

        if (includeKey.StartsWith("http"))
        {
            var (success, httpPath) = Downloader.DownloadFile(includeKey).GetAwaiter().GetResult();
            if (success)
            {
                include = Include.Build(includeKey, File.ReadAllLines(httpPath!), null);
                AddInclude(lines, line, used, index, include, false);
                return;
            }
        }

        if (RelativeFile.Find(allFiles, boundary, targetDirectory, includeKey, relativePath, line.Path, out var path))
        {
            include = Include.Build(includeKey, File.ReadAllLines(path), path);
            AddInclude(lines, line, used, index, include, false);
            return;
        }

        missing.Add(new(includeKey, index + 1, line.Path));
        line.Current = $"** Could not find include '{includeKey}' ** <!-- singleLineInclude: {includeKey} -->";
    }

    void AddInclude(List<Line> lines, Line line, ICollection<Include> used, int index, Include include, bool writePath)
    {
        used.Add(include);
        var linesToInject = BuildIncludes(line, include, writePath).ToList();
        lines[index] = linesToInject[0];

        if (linesToInject.Count > 1)
        {
            lines.InsertRange(index + 1, linesToInject.GetRange(1, linesToInject.Count - 1));
        }
    }

    IEnumerable<Line> BuildIncludes(Line line, Include include, bool writePath)
    {
        var path = GetPath(include);

        var count = include.Lines.Count;
        if (count == 0)
        {
            return BuildEmpty(line, path, include, writePath);
        }

        if (count == 1)
        {
            return BuildSingle(line, path, include, writePath);
        }

        return BuildMultiple(line, path, include, writePath);
    }

    static IEnumerable<Line> BuildMultiple(Line line, string? path, Include include, bool writePath)
    {
        var lines = include.Lines;
        var count = lines.Count;
        var first = lines[0];
        var key = include.Key;
        if (ShouldWriteIncludeOnDiffLine(first))
        {
            if (writePath)
            {
                yield return line.WithCurrent($"<!-- include: {key}. path: {path} -->");
            }
            else
            {
                yield return line.WithCurrent($"<!-- include: {key} -->");
            }

            yield return new(first, path, 1);
        }
        else
        {
            if (writePath)
            {
                yield return line.WithCurrent($"{first}<!-- include: {key}. path: {path} -->");
            }
            else
            {
                yield return line.WithCurrent($"{first}<!-- include: {key} -->");
            }
        }

        for (var index = 1; index < lines.Count - 1; index++)
        {
            var includeLine = lines[index];
            yield return new(includeLine, path, index);
        }

        var last = lines[^1];
        if (ShouldWriteIncludeOnDiffLine(last))
        {
            yield return new(last, path, count);
            yield return new("<!-- endInclude -->", path, count);
        }
        else
        {
            yield return new($"{last}<!-- endInclude -->", path, count);
        }
    }

    static bool ShouldWriteIncludeOnDiffLine(string line) =>
        SnippetKey.IsSnippetLine(line) ||
        line.StartsWith("<!-- endSnippet -->") ||
        line.StartsWith('#') ||
        line.EndsWith("```") ||
        line.StartsWith('|') ||
        line.EndsWith('|');

    static IEnumerable<Line> BuildEmpty(Line line, string? path, Include include, bool writePath)
    {
        if (writePath)
        {
            yield return line.WithCurrent($"<!-- emptyInclude: {include.Key}. path: {path} -->");
        }
        else
        {
            yield return line.WithCurrent($"<!-- emptyInclude: {include.Key} -->");
        }
    }

    static IEnumerable<Line> BuildSingle(Line line, string? path, Include include, bool writePath)
    {
        var first = include.Lines[0];
        var key = include.Key;
        if (ShouldWriteIncludeOnDiffLine(first))
        {
            if (writePath)
            {
                yield return line.WithCurrent($"<!-- include: {key}. path: {path} -->");
            }
            else
            {
                yield return line.WithCurrent($"<!-- include: {key} -->");
            }

            yield return new(first, path, 1);
            yield return new("<!-- endInclude -->", path, 1);
        }
        else
        {
            if (writePath)
            {
                yield return line.WithCurrent($"{first}<!-- singleLineInclude: {key}. path: {path} -->");
            }
            else
            {
                yield return line.WithCurrent($"{first}<!-- singleLineInclude: {key} -->");
            }
        }
    }

    string? GetPath(IContent include)
    {
        if (include.Path == null)
        {
            return null;
        }

        var path = include.Path.Replace('\\', '/');
        if (!path.StartsWith(targetDirectory))
        {
            return path;
        }

        return path[targetDirectory.Length..];
    }
}