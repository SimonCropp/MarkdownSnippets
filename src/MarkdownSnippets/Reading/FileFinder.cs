class FileFinder(
    string targetDirectory,
    DocumentConvention convention,
    ShouldIncludeDirectory directoryIncludes,
    ShouldIncludeDirectory markdownDirectoryIncludes,
    ShouldIncludeDirectory snippetDirectoryIncludes,
    ShouldIncludeFile? snippetFileIncludes = null,
    ShouldIncludeFile? markdownFileIncludes = null)
{
    List<string> snippetFiles = [];
    List<string> mdFiles = [];
    List<string> allFiles = [];
    List<string> includeFiles = [];
    RepositoryBoundary boundary = new(targetDirectory);

    public (List<string> snippetFiles, List<string> mdFiles, List<string> includeFiles, List<string> allFiles) FindFiles()
    {
        ProcessFiles(targetDirectory);
        foreach (var subDirectory in EnumerateDirectories(targetDirectory))
        {
            FindFiles(subDirectory);
        }

        snippetFiles.Sort(StringComparer.Ordinal);
        mdFiles.Sort(StringComparer.Ordinal);
        includeFiles.Sort(StringComparer.Ordinal);
        allFiles.Sort(StringComparer.Ordinal);
        return (snippetFiles, mdFiles, includeFiles, allFiles);
    }

    void FindFiles(string directory)
    {
        ProcessFiles(directory);

        foreach (var subDirectory in EnumerateDirectories(directory))
        {
            FindFiles(subDirectory);
        }
    }

    // Links that lead outside the repository are skipped, so neither they nor anything under them
    // can be read as a snippet, include, or markdown file.
    IEnumerable<string> EnumerateDirectories(string directory) =>
        new DirectoryInfo(directory)
            .EnumerateDirectories()
            .Where(boundary.ContainsEntry)
            .Select(_ => Path.Combine(directory, _.Name))
            .Where(_ => directoryIncludes(_));

    void ProcessFiles(string directory)
    {
        var scanForMarkdown = markdownDirectoryIncludes(directory);
        var scanForSnippets = snippetDirectoryIncludes(directory);
        if (scanForSnippets && scanForMarkdown)
        {
            foreach (var file in EnumerateFiles(directory))
            {
                allFiles.Add(file);

                if (file.IsMdFile())
                {
                    ProcessMarkdown(file);

                    continue;
                }

                if (IncludeAsSnippet(file))
                {
                    snippetFiles.Add(file);
                }
            }

            return;
        }

        if (scanForSnippets)
        {
            foreach (var file in EnumerateFiles(directory)
                         .Where(_ => !_.IsMdFile()))
            {
                allFiles.Add(file);
                if (IncludeAsSnippet(file))
                {
                    snippetFiles.Add(file);
                }
            }

            return;
        }

        if (scanForMarkdown)
        {
            foreach (var file in EnumerateFiles(directory)
                         .Where(Paths.IsMdFile))
            {
                allFiles.Add(file);
                ProcessMarkdown(file);
            }
        }
    }

    bool IncludeAsSnippet(string file) =>
        snippetFileIncludes == null || snippetFileIncludes(file);

    bool IncludeAsMarkdown(string file) =>
        markdownFileIncludes == null || markdownFileIncludes(file);

    IEnumerable<string> EnumerateFiles(string directory) =>
        new DirectoryInfo(directory)
            .EnumerateFiles()
            .Where(boundary.ContainsEntry)
            .Select(_ => Path.Combine(directory, _.Name))
            .Where(ShouldInclude);

    void ProcessMarkdown(string file)
    {
        if (file.IsIncludeMdFile())
        {
            includeFiles.Add(file);
            return;
        }

        if (!IncludeAsMarkdown(file))
        {
            return;
        }

        if (convention != DocumentConvention.SourceTransform)
        {
            mdFiles.Add(file);
            return;
        }

        if (file.IsSourceMdFile())
        {
            mdFiles.Add(file);
        }
    }

    static bool ShouldInclude(string file)
    {
        if (file.IsAgentFile())
        {
            return false;
        }

        var extension = FileSnippetExtractor.GetLanguageFromPath(file);
        if (extension == string.Empty)
        {
            return false;
        }

        return !SnippetFileExclusions.IsBinary(extension);
    }
}