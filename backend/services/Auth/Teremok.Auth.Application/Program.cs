using Microsoft.AspNetCore.Identity;
using Teremok.Auth.Core.users;
using Teremok.Auth.Database;
using Teremok.Auth.Application;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
builder.Services.AddAuthDatabase(builder.Configuration);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
// TODO: service credentials (Service policy), repositories, migrations, outbox and consumers.
// This is a reference scaffold, not a deployment-ready application.
var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapServiceEndpoints();
app.Run();
