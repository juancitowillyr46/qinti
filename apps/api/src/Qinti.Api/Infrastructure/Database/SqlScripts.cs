namespace Qinti.Api.Infrastructure.Database;

internal static class SqlScripts
{
    public static string Read(string path)
    {
        string resource = "database." + path.Replace('/', '.');
        using Stream stream = typeof(SqlScripts).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"database/{path} is not embedded in the API.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
