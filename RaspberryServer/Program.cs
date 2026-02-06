using Microsoft.AspNetCore.Mvc;
using RaspberryServer;
using RaspberryServer.Options;
using RaspberryServer.Services;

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
builder.Services.AddSingleton<ICaptureService, CaptureService>();
builder.Services.AddSingleton<ICameraSettingsService, CameraSettingsService>();
builder.Services.AddSingleton<IVideoStreamService, VideoStreamService>();
builder.Services.AddSingleton<IL298NService, L298NService>();
builder.Services.AddHostedService<CaptureWarmupHostedService>();
builder.Services.AddHostedService<NgrokHostedService>();

var app = builder.Build();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseWebSockets();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/index.html"));

app.MapGet("/stream/video", (IVideoStreamService video) => new MjpegStreamResult(video));

app.MapGet("/camera/settings", (ICameraSettingsService settings) => Results.Ok(settings.GetSettings()));
app.MapPut("/camera/settings", ([FromBody] SetCameraSettingsRequest request, ICameraSettingsService cameraSettingsService) =>
{
    cameraSettingsService.SetCameraSettings(request);
    return Results.Ok(cameraSettingsService.GetSettings());
});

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
        var motorService = context.RequestServices.GetRequiredService<IL298NService>();
        await WebSocketControlHandler.HandleAsync(webSocket, logger, motorService, context.RequestAborted);
    });
});

app.Run();
