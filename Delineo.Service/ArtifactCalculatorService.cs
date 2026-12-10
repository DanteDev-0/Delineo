
using Delineo.Core.Interface;
using Delineo.Core.Model;

namespace Delineo.Service
{
    public class ArtifactCalculatorService : IArtifactCalculatorService
    {
        public CeramicProfile Calculate(IReadOnlyList<Point2D> outerPoints, ManualArtifactMeasures manual, string inventoryCode, bool isFlatBase = true)
        {
            if (outerPoints is null || outerPoints.Count == 0)
                throw new Exception("liste bos");

            double topY = outerPoints[0].Y; // agiz kismi yusekligi

            //tum noktalardan agiz kismi yukseligi cikarilinca agiz capini ortasi orjinde durur
            var outerCurve = outerPoints
                .Select(p => new Point2D(p.X, p.Y - topY))
                .ToList();

        }
    }
}
