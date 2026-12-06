using Teremok.DraftRecordings.Application;
using Teremok.DraftRecordings.Application.event_handlers;
using Teremok.DraftRecordings.Database;
using Teremok.DraftRecordings.Messaging;
using Teremok.DraftRecordings.Rendering;
using Teremok.DraftRecordings.Storage;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddServiceHttpClient(builder.Configuration, ContentClient.Service);
builder.Services.AddScoped<ContentClient>();
builder.Services.AddDraftDatabase(builder.Configuration);
builder.Services.AddDraftMessaging(builder.Configuration, RolePublishedHandler.Handle);
builder.Services.AddDraftStorage(builder.Configuration);
builder.Services.AddTakeAudio(builder.Configuration);

var app = builder.Build();
if (!await PostgresMigrations.Start(app.Services, typeof(DatabaseRegistration).Assembly)) {
    Environment.ExitCode = 1;
    return;
}
app.UseTeremokErrors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapGet("/health", () => Results.Ok());
app.MapServiceEndpoints();
app.LogWhenReady();
app.Run();
