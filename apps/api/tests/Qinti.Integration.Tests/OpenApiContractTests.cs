using Microsoft.AspNetCore.Mvc.Testing;

namespace Qinti.Integration.Tests;

public sealed class OpenApiContractTests
{
    private const string UpdateVariable = "UPDATE_OPENAPI";

    [Fact]
    public async Task The_saved_contract_matches_the_document_generated_from_the_code()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using HttpClient client = factory.CreateClient();
        string generated = Normalize(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)));
        string path = ContractPath();

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            await File.WriteAllTextAsync(path, generated);
            return;
        }

        string saved = File.Exists(path) ? Normalize(await File.ReadAllTextAsync(path)) : string.Empty;
        Assert.True(
            saved == generated,
            $"The OpenAPI contract changed: run `{UpdateVariable}=1 dotnet test apps/api/Qinti.slnx --filter OpenApiContract` and commit apps/api/openapi/v1.json.");
    }

    private static string Normalize(string json) => json.ReplaceLineEndings("\n").TrimEnd() + "\n";

    private static string ContractPath()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Qinti.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("Qinti.slnx not found."), "openapi", "v1.json");
    }
}
