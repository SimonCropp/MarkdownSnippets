public class DirectoryMarkdownProcessorTests
{
    [Test]
    public void Run()
    {
        var root = GitRepoDirectoryFinder.FindForFilePath();

        var processor = new DirectoryMarkdownProcessor(
            targetDirectory: root,
            directoryIncludes: path => !path.Contains("IncludeFileFinder") &&
                                       !path.Contains("DirectoryMarkdownProcessor") &&
                                       !DefaultDirectoryExclusions.ShouldExcludeDirectory(path),
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            tocLevel: 1,
            tocExcludes: new List<string> { "Icon", "Credits", "Release Notes" });
        processor.Run();
    }

    [Test]
    public Task InPlaceOverwriteExists()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteExists.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1", "thePath"));
        processor.Run();

        var fileInfo = new FileInfo(Path.Combine(root, "file.md"));
        return VerifyFile(fileInfo)
            .Snapshot(
                """
                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->

                The include text<!-- singleLineInclude: fileToInclude.txt -->

                Line 1<!-- include: multiLineFileToInclude.txt -->

                Line 2<!-- endInclude -->

                <!-- include: includeWithCode.txt -->
                ```
                The Code
                ```
                <!-- endInclude -->

                """);
    }

    [Test]
    public Task InPlaceOverwriteExistsMdx()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteExistsMdx.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1", "thePath"));
        processor.Run();

        var fileInfo = new FileInfo(Path.Combine(root, "file.mdx"));
        return VerifyFile(fileInfo)
            .Snapshot(
                """
                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->

                The include text<!-- singleLineInclude: fileToInclude.txt -->

                Line 1<!-- include: multiLineFileToInclude.txt -->

                Line 2<!-- endInclude -->

                <!-- include: includeWithCode.txt -->
                ```
                The Code
                ```
                <!-- endInclude -->

                """);
    }

    [Test]
    public Task InPlaceOverwriteNotExists()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteNotExists.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            writeHeader: false,
            readOnly: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1", "thePath"));
        processor.Run();

        var fileInfo = new FileInfo(Path.Combine(root, "file.md"));
        return VerifyFile(fileInfo)
            .Snapshot(
                """
                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->

                The include text<!-- singleLineInclude: fileToInclude.txt -->

                Line 1<!-- include: multiLineFileToInclude.txt -->

                Line 2<!-- endInclude -->

                <!-- include: includeWithCode.txt -->
                ```
                The Code
                ```
                <!-- endInclude -->

                """);
    }

    [Test]
    public Task InPlaceOverwriteUrlSnippet()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteUrlSnippet.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task InPlaceOverwriteUrlInclude()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteUrlInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                The MIT License (MIT)<!-- include: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/license.txt -->

                Copyright (c) 2013 Simon Cropp

                Permission is hereby granted, free of charge, to any person obtaining a copy of
                this software and associated documentation files (the "Software"), to deal in
                the Software without restriction, including without limitation the rights to
                use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
                the Software, and to permit persons to whom the Software is furnished to do so,
                subject to the following conditions:

                The above copyright notice and this permission notice shall be included in all
                copies or substantial portions of the Software.

                THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
                IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
                FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
                COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
                IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
                CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.<!-- endInclude -->

                """);
    }

    [Test]
    public Task InPlaceOverwriteWithFileSnippetMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.InPlaceOverwriteWithFileSnippetMissing.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            convention: DocumentConvention.InPlaceOverwrite,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            treatMissingAsWarning: true);

        processor.Run();

        var fileInfo = new FileInfo(Path.Combine(root, "file.md"));
        return VerifyFile(fileInfo)
            .Snapshot(
                """
                <!-- snippet: missing.txt -->
                ```
                ** Could not find snippet 'missing.txt' **
                ```
                <!-- endSnippet -->

                """);
    }

    [Test]
    public async Task ReadOnly()
    {
        var root = Path.GetFullPath("DirectoryMarkdownProcessor/Readonly");
        try
        {
            var processor = new DirectoryMarkdownProcessor(root,
                writeHeader: false,
                readOnly: true,
                newLine: "\r",
                directoryIncludes: _ => true,
                markdownDirectoryIncludes: _ => true,
                snippetDirectoryIncludes: _ => true);
            processor.AddSnippets(
                SnippetBuild("snippet1"),
                SnippetBuild("snippet2")
            );
            processor.Run();

            var fileInfo = new FileInfo(Path.Combine(root, "one.md"));
            await Assert.That(fileInfo.IsReadOnly).IsTrue();
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(root))
            {
                FileEx.ClearReadOnly(file);
            }
        }
    }

    [Test]
    public Task FileSnippetMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.FileSnippetMissing.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\n",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        return Throws(() => processor.Run())
            .Snapshot(
                """
                {
                  Type: MissingSnippetsException,
                  Missing: [
                    {
                      Key: missing.txt,
                      LineNumber: 1,
                      File: {CurrentDirectory}DirectoryMarkdownProcessor/FileSnippetMissing/one.source.md
                    }
                  ],
                  Message:
                Missing snippets:
                  {CurrentDirectory}DirectoryMarkdownProcessor/FileSnippetMissing/one.source.md: missing.txt
                }
                """);
    }

    [Test]
    public Task UrlSnippetMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.UrlSnippetMissing.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\n",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        return Throws(() => processor.Run())
            .Snapshot(
                """
                {
                  Type: MissingSnippetsException,
                  Missing: [
                    {
                      Key: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/missing.txt,
                      LineNumber: 1,
                      File: {CurrentDirectory}DirectoryMarkdownProcessor/UrlSnippetMissing/one.source.md
                    }
                  ],
                  Message:
                Missing snippets:
                  {CurrentDirectory}DirectoryMarkdownProcessor/UrlSnippetMissing/one.source.md: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/missing.txt
                }
                """);
    }

    [Test]
    public Task ValidationErrors()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.ValidationErrors.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            validateContent: true,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        return Throws(() => processor.Run());
    }

    [Test]
    public async Task ValidationIgnoresCodeBlocksAndInlineCode()
    {
        // Invalid words and the null-forgiving `!` appear only inside inline code and a fenced
        // code block, so none of them should be reported.
        var result = Validate(
            """
            Inline `you` and `simple!` are ignored.
            ```cs
            you we our simple!
            ```
            """);
        await Assert.That(result.ValidationErrors).IsEmpty();
    }

    [Test]
    public async Task ValidationErrorsForUnclosedCodeFence()
    {
        var result = Validate(
            """
            Prose.
            ```cs
            you we our
            """);
        var error = await Assert.That(result.ValidationErrors).HasSingleItem();
        await Assert.That(error.Error).Contains("Unclosed code fence");
        await Assert.That(error.Line).IsEqualTo(2);
    }

    [Test]
    public async Task ValidationLongerFenceIsNotClosedByShorterInnerFence()
    {
        // The outer four-backtick fence wraps a three-backtick block; the inner ``` must not
        // close it, and everything inside stays unvalidated with no unclosed-fence error.
        var result = Validate(
            """
            ````
            ```cs
            you we our simple!
            ```
            ````
            """);
        await Assert.That(result.ValidationErrors).IsEmpty();
    }

    static ProcessResult Validate(string markdown)
    {
        var processor = new MarkdownProcessor(
            convention: DocumentConvention.InPlaceOverwrite,
            snippets: new Dictionary<string, IReadOnlyList<Snippet>>(),
            includes: [],
            appendSnippets: SimpleSnippetMarkdownHandling.Append,
            snippetSourceFiles: [],
            allFiles: [],
            tocLevel: 2,
            writeHeader: false,
            targetDirectory: "c:/root",
            validateContent: true);
        var builder = new StringBuilder();
        using var reader = new StringReader(markdown);
        using var writer = new StringWriter(builder);
        return processor.Apply(reader, writer, "file.md");
    }

    [Test]
    public Task UrlIncludeMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.UrlIncludeMissing.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\n",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        return Throws(() => processor.Run())
            .Snapshot(
                """
                {
                  Type: MissingIncludesException,
                  Missing: [
                    {
                      Key: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/missing.txt,
                      LineNumber: 1,
                      File: {CurrentDirectory}DirectoryMarkdownProcessor/UrlIncludeMissing/one.source.md
                    }
                  ],
                  Message: Missing includes: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/missing.txt
                }
                """);
    }

    [Test]
    public Task UrlSnippet()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.UrlSnippet.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task BinaryFileSnippet()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.BinaryFileSnippet.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                <!-- snippet: sourceFile.dot -->
                <a id='snippet-sourceFile.dot'></a>
                ```dot
                From Source File
                ```
                <sup><a href='#snippet-sourceFile.dot' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->

                """);
    }

    [Test]
    public Task FileSnippetWithWhiteSpace()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.FileSnippetWithWhiteSpace.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task Mdx()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.Mdx.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.mdx");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task FileSnippet()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.FileSnippet.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task FileSnippetExplicitIncludeBypassesExcludeSnippetFiles()
    {
        // `ExcludeSnippetFiles` should stop MarkdownSnippets from scanning the file for
        // `begin-snippet`/`end-snippet` markers, but an explicit `snippet: sourceFile.txt`
        // in a markdown file must still resolve to the whole-file contents — that lookup
        // goes through allFiles, which remains unfiltered.
        // Own copy of the FileSnippet fixture, so it does not race FileSnippet writing the same one.md
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.FileSnippetExplicitInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            snippetFileIncludes: path => Path.GetFileName(path) != "sourceFile.txt");
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task FileSnippetWithHash()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.FileSnippetWithHash.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result));
    }

    [Test]
    public Task MixedCaseInclude()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.MixedCaseInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                The include text<!-- singleLineInclude: fIletoinClude.txt -->

                """);
    }

    [Test]
    public Task ExplicitFileInclude()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.ExplicitFileInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                The include text 1<!-- singleLineInclude: fileToInclude1.txt -->

                The include text 2<!-- singleLineInclude: /fileToInclude2.txt -->

                The include text 3<!-- singleLineInclude: fileToInclude3.txt -->

                The include text 4<!-- singleLineInclude: /fileToInclude4.txt -->

                The include text 5<!-- singleLineInclude: Nested/fileToInclude5.txt -->

                The include text 6<!-- singleLineInclude: /Nested/fileToInclude6.txt -->

                """);
    }

    [Test]
    public Task ExplicitFileIncludeWithMergedSnippet()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.ExplicitFileIncludeWithMergedSnippet.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1"));
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                some content

                The include text<!-- include: fileToInclude.txt -->

                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```.cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Navigate to start of snippet `snippet1`'>anchor</a></sup>
                <!-- endSnippet -->
                <!-- endInclude -->

                """);
    }

    [Test]
    public Task ExplicitFileIncludeWithSnippetAtEnd()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.ExplicitFileIncludeWithSnippetAtEnd.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1"));
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                The include text<!-- include: fileToInclude.txt -->

                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->
                <!-- endInclude -->

                """);
    }

    [Test]
    public Task UrlInclude()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.UrlInclude.Path);
        var processor = new DirectoryMarkdownProcessor(root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.Run();

        var result = Path.Combine(root, "one.md");

        return Verify(File.ReadAllText(result))
            .Snapshot(
                """
                The MIT License (MIT)<!-- include: https://raw.githubusercontent.com/SimonCropp/MarkdownSnippets/master/license.txt -->

                Copyright (c) 2013 Simon Cropp

                Permission is hereby granted, free of charge, to any person obtaining a copy of
                this software and associated documentation files (the "Software"), to deal in
                the Software without restriction, including without limitation the rights to
                use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
                the Software, and to permit persons to whom the Software is furnished to do so,
                subject to the following conditions:

                The above copyright notice and this permission notice shall be included in all
                copies or substantial portions of the Software.

                THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
                IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
                FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
                COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
                IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
                CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.<!-- endInclude -->

                """);
    }

    [Test]
    public Task Convention()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.Convention.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(
            SnippetBuild("snippet1"),
            SnippetBuild("snippet2")
        );
        processor.Run();

        var builder = new StringBuilder();
        foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories).OrderBy(_ => _))
        {
            builder.AppendLineN(file.Replace(root, ""));
            builder.AppendLineN(File.ReadAllText(file));
            builder.AppendLineN();
        }

        return Verify(builder.ToString());
    }
    [Test]
    public Task ConventionWithNestedDir()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.ConventionWithNestedDir.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\r",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(SnippetBuild("snippet1"));
        processor.Run();

        var builder = new StringBuilder();
        foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories).OrderBy(_ => _))
        {
            builder.AppendLineN(file.Replace(root, ""));
            builder.AppendLineN(File.ReadAllText(file));
            builder.AppendLineN();
        }

        return Verify(builder.ToString())
            .Snapshot(
                """
                /mdsource/Nested/one.source.md
                snippet: snippet1

                /Nested/one.md
                <!-- snippet: snippet1 -->
                <a id='snippet-snippet1'></a>
                ```cs
                the code from snippet1
                ```
                <sup><a href='#snippet-snippet1' title='Start of snippet'>anchor</a></sup>
                <!-- endSnippet -->


                """);
    }

    [Test]
    public void MustErrorByDefaultWhenIncludesAreMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.MissingInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            newLine: "\n");
        Assert.Throws<MissingIncludesException>(() => processor.Run());
    }

    [Test]
    public void MustNotErrorForMissingIncludesIfConfigured()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.MissingInclude.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            treatMissingAsWarning: true,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            newLine: "\n");
        processor.Run();
    }

    [Test]
    public void MustErrorByDefaultWhenSnippetsAreMissing()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.MissingSnippets.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            newLine: "\n");
        Assert.Throws<MissingSnippetsException>(() => processor.Run());
    }

    [Test]
    public void MustNotErrorForMissingSnippetsIfConfigured()
    {
        var root = Path.GetFullPath(ProjectFiles.DirectoryMarkdownProcessor.MissingSnippets.Path);
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            treatMissingAsWarning: true,
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true,
            newLine: "\n");
        processor.Run();
    }

    [Test]
    public async Task DoesNotRewriteWhenContentUnchanged()
    {
        using var directory = new TempDirectory();
        await File.WriteAllTextAsync(Path.Combine(directory, "one.source.md"), "snippet: snippet1");
        var target = Path.Combine(directory, "one.md");

        BuildTempProcessor(directory).Run();

        // Stamp a distinct past write time, then re-run with an unchanged source.
        // The output is identical, so it must not be rewritten.
        var sentinel = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(target, sentinel);

        BuildTempProcessor(directory).Run();

        await Assert.That(File.GetLastWriteTimeUtc(target)).IsEqualTo(sentinel);
    }

    [Test]
    public async Task RewritesWhenContentChanged()
    {
        using var directory = new TempDirectory();
        var source = Path.Combine(directory, "one.source.md");
        await File.WriteAllTextAsync(source, "snippet: snippet1");
        var target = Path.Combine(directory, "one.md");

        BuildTempProcessor(directory).Run();
        var firstContent = await File.ReadAllTextAsync(target);

        await File.WriteAllTextAsync(source, "snippet: snippet2");
        BuildTempProcessor(directory).Run();
        var secondContent = await File.ReadAllTextAsync(target);

        await Assert.That(secondContent).IsNotEqualTo(firstContent);
        await Assert.That(secondContent).Contains("snippet2");
    }

    [Test]
    public async Task RetriesWriteWhenTargetTemporarilyLocked()
    {
        using var directory = new TempDirectory();
        var source = Path.Combine(directory, "one.source.md");
        await File.WriteAllTextAsync(source, "snippet: snippet1");
        var target = Path.Combine(directory, "one.md");

        BuildTempProcessor(directory).Run();

        // Change the source so the next run must write (rather than skip as unchanged).
        await File.WriteAllTextAsync(source, "snippet: snippet2");

        // Hold a shared read lock on the target, mirroring another process (e.g. nuget
        // pack) reading the file mid-build. This denies the write until released.
        var stream = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            // Release on a dedicated thread rather than the thread pool. Under parallel
            // test runs the pool can be saturated, and pool thread injection is far
            // slower than the write retry budget, so a queued releaser can arrive after
            // the retries are already exhausted.
            var releaser = new Thread(() =>
            {
                Thread.Sleep(200);
                stream.Dispose();
            })
            {
                IsBackground = true
            };
            releaser.Start();

            // Must retry past the transient lock and complete without throwing.
            BuildTempProcessor(directory).Run();

            releaser.Join();
        }
        finally
        {
            // Always release, so a failing run reports its own error rather than being
            // masked by TempDirectory.Dispose failing to delete a still-locked file.
            // ReSharper disable once MethodHasAsyncOverload
            stream.Dispose();
        }

        await Assert.That(await File.ReadAllTextAsync(target)).Contains("snippet2");
    }

    static DirectoryMarkdownProcessor BuildTempProcessor(string root)
    {
        var processor = new DirectoryMarkdownProcessor(
            root,
            writeHeader: false,
            newLine: "\n",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
        processor.AddSnippets(
            SnippetBuild("snippet1"),
            SnippetBuild("snippet2"));
        return processor;
    }

    static Snippet SnippetBuild(string key, string? path = null) =>
        Snippet.Build(
            language: "cs",
            startLine: 1,
            endLine: 2,
            value: "the code from " + key,
            key: key,
            path: path,
            expressiveCode: null);
}
