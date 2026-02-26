namespace EmbgValidatorVectorization.Services
{
    public class StartupVectorizationService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;

        public StartupVectorizationService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();

            var knowledgeBaseService = scope.ServiceProvider.GetRequiredService<IKnowledgeBaseService>();
            await knowledgeBaseService.InitializeAsync();


            var vectorService= scope.ServiceProvider.GetRequiredService<IVectorStoreService>();
            await vectorService.VectorizeAllCodeFilesAsync();
            Console.WriteLine("Initial vectorization completed");

        }
        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
