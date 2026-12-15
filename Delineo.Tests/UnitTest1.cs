using Delineo.Core.Model;
using Delineo.Service;
using Xunit;

namespace Delineo.Tests;

public sealed class ArtifactCalculatorServiceTests
{
    [Fact]
    public void Calculate_WithBellyThickness_ShouldInterpolateInnerWallSmoothly()
    {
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

        var result = service.Calculate(outerPoints, manual, "TEST-01", isFlatBase: false);

        Assert.False(result.IsInnerWallEstimated);
        Assert.Equal(100, result.CalculatedMeasures.RimDiameterMm);
        Assert.True(result.InnerHalfCurve.Count >= 4);

        Assert.Equal(46.0, result.InnerHalfCurve[0].X, precision: 2); // Aðýz: 50 - 4
        Assert.Equal(44.5, result.InnerHalfCurve[1].X, precision: 2); // Orta: 50 - 5.5
        Assert.Equal(0.0, result.InnerHalfCurve[^1].X, precision: 2); // Ýç taban: 50 - 7
    }

    [Fact]
    public void Export_RealisticAnatolianJar_ShouldGenerate1To1A4Sheet()
    {
        var calculator = new ArtifactCalculatorService();
        var svgGenerator = new SvgGeneratorService();

        // 15 kontrol noktasý: dýþa dönük dudak, boyun, geniþ karýn, hafif halka kaide (145 mm)
        var controlPoints = new List<Point2D>
        {
            new(41.0,   0.0), // Aðýz üst-dýþ kenarý
            new(42.0,   2.5), // Dudak çýkýntýsý
            new(38.5,   6.0), // Dudak altý dönüþ
            new(31.0,  14.0), // Boyun üstü
            new(28.5,  24.0), // Boyun en dar yer (boðum)
            new(33.5,  34.0), // Boyun-omuz geçiþi
            new(47.0,  48.0), // Omuz
            new(58.5,  66.0), // Üst karýn
            new(62.0,  84.0), // Maks. karýn (çap: 124 mm)
            new(57.0, 102.0), // Alt gövde üstü
            new(46.0, 118.0), // Alt gövde daralma
            new(35.0, 132.0), // Dip üstü
            new(30.5, 138.5), // Kaide boðumu (hafif içe giriþ)
            new(33.0, 142.5), // Kaide dýþ kenarý
            new(32.0, 145.0)  // Taban oturma yüzeyi
        };

        // 14 aralýk × 25 adým = 351 nokta (~0.4 mm aralýkla gerçek OpenCV yoðunluðu)
        var outerPoints = InterpolateCatmullRom(controlPoints, stepsPerSegment: 25);

        var manual = new ManualArtifactMeasures
        {
            RimThicknessMm = 5.5,
            BellyThicknessMm = 7.5,
            InnerHeightMm = 134.0 // 11 mm kalýnlýðýnda gerçekçi taban cidarý
        };

        var profile = calculator.Calculate(outerPoints, manual, "SMY-2026-014", isFlatBase: false);
        var svg = svgGenerator.DrawSvg(profile);

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var outputPath = Path.Combine(desktop, "delineo_1to1_comlek.svg");
        File.WriteAllText(outputPath, svg);

        Assert.True(File.Exists(outputPath));
        Assert.Contains("Ölçek: 1:1", svg);
        Assert.Contains("SMY-2026-014", svg);
    }

    [Fact]
    public void Export_RealisticTallJug_ShouldAutoScaleTo1To2A4Sheet()
    {
        var calculator = new ArtifactCalculatorService();
        var svgGenerator = new SvgGeneratorService();

        // 270 mm uzun testi/amphora: A4 çizim alanýný aþarak 1:2 ölçeklemeyi tetikler
        var controlPoints = new List<Point2D>
        {
            new(44.0,   0.0), // Aðýz kenarý
            new(46.5,   5.0), // Kalýnlaþtýrýlmýþ aðýz bileziði
            new(38.0,  12.0), // Dudak altý
            new(31.5,  32.0), // Uzun dar boyun
            new(34.0,  62.0), // Boyun dibi
            new(58.0,  92.0), // Geniþ omuz
            new(78.0, 130.0), // Maks. karýn (çap: 156 mm)
            new(72.0, 170.0), // Orta-alt gövde
            new(54.0, 212.0), // Daralan alt gövde
            new(38.0, 246.0), // Kaide üstü
            new(42.0, 260.0), // Kaide geniþlemesi
            new(40.0, 270.0)  // Taban
        };

        var outerPoints = InterpolateCatmullRom(controlPoints, stepsPerSegment: 30);

        var manual = new ManualArtifactMeasures
        {
            RimThicknessMm = 6.0,
            BellyThicknessMm = null, // Tahmini iç cidar yolunu ve künye etiketini de test eder
            InnerHeightMm = 252.0
        };

        var profile = calculator.Calculate(outerPoints, manual, "SMY-2026-089", isFlatBase: false);
        var svg = svgGenerator.DrawSvg(profile);

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var outputPath = Path.Combine(desktop, "delineo_1to2_testi.svg");
        File.WriteAllText(outputPath, svg);

        Assert.True(File.Exists(outputPath));
        Assert.Contains("Ölçek: 1:2", svg);
        Assert.Contains("(Tahmini)", svg);
    }

    private static List<Point2D> InterpolateCatmullRom(IReadOnlyList<Point2D> controlPoints, int stepsPerSegment)
    {
        var result = new List<Point2D>(controlPoints.Count * stepsPerSegment);

        for (int i = 0; i < controlPoints.Count - 1; i++)
        {
            var p0 = controlPoints[Math.Max(0, i - 1)];
            var p1 = controlPoints[i];
            var p2 = controlPoints[i + 1];
            var p3 = controlPoints[Math.Min(controlPoints.Count - 1, i + 2)];

            for (int step = 0; step < stepsPerSegment; step++)
            {
                double t = (double)step / stepsPerSegment;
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

                result.Add(new Point2D(x, y));
            }
        }

        result.Add(controlPoints[^1]);
        return result;
    }
}