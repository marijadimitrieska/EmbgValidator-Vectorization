namespace EmbgValidatorVectorization.Models
{
    public class KnowledgeDocument
    {
        public string Source { get; set; } = string.Empty;
        public string Content {  get; set; } = string.Empty;
        public float[] Embedding { get; set; } = Array.Empty<float>();

        public DateTime LastModified { get; set; } = DateTime.MinValue;
    }
}
