namespace Delineo.Core.Model
{
    public sealed record CeramicProfile
    {
        public required IReadOnlyList<Point2D> OuterHalfCurve { get; init; } // dis eksen
        public required IReadOnlyList<Point2D> InnerHalfCurve { get; init; } // ic eksen
        public double? NeckY { get; set; }
        public required string InventoryCode { get; set; }
        CalculatedArtifactMeasures Measures { get; set; } = new();

    }
}
