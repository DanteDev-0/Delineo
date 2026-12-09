using Delineo.Core.Model;

namespace Delineo.Core.Interface
{
    public interface IProfileExtractor
    {
        IReadOnlyList<Point2D> ExtractCeramicProfilePoints(byte[] imageBytes, double markerSizeMm);
    }
}
