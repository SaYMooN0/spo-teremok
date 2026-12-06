using Teremok.Recordings.Application;
using Teremok.Recordings.Application.endpoints.renders;
using Teremok.Recordings.Application.event_handlers;
using Teremok.Recordings.Database;
using Teremok.Recordings.Messaging;
using Teremok.Recordings.Storage;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddServiceHttpClient(builder.Configuration, CreateRenderEndpoint.ContentClient);
builder.Services.AddRecordingsDatabase(builder.Configuration);
builder.Services.AddRecordingStorage(builder.Configuration);
builder.Services.AddScoped<RolePublicationRequestedHandler>();
builder.Services.AddScoped<UserDisplayNameChangedHandler>();
builder.Services.AddRecordingsMessaging(builder.Configuration, (services, message, ct) => message.Type switch {
    "RolePublicationRequested" => services.GetRequiredService<RolePublicationRequestedHandler>().Handle(message, ct),
    "UserDisplayNameChanged" => services.GetRequiredService<UserDisplayNameChangedHandler>().Handle(message, ct),
    _ => Task.CompletedTask
});

var app = builder.Build();
if (!await PostgresMigrations.Start(app.Services, typeof(DatabaseRegistration).Assembly)) {
    Environment.ExitCode = 1;
    return;
}
app.UseTeremokErrors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapServiceEndpoints();
app.LogWhenReady();
app.Run();
