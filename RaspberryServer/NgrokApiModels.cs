using System.Text.Json.Serialization;

namespace RaspberryServer;

public sealed class NgrokTunnelsResponse
{
    [JsonPropertyName("tunnels")]
    public NgrokTunnel[] Tunnels { get; init; } = [];

    [JsonPropertyName("uri")]
    public string? Uri { get; init; }
}

public sealed class NgrokTunnel
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("ID")]
    public string? Id { get; init; }

    [JsonPropertyName("uri")]
    public string? Uri { get; init; }

    [JsonPropertyName("public_url")]
    public string? PublicUrl { get; init; }

    [JsonPropertyName("proto")]
    public string? Proto { get; init; }

    [JsonPropertyName("config")]
    public NgrokTunnelConfig? Config { get; init; }

    [JsonPropertyName("metrics")]
    public NgrokTunnelMetrics? Metrics { get; init; }
}

public sealed class NgrokTunnelConfig
{
    [JsonPropertyName("addr")]
    public string? Addr { get; init; }

    [JsonPropertyName("inspect")]
    public bool Inspect { get; init; }
}

public sealed class NgrokTunnelMetrics
{
    [JsonPropertyName("conns")]
    public NgrokMetricSummary? Conns { get; init; }

    [JsonPropertyName("http")]
    public NgrokMetricSummary? Http { get; init; }
}

public sealed class NgrokMetricSummary
{
    [JsonPropertyName("count")]
    public long Count { get; init; }

    [JsonPropertyName("gauge")]
    public double Gauge { get; init; }

    [JsonPropertyName("rate1")]
    public double Rate1 { get; init; }

    [JsonPropertyName("rate5")]
    public double Rate5 { get; init; }

    [JsonPropertyName("rate15")]
    public double Rate15 { get; init; }

    [JsonPropertyName("p50")]
    public double P50 { get; init; }

    [JsonPropertyName("p90")]
    public double P90 { get; init; }

    [JsonPropertyName("p95")]
    public double P95 { get; init; }

    [JsonPropertyName("p99")]
    public double P99 { get; init; }
}
