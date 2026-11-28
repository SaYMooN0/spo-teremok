using Teremok.Renderer.Application;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<RenderWorker>();
builder.Build().Run();
