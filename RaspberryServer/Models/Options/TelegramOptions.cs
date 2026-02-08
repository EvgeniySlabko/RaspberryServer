namespace RaspberryServer.Models.Options;

public class TelegramOptions
{
    public const string SectionName = "Telegram";
    public bool Enabled { get; init; }
    public string BotToken { get; init; } = "";
    public string ChatId { get; init; } = "";
}
