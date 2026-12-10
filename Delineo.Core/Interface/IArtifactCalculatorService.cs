using Delineo.Core.Model;

namespace Delineo.Core.Interface
{
    public interface IArtifactCalculatorService
    {
        public CeramicProfile Calculate(IReadOnlyList<Point2D> outerPoints, ManualArtifactMeasures manual, string inventoryCode, bool isFlatBase = true);
    }
}
