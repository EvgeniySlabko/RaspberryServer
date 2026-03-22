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
builder.Services.Configure<VehicleControlOptions>(builder.Configuration.GetSection(VehicleControlOptions.SectionName));
builder.Services.AddSingleton<ICaptureService, CaptureService>();
builder.Services.AddSingleton<ICameraSettingsService, CameraSettingsService>();
builder.Services.AddSingleton<IVideoStreamService, VideoStreamService>();
builder.Services.AddSingleton<IVehicleControlService, VehicleControlService>();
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

app.Map("/stream/video/ws", async (HttpContext context, [FromServices] IVideoStreamService video) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    var webSocket = await context.WebSockets.AcceptWebSocketAsync();
    await video.StreamWebSocketAsync(webSocket, context.RequestAborted);
});

app.MapGet("/camera/settings", ([FromServices] ICameraSettingsService cameraSettingsService) => Results.Ok(cameraSettingsService.GetSettings()));
app.MapPut("/camera/settings", ([FromBody] SetCameraSettingsRequest request, [FromServices] ICameraSettingsService cameraSettingsService) =>
{
    cameraSettingsService.SetCameraSettings(request);
    return Results.Ok(cameraSettingsService.GetSettings());
});

app.MapGet("/system/health", async () =>
{
    var throttled = await ReadCommandOutput("vcgencmd", "get_throttled");
    var temp = await ReadCommandOutput("vcgencmd", "measure_temp");
    var uptime = await ReadFileOrDefault("/proc/uptime");
    var undervoltage = await ReadDmesgUndervoltageCount();

    return Results.Ok(new
    {
        throttled = throttled.Trim(),
        temperature = temp.Trim(),
        uptimeSeconds = double.TryParse(uptime.Split(' ')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : 0,
        undervoltageCount = undervoltage,
    });

    static async Task<string> ReadCommandOutput(string cmd, string args)
    {
        try
        {
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(cmd, args)
                { RedirectStandardOutput = true, UseShellExecute = false });
            return p != null ? await p.StandardOutput.ReadToEndAsync() : "";
        }
        catch { return ""; }
    }

    static async Task<string> ReadFileOrDefault(string path)
    {
        try { return await File.ReadAllTextAsync(path); }
        catch { return ""; }
    }

    static async Task<int> ReadDmesgUndervoltageCount()
    {
        try
        {
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("dmesg")
                { RedirectStandardOutput = true, UseShellExecute = false });
            if (p == null) return 0;
            var output = await p.StandardOutput.ReadToEndAsync();
            return output.Split('\n').Count(l => l.Contains("Under-voltage", StringComparison.OrdinalIgnoreCase));
        }
        catch { return -1; }
    }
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
