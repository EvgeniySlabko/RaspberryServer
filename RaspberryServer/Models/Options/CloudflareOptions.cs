namespace RaspberryServer.Models.Options;

public class CloudflareOptions
{
    public const string SectionName = "Cloudflare";
    public bool Enabled { get; init; }
    public string Path { get; init; } = "/usr/local/bin/cloudflared";
    public int Port { get; init; } = 5028;
}
