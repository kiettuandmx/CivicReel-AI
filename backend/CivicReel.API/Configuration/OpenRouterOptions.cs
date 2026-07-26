namespace CivicReel.API.Configuration;

public sealed class OpenRouterOptions
{
    public const string SectionName = "OpenRouter";

    public string BaseUrl { get; init; } = "https://openrouter.ai/api/v1";
    public string Model { get; init; } = "openai/gpt-oss-120b";
    public int TimeoutSeconds { get; init; } = 120;
    public string ApiKey { get; init; } = string.Empty;
}
