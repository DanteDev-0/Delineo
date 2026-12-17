using Delineo.Core.Interface;
using Delineo.Core.Model;
using System.Globalization;
using System.Security;
using System.Text;

namespace Delineo.Service
{
    public sealed class SvgGeneratorService : ISvgGenerator
    {
        private const double A4WidthMm = 210.0;
        private const double A4HeightMm = 297.0;
        private const double FrameMarginMm = 12.0;

        public string DrawSvg(CeramicProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);

            if (profile.OuterHalfCurve is null || profile.OuterHalfCurve.Count < 2)
                throw new ArgumentException("SVG üretmek için en az 2 dış profil noktası gereklidir.", nameof(profile));

            const double drawingTopMm = FrameMarginMm + 6.0;
            const double drawingBottomMm = 214.0;
            const double maxDrawableWidthMm = A4WidthMm - (FrameMarginMm * 2) - 16.0;
            const double maxDrawableHeightMm = drawingBottomMm - drawingTopMm - 10.0;

            double minY = profile.OuterHalfCurve.Min(p => p.Y);
            double maxY = profile.OuterHalfCurve.Max(p => p.Y);
            double maxX = profile.OuterHalfCurve.Max(p => p.X);

            double vesselWidthMm = maxX * 2.0;
            double vesselHeightMm = maxY - minY;

            int scaleDenominator = CalculateScaleDenominator(vesselWidthMm, vesselHeightMm, maxDrawableWidthMm, maxDrawableHeightMm);
            double scale = 1.0 / scaleDenominator;

            // vector-effect yerine çizgi kalınlığını ölçeğe göre dengele (A4'te net 0.35mm / 0.25mm)
            double mainStrokeWidth = 0.35 / scale;
            double axisStrokeWidth = 0.25 / scale;

            double centerX = A4WidthMm / 2.0;
            double drawingCenterY = (drawingTopMm + drawingBottomMm) / 2.0;
            double translateY = drawingCenterY - (vesselHeightMm * scale / 2.0) - (minY * scale);

            var sb = new StringBuilder();

            sb.AppendLine(FormattableString.Invariant(
                $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{A4WidthMm:F0}mm\" height=\"{A4HeightMm:F0}mm\" viewBox=\"0 0 {A4WidthMm:F0} {A4HeightMm:F0}\">"));

            // Beyaz A4 zemin ve dış teknik çerçeve
            sb.AppendLine(FormattableString.Invariant(
                $"  <rect width=\"{A4WidthMm:F0}\" height=\"{A4HeightMm:F0}\" fill=\"white\" />"));
            sb.AppendLine(FormattableString.Invariant(
                $"  <rect x=\"{FrameMarginMm:F2}\" y=\"{FrameMarginMm:F2}\" width=\"{A4WidthMm - (FrameMarginMm * 2):F2}\" height=\"{A4HeightMm - (FrameMarginMm * 2):F2}\" fill=\"none\" stroke=\"black\" stroke-width=\"0.40\" />"));

            // Seramik çizimi (A4 çizim alanının merkezine yerleştirilir)
            sb.AppendLine(FormattableString.Invariant(
                $"  <g id=\"ceramic-profile\" transform=\"translate({centerX:F2}, {translateY:F2}) scale({scale:F4})\">"));
            sb.AppendLine("    " + DrawRightHalf(profile.OuterHalfCurve, mainStrokeWidth));
            sb.AppendLine("    " + DrawLeftHalf(profile.OuterHalfCurve, profile.InnerHalfCurve));
            sb.AppendLine("    " + DrawAxis(minY, maxY, axisStrokeWidth));
            sb.AppendLine("    " + DrawRimLine(profile.OuterHalfCurve, mainStrokeWidth));
            sb.AppendLine("  </g>");

            sb.AppendLine(DrawScaleBar(scaleDenominator));
            sb.AppendLine(DrawLegend(profile, scaleDenominator));

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        private static int CalculateScaleDenominator(double widthMm, double heightMm, double maxWidthMm, double maxHeightMm)
        {
            int[] standardScales = [1, 2, 3, 4, 5];

            foreach (int denom in standardScales)
            {
                if (widthMm / denom <= maxWidthMm && heightMm / denom <= maxHeightMm)
                    return denom;
            }

            return standardScales[^1];
        }

