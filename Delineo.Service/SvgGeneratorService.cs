using Delineo.Core.Interface;
using Delineo.Core.Model;
using System.IO;
using System.Text;

namespace Delineo.Service
{
    public class SvgGeneratorService : ISvgGenerator
    {
        public string DrawSvg(CeramicProfile profile)
        {
            var maxX = profile.OuterHalfCurve.Max(p => p.X);
            var maxY = profile.OuterHalfCurve.Max(p => p.Y);

            var marginX = maxX * 0.2;
            var marginY = maxY * 0.1;

            var minX = -(maxX + marginX);
            var minY = -marginY;
            var maxWidth = 2 * (maxX + marginX);
            var maxHeight = maxY + (2 * marginY);

            var sb = new StringBuilder();

            var formatSize = FormattableString.Invariant(
                $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{maxWidth:F2}mm\" height=\"{maxHeight:F2}mm\" viewBox=\"{minX:F2} {minY:F2} {maxWidth:F2} {maxHeight:F2}\">");

            sb.AppendLine(formatSize);

            var rightHalf = DrawRightHalf(profile.OuterHalfCurve);
            var leftHalf = DrawLeftHalf(profile.OuterHalfCurve,profile.InnerHalfCurve);
            var axis = DrawAxis(profile.OuterHalfCurve);
            var rimLine = DrawRimLine(profile.OuterHalfCurve);

            sb.AppendLine(rightHalf);
            sb.AppendLine(leftHalf);
            sb.AppendLine(axis);
            sb.AppendLine(rimLine);

            sb.AppendLine("</svg>");
            
            return sb.ToString();
        }

        private static string DrawRightHalf(IReadOnlyList<Point2D> outerCurve)
        {
            var sb = new StringBuilder();

            sb.Append(FormattableString.Invariant($"M {outerCurve[0].X:F2},{outerCurve[0].Y:F2}"));

            for (var i = 1; i < outerCurve.Count; i++)
            {
                sb.Append(FormattableString.Invariant($" L {outerCurve[i].X:F2},{outerCurve[i].Y:F2}"));
            }

            if (outerCurve[^1].X > 0)
            {
                sb.Append(FormattableString.Invariant($" L 0.00,{outerCurve[^1].Y:F2}"));
            }

            return $"<path d=\"{sb}\" fill=\"none\" stroke=\"black\" stroke-width=\"0.35\" />";
        }

        private static string DrawLeftHalf(IReadOnlyList<Point2D>outerCurve,IReadOnlyList<Point2D> innerCurve)
        {
            var sb = new StringBuilder();

            sb.Append(FormattableString.Invariant($"M {-outerCurve[0].X:F2},{outerCurve[0].Y:F2}"));

            for (var i = 1; i < outerCurve.Count; i++)
            {
                sb.Append(FormattableString.Invariant($" L {-outerCurve[i].X:F2},{outerCurve[i].Y:F2}"));
            }

            if (outerCurve[^1].X > 0)
            {
                sb.Append(FormattableString.Invariant($" L 0.00,{outerCurve[^1].Y:F2}"));
            }

            for (var i = innerCurve.Count - 1; i >= 0; i--)
            {
                sb.Append(FormattableString.Invariant($" L {-innerCurve[i].X:F2},{innerCurve[i].Y:F2}"));
            }

            return $"<path d=\"{sb} Z\" fill=\"black\" stroke=\"none\"/>";
        }

        private static string DrawAxis(IReadOnlyList<Point2D> outerCurve)
        {   
            var rightPoint = outerCurve[0].X;
            var leftPoint = -outerCurve[0].X;

            var startPointY = outerCurve[0].Y;
            var endPointY = outerCurve.Max(p => p.Y);

            var middlepoint = (leftPoint + rightPoint) / 2;

            return FormattableString.Invariant(
                $"<line x1=\"{middlepoint:F2}\" y1=\"{startPointY:F2}\" x2=\"{middlepoint:F2}\" y2=\"{endPointY:F2}\" stroke=\"black\" stroke-width=\"0.25\" />");
        }

        private static string DrawRimLine(IReadOnlyList<Point2D> outerCurve)
        {
            var rightPoint = outerCurve[0].X;
            var leftPoint = -outerCurve[0].X;

            var heightY = outerCurve[0].Y;

            return FormattableString.Invariant(
                $"<line x1=\"{leftPoint:F2}\" y1=\"{heightY:F2}\" x2=\"{rightPoint:F2}\" y2=\"{heightY:F2}\" stroke=\"black\" stroke-width=\"0.35\" />");
        }
    }
}
