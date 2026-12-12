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

            for (var i = 0; i < outerCurve.Count; i++)
            {
                if (outerCurve[i].Y > manual.InnerHeightMm)
                {
                    if (i > 0)
                    {
                        var prev = outerCurve[i - 1]; //mevuct noktadan bir onceki
                        var current = outerCurve[i]; // mevcut nokta

                        if (prev.Y < manual.InnerHeightMm) // mevcut yukseklik onceki noktadan kucuk ise
                        {
                            var t = (manual.InnerHeightMm - prev.Y) / (current.Y - prev.Y); // prev ile mevcut nokta arasinda x eksenine paralel ilerleme bulunur
                            var exactOuterX = prev.X + (current.X - prev.X) * t; // dis cizginin kirilma baslangici
                            var exactInnerX = Math.Max(0, exactOuterX - bellyThickness); // ic cizginin x ekseninde paralel olarak kirilmaya basladigi nokta

                            innerPoints.Add(new Point2D(exactInnerX, manual.InnerHeightMm));
                        }
                    }
                    break;
                }
                var ratio = outerCurve[i].Y / manual.InnerHeightMm; // kalinlasma orani 
                var currentThickness = bellyThickness - manual.RimThicknessMm; 

                currentThickness *= ratio;
                currentThickness += manual.RimThicknessMm;

                var innerPointX = Math.Max(0,outerCurve[i].X-currentThickness);
                innerPoints.Add(new Point2D(innerPointX, outerCurve[i].Y));

            }

            if (innerPoints.Count > 0 && innerPoints.Last().X > 0)
                innerPoints.Add(new Point2D(0, innerPoints.Last().Y));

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
