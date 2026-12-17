using Delineo.Core.Dto;
using Delineo.Core.Interface;
using OpenCvSharp;


namespace Delineo.Infrastructure
{
    public class FrameValidator : IFrameValidator
    {
        private const double MinBlurScore = 45.0;
        private const float MinWidthRatio = 0.28f;
        private const float MaxWidthRatio = 0.40f;
        private const float MinHeightRatio = 0.26f;
        private const float MaxHeightRatio = 0.52f;
        private const double MaxSkewRatio = 0.08;      
        private const double MaxSheetAngleDeg = 4.0;

        public FrameValidationResultDto ValidateFrame(byte[] imageBytes)
        {
            if (imageBytes is null || imageBytes.Length == 0)
                return Fail("Görüntü alınamadı");

            using var src = Cv2.ImDecode(imageBytes, ImreadModes.Color);
            if (src.Empty())
                return Fail("Görüntü çözülemedi");

            // 1. Hız için 960px genişliğe ölçekle
            using var resized = ResizeForValidation(src, maxWidth: 960);
            using var gray = new Mat();
            Cv2.CvtColor(resized, gray, ColorConversionCodes.BGR2GRAY);

            int imgW = gray.Width;
            int imgH = gray.Height;

            // 2. Bulanıklık kontrolü
            double blurScore = ComputeLaplacianVariance(gray);
            if (blurScore < MinBlurScore)
                return Fail("Görüntü bulanık, sabit tut", 0, blurScore);

            // 3. Ortak ArUco tespiti (ID 0, 1, 2, 3 zorunlu)
            var board = ArucoMarkerDetector.DetectBoard(gray);
            if (!board.HasAllRequiredMarkers)
                return Fail("4 ArUco köşesi görünmüyor", board.DetectedCount, blurScore);

            Point2f[] centers = board.Centers;
            var (tl, tr, br, bl) = (centers[0], centers[1], centers[2], centers[3]);

            if (tl.X >= tr.X || tl.Y >= bl.Y)
                return Fail("ArUco kağıdı ters duruyor", 4, blurScore);

            // 4. Sağ Çerçeve (ARUCO) Konum Kontrolü
            bool allInRightBox = centers.All(p =>
                p.X >= imgW * 0.46f && p.X <= imgW * 0.98f &&
                p.Y >= imgH * 0.12f && p.Y <= imgH * 0.94f);

            if (!allInRightBox)
                return Fail("Kağıdı sağ çerçeveye oturt", 4, blurScore);

            // 5. Daraltılmış Mesafe (Ölçek) Kilidi
            float widthRatio = (centers.Max(p => p.X) - centers.Min(p => p.X)) / imgW;
            float heightRatio = (centers.Max(p => p.Y) - centers.Min(p => p.Y)) / imgH;

            if (widthRatio < MinWidthRatio || heightRatio < MinHeightRatio)
                return Fail("Biraz yaklaş", 4, blurScore);

            if (widthRatio > MaxWidthRatio || heightRatio > MaxHeightRatio)
                return Fail("Biraz uzaklaş", 4, blurScore);

            // 6. Perspektif ve Kağıt Eğikliği Kontrolü
            double topW = Distance(tl, tr);
            double bottomW = Distance(bl, br);
            double leftH = Distance(tl, bl);
            double rightH = Distance(tr, br);

            double horizSkew = Math.Abs(topW - bottomW) / Math.Max(topW, bottomW);
            double vertSkew = Math.Abs(leftH - rightH) / Math.Max(leftH, rightH);

            if (horizSkew > MaxSkewRatio || vertSkew > MaxSkewRatio)
                return Fail("Kağıda tam karşıdan bak", 4, blurScore);

            double sheetAngleDeg = Math.Abs(Math.Atan2(tr.Y - tl.Y, tr.X - tl.X) * (180.0 / Math.PI));
            if (sheetAngleDeg > MaxSheetAngleDeg)
                return Fail("ArUco kağıdını düzleştir", 4, blurScore);

            return new FrameValidationResultDto
            {
                IsValid = true,
                Message = "HAZIR",
                DetectedMarkerCount = 4,
                BlurScore = Math.Round(blurScore, 1)
            };
        }

        private static Mat ResizeForValidation(Mat src, int maxWidth)
        {
            if (src.Width <= maxWidth)
                return src.Clone();

            double scale = (double)maxWidth / src.Width;
            var dst = new Mat();
            Cv2.Resize(src, dst, new Size(maxWidth, (int)(src.Height * scale)), 0, 0, InterpolationFlags.Area);
            return dst;
        }

        private static double ComputeLaplacianVariance(Mat gray)
        {
            using var laplacian = new Mat();
            Cv2.Laplacian(gray, laplacian, MatType.CV_64F);
            Cv2.MeanStdDev(laplacian, out _, out Scalar stddev);
            return stddev.Val0 * stddev.Val0;
        }

        private static double Distance(Point2f a, Point2f b) =>
            Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

        private static FrameValidationResultDto Fail(string message, int count = 0, double blur = 0) => new()
        {
            IsValid = false,
            Message = message,
            DetectedMarkerCount = count,
            BlurScore = Math.Round(blur, 1)
        };
    }
}

