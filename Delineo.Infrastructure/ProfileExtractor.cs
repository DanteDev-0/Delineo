using Delineo.Core.Interface;
using Delineo.Core.Model;
using OpenCvSharp;
using OpenCvSharp.Aruco;


namespace Delineo.Infrastructure
{
    public class ProfileExtractor : IProfileExtractor
    {
        private readonly record struct SimpleCameraGeometry(double CenterXMm, double DistanceMm);

        private const double PixelsPerMm = 5.0; // 1 mm = 5 px
        private const double ArucoRealWidthMm = 180.0;  // 460 - 280
        private const double ArucoRealHeightMm = 267.0; // 297 - 30

        public IReadOnlyList<Point2D> ExtractCeramicProfilePoints(byte[] imageBytes, double? fieldOfViewDeg = null, double planeOffsetMm = 0.0)
        {
            if (imageBytes is null || imageBytes.Length == 0)
                throw new ArgumentNullException(nameof(imageBytes));

            using var src = Cv2.ImDecode(imageBytes, ImreadModes.Color);
            if (src.Empty())
                throw new ArgumentException("Görüntü çözülemedi.", nameof(imageBytes));

            using var gray = new Mat();
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

            // Ortak ArUco tespiti (ID 0, 1, 2, 3 zorunlu)
            var board = ArucoMarkerDetector.DetectBoard(gray);
            if (!board.HasAllRequiredMarkers)
                throw new InvalidOperationException("ArUco kareleri (0,1,2,3) eksik.");

            Point2f[] srcPts = board.OuterCorners;

            Point2f[] dstPts =
            [
                new((float)(280 * PixelsPerMm), (float)(30 * PixelsPerMm)),  // (1400, 150)
        new((float)(460 * PixelsPerMm), (float)(30 * PixelsPerMm)),  // (2300, 150)
        new((float)(460 * PixelsPerMm), (float)(297 * PixelsPerMm)), // (2300, 1485)
        new((float)(280 * PixelsPerMm), (float)(297 * PixelsPerMm))  // (1400, 1485)
            ];

            using var homography = Cv2.GetPerspectiveTransform(srcPts, dstPts);

            // Basit üçgen mesafesi + optik merkezin tuvaldeki X konumu
            var cameraGeo = TryEstimateSimpleCameraGeometry(srcPts, homography, src.Width, src.Height, fieldOfViewDeg);

            using var warped = new Mat();
            Cv2.WarpPerspective(
                gray,
                warped,
                homography,
                new Size(2400, 1650),
                InterpolationFlags.Linear,
                BorderTypes.Constant,
                Scalar.White);

            var roi = new Rect(0, 0, 1300, 1560);
            using var ceramicRoi = new Mat(warped, roi);

#if DEBUG
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            Cv2.ImWrite(Path.Combine(desktop, "1_debug_warped.png"), warped);
            Cv2.ImWrite(Path.Combine(desktop, "2_debug_roi.png"), ceramicRoi);
#endif

            using var blur = new Mat();
            Cv2.GaussianBlur(ceramicRoi, blur, new Size(5, 5), 0);

            using var mask = new Mat();
            Cv2.Threshold(blur, mask, 0, 255, ThresholdTypes.BinaryInv | ThresholdTypes.Otsu);

            using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(15, 15));
            using var cleanMask = new Mat();
            Cv2.MorphologyEx(mask, cleanMask, MorphTypes.Open, kernel);

            Cv2.FindContours(
                cleanMask,
                out Point[][] contours,
                out _,
                RetrievalModes.External,
                ContourApproximationModes.ApproxNone);

            if (contours.Length == 0)
                throw new InvalidOperationException("Seramik konturu bulunamadı.");

            var largestContour = contours.OrderByDescending(c => Cv2.ContourArea(c)).First();
            double minYMm = largestContour.Min(p => p.Y) / PixelsPerMm;

            var result = new List<Point2D>();

            foreach (var row in largestContour.GroupBy(p => p.Y).OrderBy(g => g.Key))
            {
                double xLeftMm = row.Min(p => p.X) / PixelsPerMm;
                double xRightMm = row.Max(p => p.X) / PixelsPerMm;
                double yMm = row.Key / PixelsPerMm;

                double radiusMm;
                double heightFromRimMm;

                if (cameraGeo is { } cam && cam.DistanceMm > planeOffsetMm + 50.0)
                {
                    double axisDistanceMm = cam.DistanceMm - planeOffsetMm;

                    double alphaL = Math.Atan2(xLeftMm - cam.CenterXMm, cam.DistanceMm);
                    double alphaR = Math.Atan2(xRightMm - cam.CenterXMm, cam.DistanceMm);

                    radiusMm = (axisDistanceMm / Math.Cos((alphaL + alphaR) / 2.0))
                               * Math.Sin((alphaR - alphaL) / 2.0);
                    heightFromRimMm = (yMm - minYMm) * (axisDistanceMm / cam.DistanceMm);
                }
                else
                {
                    radiusMm = (xRightMm - xLeftMm) / 2.0;
                    heightFromRimMm = yMm - minYMm;
                }

                result.Add(new Point2D(Math.Max(0.0, radiusMm), heightFromRimMm));
            }

            return result;
        }

        private static SimpleCameraGeometry? TryEstimateSimpleCameraGeometry(Point2f[] srcPts, Mat homography, int imageWidth, int imageHeight, double? fieldOfViewDeg)
        {
            if (!fieldOfViewDeg.HasValue || fieldOfViewDeg.Value <= 15.0 || fieldOfViewDeg.Value >= 150.0)
                return null;

            double arucoWidthPx = (Distance(srcPts[0], srcPts[1]) + Distance(srcPts[3], srcPts[2])) / 2.0;
            double arucoHeightPx = (Distance(srcPts[0], srcPts[3]) + Distance(srcPts[1], srcPts[2])) / 2.0;
            if (arucoWidthPx < 10.0 || arucoHeightPx < 10.0)
                return null;

            
            double longSidePx = Math.Max(imageWidth, imageHeight);
            double focalLengthPx = longSidePx / (2.0 * Math.Tan((fieldOfViewDeg.Value * Math.PI / 180.0) / 2.0));

            double distFromWidth = (focalLengthPx * ArucoRealWidthMm) / arucoWidthPx;
            double distFromHeight = (focalLengthPx * ArucoRealHeightMm) / arucoHeightPx;
            double distanceMm = (distFromWidth + distFromHeight) / 2.0;

            if (double.IsNaN(distanceMm) || distanceMm < 100.0 || distanceMm > 4000.0)
                return null;

            
            Point2f[] warpedCenter = Cv2.PerspectiveTransform(
                [new Point2f(imageWidth / 2f, imageHeight / 2f)],
                homography);

            double centerXMm = warpedCenter[0].X / PixelsPerMm;
            return new SimpleCameraGeometry(centerXMm, distanceMm);
        }

        private static double Distance(Point2f a, Point2f b) =>
            Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    }
}

