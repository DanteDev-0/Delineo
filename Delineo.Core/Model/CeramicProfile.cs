namespace Delineo.Core.Model
{
    public sealed record CeramicProfile
    {
        public required IReadOnlyList<Point2D> OuterHalfCurve { get; init; } // dis eksen
        public required IReadOnlyList<Point2D> InnerHalfCurve { get; init; } // ic eksen
        public double? NeckY { get; init; } // en dar nokta
        public required string InventoryCode { get; init; }
        public bool IsInnerWallEstimated { get; init; } = false;
        public required CeramicMetrics CalculatedMeasures { get; init; }
        public required ManualArtifactMeasures ManualMeasures { get; init; }

    }
}
