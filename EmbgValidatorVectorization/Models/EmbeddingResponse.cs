using System.Text.Json.Serialization;

namespace EmbgValidatorVectorization.Models
{
    public class EmbeddingResponse
    {
        [JsonPropertyName("embedding")]
        public float[] Embedding { get; set; } = Array.Empty<float>();
    }
}
