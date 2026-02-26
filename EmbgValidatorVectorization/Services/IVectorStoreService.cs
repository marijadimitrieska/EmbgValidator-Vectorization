using EmbgValidatorVectorization.Models;

namespace EmbgValidatorVectorization.Services
{
    public interface IVectorStoreService
    {
        Task VectorizeAllCodeFilesAsync();
        Task<float[]> VectorizeTextAsync(string text);
        Task VectorizeProjectAsync(string projectDirectory);
        Task VectorizeAllProjectsAsync();
        Task AddAsync(KnowledgeDocument document);
        Task<List<KnowledgeDocument>> GetAllDocumentsAsync();
        Task<List<KnowledgeDocument>> SearchAsync(float[] queryEmbedding, int topK = 3);
    }
}
