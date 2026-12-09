

namespace Delineo.Core.Dto
{
    // get ile alinacak dto
    public record CreateArtifactDto
    {   
        public required string InventoryCode { get; init; }
        public required double RimThicknessMm { get; init; }
        public required double BellyThicknessMm { get; init; }
        public double? NeckThicknessMm { get; init; }
        public double? InnerHeightMm { get; init; }
        public required double MarkerSizeMm { get; init; }
        public required byte[] PhotoBytes { get; init; }
        public string FileName { get; init; } = string.Empty;

    }
}
