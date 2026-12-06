using Teremok.Catalog.Application;
using Teremok.Catalog.Application.event_handlers;
using Teremok.Catalog.Database;
using Teremok.Catalog.Messaging;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddCatalogDatabase(builder.Configuration);
builder.Services.AddCatalogMessaging(builder.Configuration, WorkContentReadyHandler.Handle);
builder.Services.AddServiceHttpClient(builder.Configuration, "AUTH_API_URL");
builder.Services.AddServiceHttpClient(builder.Configuration, "DRAFTS_API_URL");
builder.Services.AddServiceHttpClient(builder.Configuration, "RECORDINGS_API_URL");

var app = builder.Build();
app.UseTeremokErrors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapServiceEndpoints();
if (!await PostgresMigrations.Start(app.Services, typeof(DatabaseRegistration).Assembly)) {
    Environment.ExitCode = 1;
    return;
}
app.LogWhenReady();
app.Run();
