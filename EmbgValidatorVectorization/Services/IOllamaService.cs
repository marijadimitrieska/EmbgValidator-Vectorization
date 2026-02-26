namespace EmbgValidatorVectorization.Services
{
    public interface IOllamaService
    {
        Task<string> GenerateAsync(string prompt);
        Task<float[]> GetEmbeddingAsync(string inputText);
        Task<string> GetChatAsync(string systemPrompt, string userQuery);
    }
}
