using Delineo.Core.Interface;
using Delineo.Core.Model;

namespace Delineo.Service
{
    public sealed class ArtifactCalculatorService : IArtifactCalculatorService
    {
        public CeramicProfile Calculate(IReadOnlyList<Point2D> outerPoints, ManualArtifactMeasures manual, string inventoryCode, bool isFlatBase = true)
        {
            if (outerPoints is null || outerPoints.Count < 2)
                throw new ArgumentException("Profil hesaplamak için en az 2 nokta gereklidir.", nameof(outerPoints));

            ArgumentNullException.ThrowIfNull(manual);

            if (manual.InnerHeightMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(manual), "İç derinlik 0'dan büyük olmalıdır.");

            double topY = outerPoints[0].Y; // Ağız yüksekliğini sıfırla

            var outerCurve = outerPoints
                .Select(p => new Point2D(p.X, p.Y - topY))
                .ToList();

            if (isFlatBase)
            {
                var startIndex = (int)(outerCurve.Count * 0.8);

                for (int i = startIndex; i < outerCurve.Count - 10; i++)
                {
                    var deltaX = outerCurve[i].X - outerCurve[i + 10].X;
                    var deltaY = outerCurve[i + 10].Y - outerCurve[i].Y;

                    if (deltaY > 0 && deltaX / deltaY > 0.6)
                    {
                        outerCurve = outerCurve.GetRange(0, i + 1);
                        break;
                    }
                }
            }

            var isEstimated = manual.BellyThicknessMm is null;
            var bellyThickness = manual.BellyThicknessMm ?? manual.RimThicknessMm;

            var innerPoints = BuildInnerWall(outerCurve, manual, bellyThickness);
            var calculatedMeasures = CalculateMetrics(outerCurve, isFlatBase);

            return new CeramicProfile
            {
                InventoryCode = inventoryCode,
                OuterHalfCurve = outerCurve,
                InnerHalfCurve = innerPoints,
                CalculatedMeasures = calculatedMeasures,
                IsInnerWallEstimated = isEstimated,
                ManualMeasures = manual
            };
        }

        private static List<Point2D> BuildInnerWall(IReadOnlyList<Point2D> outerCurve, ManualArtifactMeasures manual, double bellyThickness)
        {
            int window = Math.Max(1, Math.Min(8, outerCurve.Count / 30));
            var rawInner = new List<Point2D>(outerCurve.Count);
            Point2D? lastAboveRim = null;

            // 1. Duvara 90° dik (normal vektör) kalınlık ofseti
            for (int i = 0; i < outerCurve.Count; i++)
            {
                if (outerCurve[i].Y > manual.InnerHeightMm + (bellyThickness * 1.5))
                    break;

                var prev = outerCurve[Math.Max(0, i - window)];
                var next = outerCurve[Math.Min(outerCurve.Count - 1, i + window)];

                double dx = next.X - prev.X;
                double dy = next.Y - prev.Y;
                double len = Math.Sqrt((dx * dx) + (dy * dy));

                double nx = len > 1e-6 ? -dy / len : -1.0;
                double ny = len > 1e-6 ? dx / len : 0.0;

                double ratio = Math.Clamp(outerCurve[i].Y / manual.InnerHeightMm, 0.0, 1.0);
                double thickness = manual.RimThicknessMm + ((bellyThickness - manual.RimThicknessMm) * ratio);

                double ix = Math.Max(0, outerCurve[i].X + (nx * thickness));
                double iy = outerCurve[i].Y + (ny * thickness);

                // Dudak altı kıvrımında normal vektör Y=0 üstüne taşarsa,
                // önceki dudak ucu noktalarını temizleyip gerçek ağız kesişimini bekle
                if (iy < 0)
                {
                    if (outerCurve[i].Y < manual.InnerHeightMm * 0.25)
                    {
                        rawInner.Clear();
                        lastAboveRim = new Point2D(ix, iy);
                    }
                    continue;
                }

                // Y=0 çizgisini aşağı doğru geçerken tam ağız iç kenarını ekle
                if (rawInner.Count == 0 && lastAboveRim is Point2D above)
                {
                    double t = -above.Y / (iy - above.Y);
                    double rimInnerX = Math.Max(0, above.X + ((ix - above.X) * t));
                    rawInner.Add(new Point2D(rimInnerX, 0));
                    lastAboveRim = null;
                }

                // İçe kıvrılmalarda yeni noktayı değil, geride kalan eski düğümü sil
                while (rawInner.Count > 0 && rawInner[^1].Y >= iy)
                    rawInner.RemoveAt(rawInner.Count - 1);

                rawInner.Add(new Point2D(ix, iy));
            }

            if (rawInner.Count < 2)
                return rawInner;

            // 2. İç duvar geçişlerini yumuşat
            var smoothed = SmoothCurve(rawInner, passes: 4);

            // 3. İç tabana yumuşak çömlekçi kavisiyle (fillet) bağlan
            double cornerX = InterpolateXAtY(smoothed, manual.InnerHeightMm);
            double filletRadius = Math.Min(bellyThickness * 1.2, Math.Min(cornerX * 0.45, manual.InnerHeightMm * 0.15));
            double stopY = manual.InnerHeightMm - filletRadius;

            var innerPoints = new List<Point2D>(smoothed.Count + 8);
            foreach (var pt in smoothed)
            {
                if (pt.Y < stopY)
                    innerPoints.Add(pt);
                else
                    break;
            }

            double filletStartX = InterpolateXAtY(smoothed, stopY);
            var p0 = new Point2D(filletStartX, stopY);
            var p1 = new Point2D(cornerX, manual.InnerHeightMm);
            var p2 = new Point2D(Math.Max(0, cornerX - filletRadius), manual.InnerHeightMm);

            const int filletSteps = 6;
            for (int step = 0; step <= filletSteps; step++)
            {
                double t = (double)step / filletSteps;
                double omt = 1.0 - t;

                double bx = (omt * omt * p0.X) + (2 * omt * t * p1.X) + (t * t * p2.X);
                double by = (omt * omt * p0.Y) + (2 * omt * t * p1.Y) + (t * t * p2.Y);
                innerPoints.Add(new Point2D(bx, by));
            }

            if (innerPoints.Count > 0 && innerPoints[^1].X > 0)
                innerPoints.Add(new Point2D(0, manual.InnerHeightMm));

            return innerPoints;
        }

