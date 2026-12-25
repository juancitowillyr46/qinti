namespace Qinti.Integration.Tests;

internal static class RepoPaths
{
    public static string Api(params string[] parts) => Path.Combine([FolderWith("Qinti.slnx"), .. parts]);

    public static string Repository(params string[] parts) => Path.Combine([FolderWith("global.json"), .. parts]);

    private static string FolderWith(string marker)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, marker)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException($"{marker} not found above {AppContext.BaseDirectory}.");
    }
}
