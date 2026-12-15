namespace Delineo.Core.Interface
{
    public interface IServiceManager
    {
        IProfileExtractor ProfileExtractor { get; }
        IArtifactCalculatorService ArtifactCalculator { get; }
        ISvgGenerator SvgGenerator { get; }
    }
}
