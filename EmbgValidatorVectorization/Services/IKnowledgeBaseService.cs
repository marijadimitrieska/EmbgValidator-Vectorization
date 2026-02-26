using EmbgValidatorVectorization.Models;

namespace EmbgValidatorVectorization.Services
{
    public interface IKnowledgeBaseService
    {
        Task InitializeAsync();
        Task<string> AskProjectAsync(string userQuery, string projectDirectory=null, int topK = 3);
    }
}
