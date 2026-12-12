using System.IO;
using Delineo.Core.Model;
using Delineo.Service;
using Xunit;

namespace Delineo.Tests;

public class ArtifactCalculatorServiceTests
{
    [Fact]
    public void Calculate_WithBellyThickness_ShouldInterpolateInnerWallSmoothly()
    {
        // 1. ARRANGE (Hazýrlýk)
        var service = new ArtifactCalculatorService();

        var outerPoints = new List<Point2D>
        {
            new(50, 0),
            new(50, 50),
            new(50, 100)
        };

        var manual = new ManualArtifactMeasures
        {
            RimThicknessMm = 4,
            BellyThicknessMm = 7,
            InnerHeightMm = 100
        };

        // 2. ACT (Çalýþtýrma)
        var result = service.Calculate(outerPoints, manual, "TEST-01", isFlatBase: false);

        // 3. ASSERT (Doðrulama)
        Assert.False(result.IsInnerWallEstimated);
        Assert.Equal(100, result.Measures.RimDiameterMm);
        Assert.Equal(4, result.InnerHalfCurve.Count);

        Assert.Equal(46.0, result.InnerHalfCurve[0].X, precision: 2);   // Aðýz: 50 - 4
        Assert.Equal(44.5, result.InnerHalfCurve[1].X, precision: 2);   // Orta: 50 - 5.5
        Assert.Equal(43.0, result.InnerHalfCurve[2].X, precision: 2);   // Ýç taban: 50 - 7
    }

    [Fact]
    public void Calculate_ExportQuickVisualPreview()
    {
        var service = new ArtifactCalculatorService();

        // Ana çömlek formunu belirleyen 6 kontrol noktasý (mm)
        var controlPoints = new List<Point2D>
        {
            new Point2D(35, 0),    // Aðýz
            new Point2D(28, 20),   // Boyun
            new Point2D(48, 50),   // Omuz
            new Point2D(55, 80),   // Karýn
            new Point2D(40, 110),  // Alt gövde
            new Point2D(25, 130)   // Taban
        };

        // 5 aralýðýn her birini 20 parçaya bölerek 101 noktalý pürüzsüz eðri üret
        static Point2D CatmullRom(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
        {
            double t2 = t * t;
            double t3 = t2 * t;

            double x = 0.5 * ((2 * p1.X) +
                              (-p0.X + p2.X) * t +
                              (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 +
                              (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);

            double y = 0.5 * ((2 * p1.Y) +
                              (-p0.Y + p2.Y) * t +
                              (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 +
                              (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);

            return new Point2D(x, y);
        }

        var outerPoints = new List<Point2D>();
        const int stepsPerSegment = 20;

        for (int i = 0; i < controlPoints.Count - 1; i++)
        {
            var p0 = controlPoints[Math.Max(0, i - 1)];
            var p1 = controlPoints[i];
            var p2 = controlPoints[i + 1];
            var p3 = controlPoints[Math.Min(controlPoints.Count - 1, i + 2)];

            for (int step = 0; step < stepsPerSegment; step++)
            {
                double t = (double)step / stepsPerSegment;
                outerPoints.Add(CatmullRom(p0, p1, p2, p3, t));
            }
        }
        outerPoints.Add(controlPoints.Last());

        var manual = new ManualArtifactMeasures
        {
            RimThicknessMm = 4,
            BellyThicknessMm = 8,
            InnerHeightMm = 120
        };

        var profile = service.Calculate(outerPoints, manual, "TEST-01", isFlatBase: false);

        double cx = 100; // Merkez eksen X
        double oy = 20;  // Üstten boþluk

        // Türkçe Windows'ta ondalýk virgülü SVG'yi bozmasýn diye InvariantCulture kullanýyoruz
        string ToSvgPoints(IEnumerable<Point2D> pts, int sign) =>
            string.Join(" ", pts.Select(p =>
                FormattableString.Invariant($"{cx + sign * p.X:F2},{oy + p.Y:F2}")));

        var rightOuter = ToSvgPoints(profile.OuterHalfCurve, +1); // Sað: dýþ görünüþ
        var leftOuter = ToSvgPoints(profile.OuterHalfCurve, -1);  // Sol: kesit dýþ duvar
        var leftInner = ToSvgPoints(profile.InnerHalfCurve, -1);  // Sol: kesit iç duvar

        double rimX = profile.OuterHalfCurve.First().X;
        double baseX = profile.OuterHalfCurve.Last().X;
        double maxY = profile.OuterHalfCurve.Last().Y;

        string svg = FormattableString.Invariant($"""
        <svg xmlns="http://www.w3.org/2000/svg" width="400" height="360" viewBox="0 0 200 180" style="background:#141416">
          <!-- Merkez Eksen -->
          <line x1="{cx}" y1="10" x2="{cx}" y2="{oy + maxY + 10}" stroke="#666" stroke-dasharray="4,3" stroke-width="0.6" />
          <!-- Aðýz ve Taban Çizgisi -->
          <line x1="{cx - rimX}" y1="{oy}" x2="{cx + rimX}" y2="{oy}" stroke="#e5e7eb" stroke-width="0.8" />
          <line x1="{cx - baseX}" y1="{oy + maxY}" x2="{cx + baseX}" y2="{oy + maxY}" stroke="#e5e7eb" stroke-width="0.8" />
          <!-- Dýþ Duvarlar (Sol + Sað) -->
          <polyline points="{rightOuter}" fill="none" stroke="#e5e7eb" stroke-width="1" />
          <polyline points="{leftOuter}"  fill="none" stroke="#e5e7eb" stroke-width="1" />
          <!-- Ýç Duvar (Sol Kesit) -->
          <polyline points="{leftInner}"  fill="none" stroke="#f97316" stroke-width="1" />
        </svg>
        """);

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var path = Path.Combine(desktop, "dolineo_test.svg");
        File.WriteAllText(path, svg);

        // Kendi SvgGeneratorService çýktýný da ayný testte üret
        var svgGenerator = new SvgGeneratorService();
        var generatedSvg = svgGenerator.DrawSvg(profile);
        var generatorPath = Path.Combine(desktop, "dolineo_generator_test.svg");
        File.WriteAllText(generatorPath, generatedSvg);

        Assert.True(File.Exists(path));
        Assert.True(File.Exists(generatorPath));
        Assert.StartsWith("<svg", generatedSvg.TrimStart());
        Assert.Contains("</svg>", generatedSvg);
    }
}