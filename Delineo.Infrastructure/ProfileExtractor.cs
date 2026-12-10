using Delineo.Core.Interface;
using Delineo.Core.Model;
using OpenCvSharp;

namespace Delineo.Infrastructure
{
    public class ProfileExtractor : IProfileExtractor
    {
        public IReadOnlyList<Point2D> ExtractCeramicProfilePoints(byte[] imageBytes, double markerSizeMm)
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
            
            // bulaniklastirma
            using var blur = new Mat();
            Cv2.GaussianBlur(gray, blur, new Size(5, 5), 0);
            
            // arkaplan ve seramigi istenilen renge cevirme
            using var mask = new Mat();
            Cv2.Threshold(blur,mask, 0, 255, ThresholdTypes.BinaryInv | ThresholdTypes.Otsu);

            using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(15, 15));
            using var cleanMask = new Mat();
            Cv2.MorphologyEx(mask, cleanMask, MorphTypes.Open, kernel);
            
            //seramigin seklini cikartma
            Cv2.FindContours(cleanMask, out Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxNone);

            if (contours.Length == 0)
                throw new Exception("kontor bulanamadi");

            //siyah arkaplan ustunde kalan her BEYAZ ALANI getirme en buyuk en basa duser 
            var largestContours = contours.OrderByDescending(c => Cv2.ContourArea(c)).First();                           
                                                                                                                         
            int minY = largestContours.Min(p => p.Y); // en yuksekteki piksel (agiz)

            double pixelsPerMm = 1.0; // kalibrasyon kagidi yerine gecici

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
