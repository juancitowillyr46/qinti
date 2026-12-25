using Qinti.Api.Agent;
using Qinti.Api.Features;
using Qinti.Api.Infrastructure.Channels;
using Qinti.Api.Infrastructure.Database;
using Qinti.Api.Infrastructure.Http;
using Qinti.Api.Infrastructure.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiConventions();
builder.Services.AddApiDocumentation();
builder.Services.AddHealth();
builder.Services.AddDatabase();
builder.Services.AddChannels();
builder.Services.AddModels();
builder.Services.AddAgent();
builder.Services.AddFeatures();

WebApplication app = builder.Build();

app.UseApiConventions();
app.MapApiDocumentation();
app.MapHealth();
app.MapFeatures();

await app.RunAsync();
