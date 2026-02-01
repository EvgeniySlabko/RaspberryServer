using RaspberryServer;
using RaspberryServer.Services;

var builder = WebApplication.CreateBuilder(args);


builder.Logging.AddConsole();

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ICaptureService, CaptureService>();
builder.Services.AddSingleton<IVideoStreamService, VideoStreamService>();
builder.Services.AddHostedService<CaptureWarmupHostedService>();
if (builder.Configuration.GetValue("Ngrok:Enabled", true))
    builder.Services.AddHostedService<NgrokHostedService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseWebSockets();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/index.html"));

app.MapGet("/stream/video", (IVideoStreamService video) => new MjpegStreamResult(video));

app.Map("/ws", (IApplicationBuilder branch) =>
{
    branch.Run(async (HttpContext context) =>
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("WebSocket");
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        logger.LogInformation("WebSocket connection accepted");
        await WebSocketControlHandler.HandleAsync(webSocket, logger, context.RequestAborted);
    });
});

app.Run();
