using Microsoft.Extensions.AI;
using System.Text.Json.Serialization;

namespace EmbgValidatorVectorization.Models
{
    public class OllamaChatResponse
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; set; }
        [JsonPropertyName("done")]
        public bool Done { get; set; }
        [JsonPropertyName("created_at")]
        public string? CreatedAt { get; set; }

        public class ChatMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = string.Empty;

            [JsonPropertyName("content")]
            public string Content { get; set; } = string.Empty;
        }
    }
}
