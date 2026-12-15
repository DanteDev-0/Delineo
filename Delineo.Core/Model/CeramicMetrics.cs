

namespace Delineo.Core.Model
{
    public sealed record CeramicMetrics
    {
        public required double OuterHeightMm { get; init; }
        public required double RimDiameterMm { get; init; }
        public required double MaxBellyDiameterMm { get; init; }
        public required double BaseDiameterMm { get; init; }
    }
}
