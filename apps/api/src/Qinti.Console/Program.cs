using System.Net;
using System.Text;
using Qinti.ConsoleClient;

const string Sofia = "+573000000101";

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var url = new Uri(Environment.GetEnvironmentVariable("QINTI_API_URL") ?? "http://localhost:5070");
using var simulator = new SimulatorClient(url);

IReadOnlyList<TestChannel> channels;
try
{
    channels = await simulator.ListChannelsAsync();
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine($"La API en {url} no tiene el simulador: solo existe en el entorno Development.");
    return 1;
}
catch (HttpRequestException)
{
    Console.WriteLine($"No se pudo conectar con la API en {url}. Enciéndala con: dotnet run --project apps/api/src/Qinti.Api");
    return 1;
}
catch (TaskCanceledException)
{
    Console.WriteLine($"La API en {url} no respondió en {SimulatorClient.RequestTimeout.TotalSeconds} segundos.");
    return 1;
}

if (channels.Count == 0)
{
    Console.WriteLine("No hay negocios de prueba. Cárguelos con: corepack pnpm db:reset");
    return 1;
}

if (args is ["evals", ..])
{
    if (args is not ["evals", string model])
    {
        Console.WriteLine("Escriba el modelo que usa la API, por ejemplo: dotnet run --project apps/api/src/Qinti.Console -- evals qwen3.5:4b");
        return 1;
    }

    return await Evaluation.RunAsync(simulator, channels, model, url);
}

TestChannel channel = channels[0];
string phone = Sofia;
await using var replies = new Replies(simulator);

Console.WriteLine($"Consola de Qinti, conectada a {url}. Escriba un mensaje y pulse Enter.");
Console.WriteLine(
    "Comandos: /numero +57... (escribir como otro número), /negocio (ver y cambiar de negocio), /boton 1 (tocar un botón), "
    + "/imagen ruta (enviar una foto, como la captura de un pago), /salir.");
PrintWhoWrites();
await replies.ListenToAsync(channel.ChannelId, phone);

while (Console.ReadLine() is { } line)
{
    switch (line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        case []:
            break;
        case ["/salir"]:
            return 0;
        case ["/numero", string number] when IsInternationalNumber(number):
            phone = number;
            PrintWhoWrites();
            await replies.ListenToAsync(channel.ChannelId, phone);
            break;
        case ["/numero", ..]:
            Console.WriteLine("Escriba el número con el indicativo del país, por ejemplo: /numero +573000000011");
            break;
        case ["/negocio", string position] when int.TryParse(position, out int index) && index >= 1 && index <= channels.Count:
            channel = channels[index - 1];
            PrintWhoWrites();
            await replies.ListenToAsync(channel.ChannelId, phone);
            break;
        case ["/negocio", ..]:
            PrintChannels();
            break;
        case ["/boton", string position] when int.TryParse(position, out int index) && replies.Button(index) is { } button:
            await SendAsync(simulator.TapAsync(channel.ChannelId, phone, button));
            break;
        case ["/boton", ..]:
            Console.WriteLine(replies.Button(1) is null ? "Qinti no le ha enviado botones." : "Escriba el número del botón, por ejemplo: /boton 1");
            break;
        case ["/imagen", string path] when File.Exists(path.Trim('"')):
            await SendAsync(simulator.SendImageAsync(channel.ChannelId, phone, await File.ReadAllBytesAsync(path.Trim('"'))));
            break;
        case ["/imagen", ..]:
            Console.WriteLine("Escriba la ruta de una foto JPEG o PNG que exista, por ejemplo: /imagen C:\\fotos\\captura.png");
            break;
        case [string command, ..] when command.StartsWith('/'):
            Console.WriteLine("Comandos: /numero +57..., /negocio, /negocio 2, /boton 1, /imagen ruta, /salir.");
            break;
        default:
            await SendAsync(simulator.SendTextAsync(channel.ChannelId, phone, line.Trim()));
            break;
    }
}

return 0;

static async Task SendAsync(Task<SendOutcome> sending)
{
    if ((await sending).Objection is { } objection)
    {
        Console.WriteLine($"(No se envió: {objection})");
    }
}

void PrintWhoWrites()
{
    TestMember? member = channel.Members.FirstOrDefault(m => m.Phone == phone);
    string who = member is null ? "un cliente" : $"{member.Name}, con rol de {RolesOf(member)}";
    Console.WriteLine($"Negocio: {channel.BusinessName} ({channel.DisplayPhone}). Usted escribe como {phone}: {who}.");
}

void PrintChannels()
{
    for (int i = 0; i < channels.Count; i++)
    {
        TestChannel c = channels[i];
        string members = string.Join("; ", c.Members.Select(m => $"{m.Name} {m.Phone} ({RolesOf(m)})"));
        Console.WriteLine($"{i + 1}. {c.BusinessName} ({c.DisplayPhone}). Miembros: {members}.");
    }

    Console.WriteLine("Para cambiar de negocio: /negocio 2. Cualquier otro número escribe como cliente.");
}

static string RolesOf(TestMember member)
{
    string[] roles = [.. member.Roles.Select(RoleName)];
    return roles.Length == 1 ? roles[0] : $"{string.Join(", ", roles[..^1])} y {roles[^1]}";
}

static bool IsInternationalNumber(string number) => number is ['+', _, ..] && number[1..].All(char.IsAsciiDigit);

static string RoleName(string role) => role switch
{
    "OWNER" => "dueño",
    "ADMIN" => "administrador",
    "CASHIER" => "caja",
    "COURIER" => "domiciliario",
    _ => role,
};
