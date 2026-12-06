using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Application;
using Teremok.Auth.Application.mail;
using Teremok.Auth.Application.security;
using Teremok.Auth.Core.users;
using Teremok.Auth.Database;
using Teremok.Auth.Messaging;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;
using Teremok.SharedApi.errors;
using Teremok.SharedDatabase;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddAuthDatabase(builder.Configuration);
builder.Services.AddAuthMessaging(builder.Configuration);
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<AuthTokens>();
builder.Services.AddSingleton(SmtpSettings.Read(builder.Configuration));
builder.Services.AddHostedService<SmtpDelivery>();
AuthRateLimits.Register(builder.Services, builder.Configuration);

var app = builder.Build();
if (!await PostgresMigrations.Start(app.Services, typeof(DatabaseRegistration).Assembly)) {
    Environment.ExitCode = 1;
    return;
}
await BootstrapAdmin.Start(app);
app.UseTeremokErrors();
app.Use(async (http, next) => {
    if (http.Request.Path.StartsWithSegments("/api/v1/auth")) {
        http.Response.Headers.CacheControl = "no-store";
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) {
            limit.MaxRequestBodySize = 16 * 1024;
        }
    }
    await next(http);
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapGet("/health", () => Results.Ok());
app.MapServiceEndpoints();
app.LogWhenReady();
app.Run();
