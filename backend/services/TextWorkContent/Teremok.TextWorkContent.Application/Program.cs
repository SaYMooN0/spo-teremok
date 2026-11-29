using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;
using Teremok.TextWorkContent.Application;
using Teremok.TextWorkContent.Application.event_handlers;
using Teremok.TextWorkContent.Database;
using Teremok.TextWorkContent.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddContentDatabase(builder.Configuration);
builder.Services.AddContentMessaging(builder.Configuration, WorkPublishedHandler.Handle);
builder.Services.AddServiceHttpClient(builder.Configuration, "CATALOG_API_URL");

var app = builder.Build();
app.UseTeremokErrors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapServiceEndpoints();
await PostgresMigrations.Start(app.Services, typeof(DatabaseRegistration).Assembly);
app.Run();
