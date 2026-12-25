using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Http;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiConventions();
builder.Services.AddApiDocumentation();
builder.Services.AddHealth();
builder.Services.AddDatabase();

WebApplication app = builder.Build();

app.UseApiConventions();
app.MapApiDocumentation();
app.MapHealth();

await app.RunAsync();
