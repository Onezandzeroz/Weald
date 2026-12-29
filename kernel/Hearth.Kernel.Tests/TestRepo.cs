namespace Hearth.Kernel.Tests;

public static class TestRepo
{
    /// <summary>Locates the repository root by walking up to the solution file, so tests read specs and corpus from source.</summary>
    public static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hearth.slnx")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find Hearth.slnx above the test binary.");
        }
    }

    public static string SpecPath(params string[] parts) => Path.Combine([Root, "specs", .. parts]);

    public static string CorpusPath(params string[] parts) => Path.Combine([Root, "corpus", .. parts]);
}
