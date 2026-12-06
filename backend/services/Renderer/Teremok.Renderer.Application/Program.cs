using Teremok.Renderer.Application;
using Teremok.Renderer.Application.event_handlers;
using Teremok.Renderer.Messaging;
using Teremok.Renderer.Rendering;
using Teremok.SharedApi.auth;
using Teremok.SharedApi.logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddServiceConsole();
builder.Services.AddServiceHttpClient(builder.Configuration, RecordingsClient.Name);
builder.Services.AddAudioRendering(builder.Configuration);
builder.Services.AddSingleton<RecordingsClient>();
builder.Services.AddSingleton<RenderWakeup>();
builder.Services.AddSingleton<RenderRequestedHandler>();
builder.Services.AddRendererMessaging(builder.Configuration, (services, message, _) =>
    services.GetRequiredService<RenderRequestedHandler>().Handle(message));
builder.Services.AddHostedService<RenderWorker>();
var app = builder.Build();
app.LogWhenReady();
app.Run();
