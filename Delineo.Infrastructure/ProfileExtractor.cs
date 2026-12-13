using Delineo.Core.Interface;
using Delineo.Core.Model;
using OpenCvSharp;
using OpenCvSharp.Aruco;


namespace Delineo.Infrastructure
{
    public class ProfileExtractor : IProfileExtractor
    {
        public IReadOnlyList<Point2D> ExtractCeramicProfilePoints(byte[] imageBytes)
        {
            if (imageBytes is null || imageBytes.Length == 0)
                throw new ArgumentNullException();
            
            //gorseli dizi uzerinden okuma
            using var src = Cv2.ImDecode(imageBytes, ImreadModes.Color);

            if (src.Empty())
                throw new ArgumentException();
            
            //gorsel renk degistirme
            using var gray = new Mat();
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

            const double pixelsPerMm = 5.0; // donusum parametresi (1mm = 5px)

            using var dictionary = CvAruco.GetPredefinedDictionary(PredefinedDictionaryType.Dict4X4_50); // kalibrasyon kagidi
            var detectorParameters = new DetectorParameters(); 
            using var detector = new ArucoDetector(dictionary, detectorParameters, new RefineParameters()); // ArUco tespiti

            detector.DetectMarkers(gray, out Point2f[][] corners, out int[] ids, out _); // ArUco toplama

            var arUcoDictionary = new Dictionary<int, Point2f[]>();

            if (ids is null)
                throw new InvalidOperationException();

            for (int i = 0; i < ids.Length; i++) // dictionary cevirme
                arUcoDictionary[ids[i]] = corners[i];

            if (!(arUcoDictionary.ContainsKey(0) && arUcoDictionary.ContainsKey(1) && arUcoDictionary.ContainsKey(2) && arUcoDictionary.ContainsKey(3)))
                throw new Exception();

            Point2f[] srcPts = // ArUco kareleri asil yerleri
            {
                arUcoDictionary[0][0], // ID 0'ın sol-üst köşesi
                arUcoDictionary[1][1], // ID 1'in sağ-üst köşesi
                arUcoDictionary[2][2], // ID 2'nin sağ-alt köşesi
                arUcoDictionary[3][3]  // ID 3'ün sol-alt köşesi
            };

            Point2f[] dstPts = // ArUco kareleri olmasi gereken yerler
            {
                new ((float)(280 * pixelsPerMm), (float)(30 * pixelsPerMm)),  // ID 0 hedefi (1400, 150)
                new ((float)(460 * pixelsPerMm), (float)(30 * pixelsPerMm)),  // ID 1 hedefi (2300, 150)
                new ((float)(460 * pixelsPerMm), (float)(297 * pixelsPerMm)), // ID 2 hedefi (2300, 1485)
                new ((float)(280 * pixelsPerMm), (float)(297 * pixelsPerMm))  // ID 3 hedefi (1400, 1485)
            };

            using var homography = Cv2.GetPerspectiveTransform(srcPts, dstPts); // olusan tuval
            
            using var warped = new Mat(); 
            Cv2.WarpPerspective(gray, warped, homography, new Size(2400, 1650), InterpolationFlags.Linear, BorderTypes.Constant, Scalar.White); // tuvale yayma

            var roi = new Rect(0, 0, 1300, 1560); // seramigi bulma
            using var ceramicRoi = new Mat(warped,roi);

            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            Cv2.ImWrite(Path.Combine(desktop, "1_debug_warped.png"), warped);
            Cv2.ImWrite(Path.Combine(desktop, "2_debug_roi.png"), ceramicRoi);

            // bulaniklastirma
            using var blur = new Mat();
            Cv2.GaussianBlur(ceramicRoi, blur, new Size(5, 5), 0);
            
            // arkaplan ve seramigi istenilen renge cevirme
            using var mask = new Mat();
            Cv2.Threshold(blur,mask, 0, 255, ThresholdTypes.BinaryInv | ThresholdTypes.Otsu);

            using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(15,15)); // temizleme
            using var cleanMask = new Mat();
            Cv2.MorphologyEx(mask, cleanMask, MorphTypes.Open, kernel);
            
            //seramigin seklini cikartma
            Cv2.FindContours(cleanMask, out Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxNone);
            Cv2.ImWrite(Path.Combine(desktop, "3_debug_mask.png"), cleanMask); // kendi maske değişkeninin adı farklıysa onu yaz
            
            if (contours.Length == 0)
                throw new Exception("kontor bulanamadi");

            //siyah arkaplan ustunde kalan her BEYAZ ALANI getirme en buyuk en basa duser 
            var largestContours = contours.OrderByDescending(c => Cv2.ContourArea(c)).First();                           
                                                                                                                         
            int minY = largestContours.Min(p => p.Y); // en yuksekteki piksel (agiz)

            return largestContours
                .GroupBy(p => p.Y)              // Aynı yatay satırdaki (sol ve sağ) kenar piksellerini grupla 
                .OrderBy(g => g.Key)            // Satırları en üstten (ağız) en alta (taban) doğru sırala
                .Select(g => new Point2D(
                        ((g.Max(p => p.X) - g.Min(p => p.X)) / 2.0) / pixelsPerMm, 
                        (g.Key - minY) / pixelsPerMm)).ToList();

            // |------------|
            //  |----------|
            //   |--------|
            //    |------|
            //     |----|
            //      |--|
        }
    }
}
