using System.Text.Json;
using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Infrastructure.Http;

// Enums travel in JSON with the same UPPER_SNAKE codes they are saved with.
internal sealed class UpperSnakeNamingPolicy : JsonNamingPolicy
{
    public override string ConvertName(string name) => UpperSnake.ToCode(name);
}
