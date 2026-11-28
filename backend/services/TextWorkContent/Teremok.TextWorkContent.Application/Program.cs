using Teremok.TextWorkContent.Application;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.errors;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddTeremokAuthentication(builder.Configuration);
// TODO: service credentials (Service policy), repositories, migrations, outbox and consumers.
// This is a reference scaffold, not a deployment-ready application.
var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
app.MapServiceEndpoints();
app.Run();
