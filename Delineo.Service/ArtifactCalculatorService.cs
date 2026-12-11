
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

            if (isFlatBase)
            {
                var startIndex = (int)(outerCurve.Count * 0.8);

                for (int i = startIndex; i < outerCurve.Count - 10; i++)
                {
                    var deltaX = outerCurve[i].X - outerCurve[i + 10].X; // X ekseninde tabana gidildikce fark (delta)
                    var deltaY = outerCurve[i + 10].Y - outerCurve[i].Y; // Y ekseninde tabana gidildikce fark (delta)

                    if(deltaY > 0 && deltaX / deltaY > 0.6) // kivrim noktasi 90 dereceden ne kadar sapmistir orani (ilerde degisebilir)
                    {
                        outerCurve = outerCurve.GetRange(0, i + 1);
                        break;
                    }
                }
                
            }
            CalculatedArtifactMeasures measures = new()
            {
                OuterHeightMm = outerCurve.Last().Y, // dis yukseklik
                RimDiameterMm = outerCurve.First().X * 2, // agiz capi
                BaseDiameterMm = outerCurve.Last().X * 2, // taban capi
                MaxBellyDiameterMm = outerCurve.Max(p => p.X) * 2 // en buyuk kivrim noktasi
            };

            var isEstimated = manual.BellyThicknessMm is null; 
            var bellyThickness = manual.BellyThicknessMm ?? manual.RimThicknessMm; // agiz kalinligina gore 

            var innerPoints = new List<Point2D>();

            foreach (var outerPoint in outerCurve)
            {
                if (outerPoint.Y > manual.InnerHeightMm)
                    break;

                var innerPointX = outerPoint.X - bellyThickness; // oteleme

                innerPoints.Add(new Point2D(innerPointX, outerPoint.Y));
            }

            return new CeramicProfile
            {
                InventoryCode = inventoryCode,
                OuterHalfCurve = outerCurve,
                InnerHalfCurve = innerPoints,
                Measures = measures,
                IsInnerWallEstimated = isEstimated,
            };

        }
    }
}
