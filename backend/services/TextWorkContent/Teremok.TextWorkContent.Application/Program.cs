using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;
using Teremok.TextWorkContent.Application;
using Teremok.TextWorkContent.Application.event_handlers;
using Teremok.TextWorkContent.Application.fragments;
using Teremok.TextWorkContent.Database;
using Teremok.TextWorkContent.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddContentDatabase(builder.Configuration);
builder.Services.AddSingleton<IFragmentCache, RedisFragmentCache>();
builder.Services.AddScoped<FragmentReader>();
builder.Services.AddContentMessaging(builder.Configuration, WorkPublishedHandler.Handle);
builder.Services.AddServiceHttpClient(builder.Configuration, "CATALOG_API_URL");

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
