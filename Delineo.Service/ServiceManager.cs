
using Delineo.Core.Interface;

namespace Delineo.Service
{
    public sealed class ServiceManager(Lazy<IProfileExtractor> profileExtractor, Lazy<IArtifactCalculatorService> artifactCalculator,
        Lazy<ISvgGenerator> svgGenerator) : IServiceManager
    {
        private readonly Lazy<IProfileExtractor> _profileExtractor = profileExtractor;
        private readonly Lazy<IArtifactCalculatorService> _artifactCalculator = artifactCalculator;
        private readonly Lazy<ISvgGenerator> _svgGenerator = svgGenerator;

        public IProfileExtractor ProfileExtractor => _profileExtractor.Value;
        public IArtifactCalculatorService ArtifactCalculator => _artifactCalculator.Value;
        public ISvgGenerator SvgGenerator => _svgGenerator.Value;
    }
}
