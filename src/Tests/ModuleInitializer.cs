public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        VerifierSettings.AddExtraSettings(_ => _.OmitTrailingIndentSpace = true);
        Downloader.httpClient = new(new FakeHttpHandler());
        // Isolate from the machine wide cache, which may hold real downloads
        Downloader.cache = Path.Combine(Path.GetTempPath(), "MarkdownSnippetsTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Downloader.cache);
        VerifierSettings.IgnoreStackTrace();
        VerifierSettings.AddExtraSettings(serializer =>
        {
            var converters = serializer.Converters;
            converters.Add(new ProcessResultConverter());
            converters.Add(new SnippetConverter());
        });
        VerifierSettings.Inline(maxLines: 20, applyMaxLinesToExisting: true);
        VerifierSettings.AddScrubber(_ => _.Replace('\\', '/'));
    }
}
