using EmbgValidatorVectorization.Models;

namespace EmbgValidatorVectorization.Services
{
    public class KnowledgeBaseService : IKnowledgeBaseService
    {
        private readonly IVectorStoreService _vectorStoreService;
        private readonly IOllamaService _ollamaService;

        public KnowledgeBaseService(IVectorStoreService vectorStoreService, IOllamaService ollamaService)
        {
            _vectorStoreService = vectorStoreService;
            _ollamaService = ollamaService;
        }
        public async Task InitializeAsync()
        {
            var existingDocuments = await _vectorStoreService.GetAllDocumentsAsync();
            if(!existingDocuments.Any())
            {
                var doc = new KnowledgeDocument
                {
                    Source = "System",
                    Content = "This is the initial system document for project summarization.",
                    Embedding = await _vectorStoreService.VectorizeTextAsync("Initialize project summarization knowledge base")
                };
            }
        }
        public async Task<string> AskProjectAsync(string userQuery, string projectDirectory = null, int topK =3)
        {
            if (string.IsNullOrEmpty(projectDirectory))
            {
                await _vectorStoreService.VectorizeAllProjectsAsync();
            }
            else
            {
                await _vectorStoreService.VectorizeProjectAsync(projectDirectory);
            }

            var queryEmbedding = await _ollamaService.GetEmbeddingAsync(userQuery);

            var relevantChunks = await _vectorStoreService.SearchAsync(queryEmbedding, topK);
            var combinedContent = string.Join("\n\n", relevantChunks.Select(c => $"[{c.Source}]\n{c.Content}"));

            var systemPrompt = "You are a helpful assistant. Summarize and answer questions based only on the provided code snippets";
            var finalPrompt = $"{systemPrompt}\n\nCode Snippets:\n{combinedContent}\n\nQuestion:\n{userQuery}";

            return await _ollamaService.GetChatAsync(systemPrompt, finalPrompt);
        }       
    }
}
