    namespace AiAdvisor.Infrastructure.LLM;

    public sealed class LlmSettings
    {
        public string ApiKey { get; init; } = string.Empty;
        public string BaseUrl { get; init; } = "https://openrouter.ai/api/v1";
        public string ChatModel { get; init; } = "anthropic/claude-sonnet-4-5";
        public string SummaryModel { get; init; } = "anthropic/claude-haiku-4-5";
    }
