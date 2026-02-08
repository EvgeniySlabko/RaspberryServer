using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using RaspberryServer;
using RaspberryServer.Interfaces;
using RaspberryServer.Models.Options;
using RaspberryServer.Services;
using RaspberryServer.Services.HostedServices;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddConsole();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

builder.Services.AddOpenApi();
builder.Services.Configure<CameraOptions>(builder.Configuration.GetSection(CameraOptions.SectionName));
builder.Services.Configure<CloudflareOptions>(builder.Configuration.GetSection(CloudflareOptions.SectionName));
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection(TelegramOptions.SectionName));
builder.Services.AddSingleton<ICaptureService, CaptureService>();
builder.Services.AddSingleton<ICameraSettingsService, CameraSettingsService>();
builder.Services.AddSingleton<IVideoStreamService, VideoStreamService>();
builder.Services.AddSingleton<ICameraServoService, CameraServoService>();
builder.Services.AddSingleton<IMessageHandlerService, MessageHandleService>();
builder.Services.AddSingleton<ITelegramMessageService, TelegramMessageService>();
builder.Services.AddHostedService<CaptureWarmupHostedService>();
builder.Services.AddHostedService<CameraServoHostedService>();
builder.Services.AddHostedService<CloudflareTunnelHostedService>();

var app = builder.Build();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseWebSockets();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/index.html"));

app.MapGet("/stream/video", ([FromServices] IVideoStreamService video) => new MjpegStreamResult(video));

app.MapGet("/camera/settings", ([FromServices] ICameraSettingsService cameraSettingsService) => Results.Ok(cameraSettingsService.GetSettings()));
app.MapPut("/camera/settings", ([FromBody] SetCameraSettingsRequest request, [FromServices] ICameraSettingsService cameraSettingsService) =>
{
    cameraSettingsService.SetCameraSettings(request);
    return Results.Ok(cameraSettingsService.GetSettings());
});

app.Map("/ws", async (HttpContext context, [FromServices] IMessageHandlerService handler) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    var webSocket = await context.WebSockets.AcceptWebSocketAsync();
    var buffer = ArrayPool<byte>.Shared.Rent(4096);
    try
    {
        while (webSocket.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
        {
            var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), context.RequestAborted);
            if (result.MessageType == WebSocketMessageType.Close)
                break;
            if (result.MessageType != WebSocketMessageType.Text || !result.EndOfMessage)
                continue;

            var json = Encoding.UTF8.GetString(buffer.AsSpan(0, result.Count));
            if (string.IsNullOrWhiteSpace(json))
                continue;

            await handler.HandleMessageAsync(json, context.RequestAborted);
        }
    }
    finally
    {
        ArrayPool<byte>.Shared.Return(buffer);
    }
});

app.Run();
