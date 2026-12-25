using System.Text;

const int TimeoutSeconds = 10;

Console.OutputEncoding = Encoding.UTF8;

var url = new Uri(Environment.GetEnvironmentVariable("QINTI_API_URL") ?? "http://localhost:5070");
using var http = new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromSeconds(TimeoutSeconds) };

try
{
    using HttpResponseMessage response = await http.GetAsync(new Uri("health", UriKind.Relative));
    Console.WriteLine(response.IsSuccessStatusCode
        ? $"La API responde en {url}."
        : $"La API en {url} respondió {(int)response.StatusCode}.");
    return response.IsSuccessStatusCode ? 0 : 1;
}
catch (HttpRequestException)
{
    Console.WriteLine($"No se pudo conectar con la API en {url}. Enciéndala con: dotnet run --project apps/api/src/Qinti.Api");
    return 1;
}
catch (TaskCanceledException)
{
    Console.WriteLine($"La API en {url} no respondió en {TimeoutSeconds} segundos.");
    return 1;
}
