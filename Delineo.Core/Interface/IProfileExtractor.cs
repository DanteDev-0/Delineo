using Delineo.Core.Model;

namespace Delineo.Core.Interface
{
    public interface IProfileExtractor
    {
        IReadOnlyList<Point2D> ExtractCeramicProfilePoints(byte[] imageBytes, double? fieldOfViewDeg = null, double planeOffsetMm = 0.0);
    }
}
