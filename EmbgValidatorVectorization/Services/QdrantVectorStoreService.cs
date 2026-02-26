using EmbgValidatorVectorization.Models;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.Qdrant;
using Qdrant.Client;

namespace EmbgValidatorVectorization.Services
{
    public class QdrantVectorStoreService : IVectorStoreService
    {
        private readonly IVectorStoreRecordCollection<Guid, EmbgChunkVector> _collection;
        private readonly QdrantClient _qdrantClient;
        private readonly string _collectionName = "projects_base";
        private readonly IOllamaService _ollamaService;
        private const int EmbeddingSize = 768;

        private readonly string _projectDirectory;
        public QdrantVectorStoreService(IOllamaService ollamaService, IConfiguration configuration)
        {
            _ollamaService = ollamaService;
            _projectDirectory = configuration["Qdrant:ProjectsDirectory"] ?? Path.Combine(Directory.GetCurrentDirectory(), "projectsDirectory");
            var host = configuration["Qdrant:Host"] ?? "localhost";
            var grpcPort = int.TryParse(configuration["Qdrant:GrpcPort"], out var port) ? port : 6334;

            if (!Directory.Exists(_projectDirectory))
            {
                Directory.CreateDirectory(_projectDirectory);
            }

            _qdrantClient = new QdrantClient(host, grpcPort);
            var vectorStore = new QdrantVectorStore(_qdrantClient);

            _collection = vectorStore.GetCollection<Guid, EmbgChunkVector>(_collectionName);

            _collection.CreateCollectionIfNotExistsAsync().Wait();
        }
        public string ProjectsDirectory => _projectDirectory;

        public async Task VectorizeAllProjectsAsync()
        {
            if (!Directory.Exists(_projectDirectory))
            {
                throw new DirectoryNotFoundException(_projectDirectory);
            }

            var projectDirs = Directory.GetDirectories(_projectDirectory);

            foreach (var projectDir in projectDirs)
            {
                await VectorizeProjectIfNeededAsync(projectDir);
                Console.WriteLine($"Vectorized object: {projectDir}");
            }
        }

        public async Task VectorizeAllCodeFilesAsync()
        {
            var projectDirs = Directory.GetDirectories(_projectDirectory);

            foreach (var projectDir in projectDirs)
            {
                await VectorizeProjectIfNeededAsync(projectDir);
                Console.WriteLine($"Vectorized project: {Path.GetFileName(projectDir)}");
            }
        }

        public async Task VectorizeProjectAsync(string projectDirectory)
        {
            await VectorizeProjectIfNeededAsync(projectDirectory);
        }

        public async Task AddAsync(KnowledgeDocument document)
        {
            if(document.Embedding == null || document.Embedding.Length != EmbeddingSize)
            {      
                return;
            }
            var vector = new EmbgChunkVector
            {
                Id = Guid.NewGuid(),
                Source = document.Source,
                Content = document.Content,
                LastModifiedTicks = document.LastModified.Ticks,
                Vector = new ReadOnlyMemory<float>(document.Embedding)
            };
            await _collection.UpsertAsync(vector);           
        }

        public async Task<List<KnowledgeDocument>> GetAllDocumentsAsync()
        {
            var dummyVector = new ReadOnlyMemory<float>(new float[EmbeddingSize]);

            var searchResults = _collection.SearchEmbeddingAsync(
                dummyVector,
                top: 10000,
                options: new VectorSearchOptions<EmbgChunkVector>
                {
                    VectorProperty = x => x.Vector,
                    IncludeVectors = true
                });

            var allDocuments = new List<KnowledgeDocument>();
            await foreach (var result in searchResults)
            {
                allDocuments.Add(new KnowledgeDocument
                {
                    Source = result.Record.Source,
                    Content = result.Record.Content,
                    Embedding = result.Record.Vector.ToArray(),
                    LastModified = result.Record.LastModifiedTicks != 0
                    ? new DateTime(result.Record.LastModifiedTicks)
                    : DateTime.MinValue
                });
            }
            return allDocuments;    
        }

        public async Task<List<KnowledgeDocument>> SearchAsync(float[] queryEmbedding, int topK = 3)
        {
            if(queryEmbedding == null || queryEmbedding.Length != EmbeddingSize)
            {
                return new List<KnowledgeDocument>();
            }
            var queryVector = new ReadOnlyMemory<float>(queryEmbedding);

            var searchResults = _collection.SearchEmbeddingAsync(
                queryVector,
                topK,
                options: new VectorSearchOptions<EmbgChunkVector>
                {
                    VectorProperty = x => x.Vector,
                    IncludeVectors = true
                });

            var documents = new List<KnowledgeDocument>();

            await foreach (var result in searchResults)
            {
                documents.Add(new KnowledgeDocument
                {
                    Source = result.Record.Source,
                    Content = result.Record.Content,
                    Embedding = result.Record.Vector.ToArray(),
                    LastModified = result.Record.LastModifiedTicks != 0
                    ? new DateTime(result.Record.LastModifiedTicks)
                    : DateTime.MinValue
                });                    
            }
            return documents;
        }
     
        public async Task<float[]> VectorizeTextAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Text cannot be empty");

            }

            return await _ollamaService.GetEmbeddingAsync(text);
        }
        private async Task VectorizeProjectIfNeededAsync(string projectDirectory)
        {
            if (!Directory.Exists(projectDirectory))
                throw new DirectoryNotFoundException(projectDirectory);

            var codeFiles = Directory.GetFiles(projectDirectory, "*.cs", SearchOption.AllDirectories);

            foreach (var file in codeFiles)
            {
                if (file.Contains("\\bin\\") || file.Contains("\\obj\\"))
                    continue;

                var lastWrite = File.GetLastWriteTimeUtc(file);

                var allDocuments = await GetAllDocumentsAsync();
                var existingDocs = allDocuments
                    .Where(d => d.Source.StartsWith(Path.GetFileName(file)))
                    .ToList();

                if(existingDocs.Any() && existingDocs.All(d=>d.LastModified == lastWrite))
                {
                    continue;
                }
                var content = await File.ReadAllTextAsync(file);
                var chunks = ChunkText(content, 500);

                for (int i = 0; i < chunks.Count; i++)
                {
                    var embedding = await _ollamaService.GetEmbeddingAsync(chunks[i]);
                    if (embedding == null || embedding.Length != EmbeddingSize)
                        continue;

                    var document = new KnowledgeDocument
                    {
                        Source = $"{Path.GetFileName(file)} - Chunk {i + 1}",
                        Content = chunks[i],
                        LastModified = lastWrite,
                        Embedding = embedding
                    };

                    await AddAsync(document);
                }
            }
        }
        private List<string> ChunkText(string text, int maxChunkSize = 500)
        {
            var chunks = new List<string>();
            var lines = text.Split("\n");
            var currentChunk = "";

            foreach (var line in lines)
            {
                if (currentChunk.Length + line.Length > maxChunkSize && currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.Trim());
                    currentChunk = "";
                }

                currentChunk += line + "\n";
            }

            if (!string.IsNullOrWhiteSpace(currentChunk))
                chunks.Add(currentChunk.Trim());

            return chunks;
        }

    }
}
