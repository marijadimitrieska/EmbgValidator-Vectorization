using EmbgValidatorVectorization.Models;
using EmbgValidatorVectorization.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmbgValidatorVectorization.Controllers
{
    [Route("ollama")]
    public class OllamaController : Controller
    {
        private readonly IOllamaService _ollamaService;
        private readonly IKnowledgeBaseService _knowledgeBaseService;
        private readonly IVectorStoreService _vectorStoreService;

        public OllamaController(IOllamaService ollamaService, IKnowledgeBaseService knowledgeBaseService, IVectorStoreService vectorStoreService)
        {
            _ollamaService = ollamaService;
            _knowledgeBaseService = knowledgeBaseService;
            _vectorStoreService = vectorStoreService;
        }
        public IActionResult Index()
        {
            ViewData["Projects"] = GetProjects();
            return View(new OllamaChat());
        }

        [HttpPost]
        public async Task<IActionResult> Chat(OllamaChat chatQuery, string projectDirectory)
        {
            ViewData["Projects"] = GetProjects();
            if (string.IsNullOrWhiteSpace(chatQuery.Question))
            {
                ModelState.AddModelError("Question", "Please enter your question");
                return View("Index",chatQuery);
            }
            try
            {
                var fullProjectPath = Path.Combine(((QdrantVectorStoreService)_vectorStoreService).ProjectsDirectory, projectDirectory);
                var chatResponse = await _knowledgeBaseService.AskProjectAsync(chatQuery.Question, fullProjectPath, topK:3);
                ViewData["ChatResponse"] = chatResponse;
            
            }
            catch (Exception ex)
            {
                ViewData["ChatResponse"] = $"Error: {ex.Message}";
                Console.WriteLine($"Controller error: {ex}");
            }
            return View("Index",chatQuery);
        }
        private List<string> GetProjects()
        {
            var root = ((QdrantVectorStoreService)_vectorStoreService).ProjectsDirectory;

            if (!Directory.Exists(root))
            {
                return new List<string>();
            }

            return Directory.GetDirectories(root)
                .Select(Path.GetFileName)
                .ToList();
        }
    }
}
