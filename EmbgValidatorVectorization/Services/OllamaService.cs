using EmbgValidatorVectorization.Models;
using System.Text;
using System.Text.Json;
using OllamaSharp.Models.Chat;

namespace EmbgValidatorVectorization.Services
{
    public class OllamaService : IOllamaService
    {
        private readonly HttpClient _httpClient;
        private readonly string _languageModel;
        private readonly string _embeddingModel;
        private readonly string _baseUrl;

        public OllamaService(IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OllamaClient");
            _baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
            _languageModel = configuration["Ollama:LanguageModel"];
            _embeddingModel = configuration["Ollama:EmbeddingModel"];
        }

        public async Task<string> GenerateAsync(string prompt)
        {
            var request = new
            {
                model = _languageModel,
                prompt = prompt,
                stream = false
            };

            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/generate", content);

            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<OllamaResponse>(json)?.response;
        }

        public async Task<string> GetChatAsync(string systemPrompt, string userQuery)
        {
            var request = new 
            {
                model = _languageModel,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt},
                    new { role = "user", content = userQuery}
                },
                stream = false
            };

            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync($"{_baseUrl}/api/chat", content);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var chatResponse = JsonSerializer.Deserialize<OllamaChatResponse>(json);

                return chatResponse?.Message?.Content ?? "Нема одговор од моделот.";
            }
            catch (Exception ex)
            {
                return $"OLLAMA ERROR: {ex.Message}";
            }
        }

        public async Task<float[]> GetEmbeddingAsync(string inputText)
        {
            var request = new
            {
                model = _embeddingModel,
                prompt = inputText
            };

            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/embeddings", content);

            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();

            return JsonSerializer.Deserialize<EmbeddingResponse>(json)?.Embedding;

        }
    }
}
