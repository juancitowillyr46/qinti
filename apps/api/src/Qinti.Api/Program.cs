using Qinti.Api.Infrastructure.Http;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiConventions();
builder.Services.AddApiDocumentation();
builder.Services.AddHealth();

WebApplication app = builder.Build();

app.UseApiConventions();
app.MapApiDocumentation();
app.MapHealth();

await app.RunAsync();