        private static string DrawRightHalf(IReadOnlyList<Point2D> outerCurve, double strokeWidth)
        {
            var sb = new StringBuilder();
            sb.Append(FormattableString.Invariant($"M {outerCurve[0].X:F2},{outerCurve[0].Y:F2}"));

            for (var i = 1; i < outerCurve.Count; i++)
                sb.Append(FormattableString.Invariant($" L {outerCurve[i].X:F2},{outerCurve[i].Y:F2}"));

            if (outerCurve[^1].X > 0)
                sb.Append(FormattableString.Invariant($" L 0.00,{outerCurve[^1].Y:F2}"));

            return FormattableString.Invariant(
                $"<path d=\"{sb}\" fill=\"none\" stroke=\"black\" stroke-width=\"{strokeWidth:F2}\" stroke-linejoin=\"round\" stroke-linecap=\"round\" />");
        }

        private static string DrawLeftHalf(IReadOnlyList<Point2D> outerCurve, IReadOnlyList<Point2D> innerCurve)
        {
            var sb = new StringBuilder();
            sb.Append(FormattableString.Invariant($"M {-outerCurve[0].X:F2},{outerCurve[0].Y:F2}"));

            for (var i = 1; i < outerCurve.Count; i++)
                sb.Append(FormattableString.Invariant($" L {-outerCurve[i].X:F2},{outerCurve[i].Y:F2}"));

            if (outerCurve[^1].X > 0)
                sb.Append(FormattableString.Invariant($" L 0.00,{outerCurve[^1].Y:F2}"));

            if (innerCurve is { Count: > 0 })
            {
                for (var i = innerCurve.Count - 1; i >= 0; i--)
                    sb.Append(FormattableString.Invariant($" L {-innerCurve[i].X:F2},{innerCurve[i].Y:F2}"));

                if (innerCurve[0].Y > outerCurve[0].Y + 0.5)
                {
                    double rimY = outerCurve[0].Y;
                    double midX = (innerCurve[0].X + outerCurve[0].X) / 2.0;
                    sb.Append(FormattableString.Invariant(
                        $" Q {-midX:F2},{rimY:F2} {-outerCurve[0].X:F2},{rimY:F2} Z"));
                }
                else
                {
                    sb.Append(" Z");
                }
            }
            else
            {
                sb.Append(" Z");
            }

            return $"<path d=\"{sb}\" fill=\"black\" stroke=\"none\" />";
        }

        private static string DrawAxis(double minY, double maxY, double strokeWidth) =>
            FormattableString.Invariant(
                $"<line x1=\"0.00\" y1=\"{minY:F2}\" x2=\"0.00\" y2=\"{maxY:F2}\" stroke=\"black\" stroke-width=\"{strokeWidth:F2}\" />");

        private static string DrawRimLine(IReadOnlyList<Point2D> outerCurve, double strokeWidth)
        {
            double halfWidth = outerCurve[0].X;
            double heightY = outerCurve[0].Y;

            return FormattableString.Invariant(
                $"<line x1=\"{-halfWidth:F2}\" y1=\"{heightY:F2}\" x2=\"{halfWidth:F2}\" y2=\"{heightY:F2}\" stroke=\"black\" stroke-width=\"{strokeWidth:F2}\" />");
        }

        private static string DrawScaleBar(int scaleStick)
        {
            const int segmentCount = 5;
            const double segmentWidthMm = 10.0;
            const double barHeightMm = 3.0;
            const double barY = 225.0;

            double totalWidthMm = segmentCount * segmentWidthMm;
            double startX = (A4WidthMm - totalWidthMm) / 2.0;

            var sb = new StringBuilder();
            sb.AppendLine("  <g id=\"scale-bar\" font-family=\"Arial, Helvetica, sans-serif\" font-size=\"3.0\" fill=\"black\">");

            for (int i = 0; i < segmentCount; i++)
            {
                double x = startX + (i * segmentWidthMm);
                string fill = i % 2 == 0 ? "black" : "white";

                sb.AppendLine(FormattableString.Invariant(
                    $"    <rect x=\"{x:F2}\" y=\"{barY:F2}\" width=\"{segmentWidthMm:F2}\" height=\"{barHeightMm:F2}\" fill=\"{fill}\" stroke=\"black\" stroke-width=\"0.25\" />"));
            }

            for (int i = 0; i <= segmentCount; i++)
            {
                double x = startX + (i * segmentWidthMm);
                sb.AppendLine(FormattableString.Invariant(
                    $"    <text x=\"{x:F2}\" y=\"{barY - 1.8:F2}\" text-anchor=\"middle\">{i * scaleStick}</text>"));
            }

            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{startX + totalWidthMm + 2.5:F2}\" y=\"{barY + 2.6:F2}\">cm</text>"));
            sb.Append("  </g>");

