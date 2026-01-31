using Microsoft.AspNetCore.Http;
using RaspberryServer.Services;

namespace RaspberryServer;

public class MjpegStreamResult(IVideoStreamService video) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
        httpContext.Response.Headers.CacheControl = "no-store, no-cache";
        await video.StreamMjpegAsync(httpContext.Response.Body, httpContext.RequestAborted);
    }
}
