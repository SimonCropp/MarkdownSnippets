public class RepositoryBoundaryTests
{
    [Test]
    public async Task IncludeWithParentPathOutsideRepositoryThrows()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "secret.txt"), "outside-secret");
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "include: ../secret.txt");

        var exception = Assert.Throws<SnippetException>(() => BuildProcessor(repository).Run());
        await Assert.That(exception.Message).Contains("outside the repository root");
    }

    [Test]
    public async Task SnippetWithParentPathOutsideRepositoryThrows()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "secret.txt"), "outside-secret");
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "snippet: ../secret.txt");

        var exception = Assert.Throws<SnippetException>(() => BuildProcessor(repository).Run());
        await Assert.That(exception.Message).Contains("outside the repository root");
    }

    [Test]
    public async Task IncludeWithAbsolutePathOutsideRepositoryThrows()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var secret = Path.Combine(directory, "secret.txt");
        await File.WriteAllTextAsync(secret, "outside-secret");
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), $"include: {secret}");

        var exception = Assert.Throws<SnippetException>(() => BuildProcessor(repository).Run());
        await Assert.That(exception.Message).Contains("outside the repository root");
    }

    [Test]
    public async Task ParentPathInsideRepositoryIsRead()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var shared = Directory.CreateDirectory(Path.Combine(repository, "shared")).FullName;
        await File.WriteAllTextAsync(Path.Combine(shared, "file.txt"), "shared-content");
        var docs = Directory.CreateDirectory(Path.Combine(repository, "docs")).FullName;
        await File.WriteAllTextAsync(Path.Combine(docs, "one.source.md"), "include: ../shared/file.txt");

        // The target directory is a sub directory of the repository, so the include leaves the
        // target directory but stays inside the repository.
        BuildProcessor(docs).Run();

        await Assert.That(await File.ReadAllTextAsync(Path.Combine(docs, "one.md"))).Contains("shared-content");
    }

#if NET6_0_OR_GREATER
    [Test]
    public async Task FileLinkOutsideRepositoryIsNotASnippetSource()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var secret = Path.Combine(directory, "hosts.yml");
        await File.WriteAllTextAsync(secret, "outside-secret: 1");
        var samples = Directory.CreateDirectory(Path.Combine(repository, "samples")).FullName;
        CreateFileLink(Path.Combine(samples, "config.yml"), secret);
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "snippet: config.yml");

        Assert.Throws<MissingSnippetsException>(() => BuildProcessor(repository).Run());
    }

    [Test]
    public async Task IncludeThroughFileLinkOutsideRepositoryThrows()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var secret = Path.Combine(directory, "hosts.yml");
        await File.WriteAllTextAsync(secret, "outside-secret: 1");
        var samples = Directory.CreateDirectory(Path.Combine(repository, "samples")).FullName;
        CreateFileLink(Path.Combine(samples, "config.yml"), secret);
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "include: samples/config.yml");

        var exception = Assert.Throws<SnippetException>(() => BuildProcessor(repository).Run());
        await Assert.That(exception.Message).Contains("outside the repository root");
    }

    [Test]
    public async Task DirectoryLinkOutsideRepositoryIsNotScanned()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var outside = Directory.CreateDirectory(Path.Combine(directory, "outside")).FullName;
        await File.WriteAllTextAsync(Path.Combine(outside, "hosts.txt"), "outside-secret");
        CreateDirectoryLink(Path.Combine(repository, "linked"), outside);
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "snippet: hosts.txt");

        Assert.Throws<MissingSnippetsException>(() => BuildProcessor(repository).Run());
    }

    [Test]
    public async Task IncludeThroughDirectoryLinkOutsideRepositoryThrows()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var outside = Directory.CreateDirectory(Path.Combine(directory, "outside")).FullName;
        await File.WriteAllTextAsync(Path.Combine(outside, "hosts.txt"), "outside-secret");
        CreateDirectoryLink(Path.Combine(repository, "linked"), outside);
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "include: linked/hosts.txt");

        var exception = Assert.Throws<SnippetException>(() => BuildProcessor(repository).Run());
        await Assert.That(exception.Message).Contains("outside the repository root");
    }

    [Test]
    public async Task LinkWithinRepositoryIsRead()
    {
        using var directory = new TempDirectory();
        var repository = CreateRepository(directory);
        var real = Directory.CreateDirectory(Path.Combine(repository, "real")).FullName;
        await File.WriteAllTextAsync(Path.Combine(real, "file.txt"), "inside-content");
        var samples = Directory.CreateDirectory(Path.Combine(repository, "samples")).FullName;
        // A relative target, resolved against the directory that holds the link.
        CreateFileLink(Path.Combine(samples, "alias.txt"), Path.Combine("..", "real", "file.txt"));
        await File.WriteAllTextAsync(Path.Combine(repository, "one.source.md"), "snippet: alias.txt");

        BuildProcessor(repository).Run();

        await Assert.That(await File.ReadAllTextAsync(Path.Combine(repository, "one.md"))).Contains("inside-content");
    }

    static void CreateFileLink(string path, string target) =>
        CreateLink(() => File.CreateSymbolicLink(path, target));

    static void CreateDirectoryLink(string path, string target) =>
        CreateLink(() => Directory.CreateSymbolicLink(path, target));

    // Creating links on Windows needs Developer Mode or elevation.
    static void CreateLink(Action create)
    {
        try
        {
            create();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Skip.Test($"Symbolic links can not be created: {exception.Message}");
        }
    }
#endif

    // A directory with a .git directory, inside the temp directory, so the temp directory itself
    // is outside the repository.
    static string CreateRepository(string directory)
    {
        var repository = Path.Combine(directory, "repository");
        Directory.CreateDirectory(Path.Combine(repository, ".git"));
        return repository;
    }

    static DirectoryMarkdownProcessor BuildProcessor(string targetDirectory) =>
        new(
            targetDirectory,
            writeHeader: false,
            newLine: "\n",
            directoryIncludes: _ => true,
            markdownDirectoryIncludes: _ => true,
            snippetDirectoryIncludes: _ => true);
}
