using RaspberryServer;
using RaspberryServer.Services;

var builder = WebApplication.CreateBuilder(args);

var port = builder.Configuration.GetValue("Ngrok:LocalPort", 5028);
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
    builder.WebHost.UseUrls($"http://*:{port}");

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
builder.Services.AddSingleton<ICaptureService, CaptureService>();
builder.Services.AddSingleton<ICameraSettingsService, CameraSettingsService>();
builder.Services.AddSingleton<IVideoStreamService, VideoStreamService>();
builder.Services.AddHostedService<CaptureWarmupHostedService>();
if (builder.Configuration.GetValue("Ngrok:Enabled", true))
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
app.MapPut("/camera/settings", async (HttpContext context, ICameraSettingsService settings) =>
{
    var body = await context.Request.ReadFromJsonAsync<CameraSettingsRequest>(context.RequestAborted);
    if (body == null)
        return Results.BadRequest();
    var quality = Math.Clamp(body.Quality, 1, 100);
    settings.SetQuality(quality);
    return Results.Ok(settings.GetSettings());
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
        await WebSocketControlHandler.HandleAsync(webSocket, logger, context.RequestAborted);
    });
});

app.Run();