        private static List<Point2D> SmoothCurve(List<Point2D> points, int passes)
        {
            var current = new List<Point2D>(points);

            for (int pass = 0; pass < passes; pass++)
            {
                var next = new List<Point2D>(current.Count) { current[0] };

                for (int i = 1; i < current.Count - 1; i++)
                {
                    double x = (0.25 * current[i - 1].X) + (0.50 * current[i].X) + (0.25 * current[i + 1].X);
                    double y = (0.25 * current[i - 1].Y) + (0.50 * current[i].Y) + (0.25 * current[i + 1].Y);
                    next.Add(new Point2D(x, y));
                }

                next.Add(current[^1]);
                current = next;
            }

            return current;
        }

        private static double InterpolateXAtY(IReadOnlyList<Point2D> curve, double targetY)
        {
            for (int i = 1; i < curve.Count; i++)
            {
                if (curve[i].Y >= targetY)
                {
                    double dy = curve[i].Y - curve[i - 1].Y;
                    if (dy <= 1e-6)
                        return curve[i].X;

                    double t = (targetY - curve[i - 1].Y) / dy;
                    return curve[i - 1].X + ((curve[i].X - curve[i - 1].X) * t);
                }
            }

            return curve[^1].X;
        }

        private static CeramicMetrics CalculateMetrics(IReadOnlyList<Point2D> outerPoints, bool isFlatBase)
        {
            const double rimToleranceMm = 2.0;

            double minY = outerPoints[0].Y;
            double maxY = outerPoints[^1].Y;

            double rimRadiusMm = outerPoints
                .Where(p => p.Y <= minY + rimToleranceMm)
                .Max(p => p.X);

            double maxBellyRadiusMm = outerPoints.Max(p => p.X);

            double baseRadiusMm = isFlatBase
                ? outerPoints[^1].X
                : outerPoints.Where(p => p.Y >= maxY - rimToleranceMm).Max(p => p.X);

            return new CeramicMetrics
            {
                OuterHeightMm = Math.Round(maxY - minY, 1),
                RimDiameterMm = Math.Round(rimRadiusMm * 2.0, 1),
                MaxBellyDiameterMm = Math.Round(maxBellyRadiusMm * 2.0, 1),
                BaseDiameterMm = Math.Round(baseRadiusMm * 2.0, 1)
            };
        }
    }
}