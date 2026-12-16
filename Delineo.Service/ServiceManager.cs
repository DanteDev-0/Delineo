
using Delineo.Core.Interface;

namespace Delineo.Service
{
    public sealed class ServiceManager(Lazy<IArtifactService> artifactService) : IServiceManager
    {
        private readonly Lazy<IArtifactService> _artifactService = artifactService;
        public IArtifactService ArtifactService => _artifactService.Value;
    }
}
