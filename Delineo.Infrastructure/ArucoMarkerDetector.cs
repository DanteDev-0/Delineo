using OpenCvSharp;
using OpenCvSharp.Aruco;

namespace Delineo.Infrastructure
{
    internal readonly record struct ArucoBoardResult(
        bool HasAllRequiredMarkers,
        int DetectedCount,
        Point2f[] OuterCorners, 
        Point2f[] Centers);
    internal static class ArucoMarkerDetector
    {
        public static ArucoBoardResult DetectBoard(Mat grayImage)
        {
            using var dictionary = CvAruco.GetPredefinedDictionary(PredefinedDictionaryType.Dict4X4_50);
            var detectorParams = new DetectorParameters();
            using var detector = new ArucoDetector(dictionary, detectorParams, new RefineParameters());

            detector.DetectMarkers(grayImage, out Point2f[][] corners, out int[] ids, out _);

            int totalCount = ids?.Length ?? 0;
            if (ids is null || totalCount < 4)
                return new ArucoBoardResult(false, totalCount, [], []);

            var map = new Dictionary<int, Point2f[]>(4);
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] is >= 0 and <= 3)
                    map[ids[i]] = corners[i];
            }

            if (map.Count < 4)
                return new ArucoBoardResult(false, map.Count, [], []);

            Point2f[] outerCorners =
            [
                map[0][0], // ID 0 sol-üst
                map[1][1], // ID 1 sağ-üst
                map[2][2], // ID 2 sağ-alt
                map[3][3]  // ID 3 sol-alt
            ];

            Point2f[] centers =
            [
                CenterOf(map[0]),
                CenterOf(map[1]),
                CenterOf(map[2]),
                CenterOf(map[3])
            ];

            return new ArucoBoardResult(true, 4, outerCorners, centers);
        }

        private static Point2f CenterOf(Point2f[] pts) =>
            new(pts.Average(p => p.X), pts.Average(p => p.Y));
    }
}