            return sb.ToString();
        }

        private static string DrawLegend(CeramicProfile profile, int scaleStick)
        {
            const double x = FrameMarginMm;
            const double y = 242.0;
            const double width = A4WidthMm - (FrameMarginMm * 2);
            const double height = 43.0;
            const double headerBottomY = y + 10.0;
            const double midX = A4WidthMm / 2.0;

            string safeInventoryCode = SecurityElement.Escape(profile.InventoryCode) ?? "-";
            string dateText = DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

            var calc = profile.CalculatedMeasures;
            var man = profile.ManualMeasures;

            string bellyText = man.BellyThicknessMm.HasValue
                ? FormattableString.Invariant($"{man.BellyThicknessMm.Value:F1} mm")
                : FormattableString.Invariant($"{man.RimThicknessMm:F1} mm (Tahmini)");

            string wallStatus = profile.IsInnerWallEstimated ? "Tahmini" : "Ölçümlü";

            var sb = new StringBuilder();
            sb.AppendLine("  <g id=\"legend\" font-family=\"Arial, Helvetica, sans-serif\" fill=\"black\">");

            sb.AppendLine(FormattableString.Invariant(
                $"    <rect x=\"{x:F2}\" y=\"{y:F2}\" width=\"{width:F2}\" height=\"{height:F2}\" fill=\"none\" stroke=\"black\" stroke-width=\"0.35\" />"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <line x1=\"{x:F2}\" y1=\"{headerBottomY:F2}\" x2=\"{x + width:F2}\" y2=\"{headerBottomY:F2}\" stroke=\"black\" stroke-width=\"0.30\" />"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <line x1=\"{midX:F2}\" y1=\"{headerBottomY:F2}\" x2=\"{midX:F2}\" y2=\"{y + height:F2}\" stroke=\"black\" stroke-width=\"0.25\" />"));

            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{x + 4:F2}\" y=\"{y + 6.5:F2}\" font-size=\"3.8\" font-weight=\"bold\">ENVANTER NO: {safeInventoryCode}</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{x + width - 4:F2}\" y=\"{y + 6.5:F2}\" font-size=\"3.4\" text-anchor=\"end\">Ölçek: 1:{scaleStick}   |   Tarih: {dateText}</text>"));

            double leftX = x + 4.0;
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{leftX:F2}\" y=\"{headerBottomY + 7.0:F2}\" font-size=\"3.2\">Dış Yükseklik: {calc.OuterHeightMm:F1} mm</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{leftX:F2}\" y=\"{headerBottomY + 14.5:F2}\" font-size=\"3.2\">Ağız Çapı: {calc.RimDiameterMm:F1} mm</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{leftX:F2}\" y=\"{headerBottomY + 22.0:F2}\" font-size=\"3.2\">Maks. Gövde Çapı: {calc.MaxBellyDiameterMm:F1} mm</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{leftX:F2}\" y=\"{headerBottomY + 29.5:F2}\" font-size=\"3.2\">Taban Çapı: {calc.BaseDiameterMm:F1} mm</text>"));

            double rightX = midX + 4.0;
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{rightX:F2}\" y=\"{headerBottomY + 7.0:F2}\" font-size=\"3.2\">İç Derinlik: {man.InnerHeightMm:F1} mm</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{rightX:F2}\" y=\"{headerBottomY + 14.5:F2}\" font-size=\"3.2\">Ağız Cidar Kalınlığı: {man.RimThicknessMm:F1} mm</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{rightX:F2}\" y=\"{headerBottomY + 22.0:F2}\" font-size=\"3.2\">Gövde Cidar Kalınlığı: {bellyText}</text>"));
            sb.AppendLine(FormattableString.Invariant(
                $"    <text x=\"{rightX:F2}\" y=\"{headerBottomY + 29.5:F2}\" font-size=\"3.2\">İç Cidar Profili: {wallStatus}</text>"));

            sb.Append("  </g>");
            return sb.ToString();
        }
    }
}
