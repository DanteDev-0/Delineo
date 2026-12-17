

namespace Delineo.Core.Dto
{
    // post ile alinacak dto
    public record CreateArtifactDto
    {   
        public required string InventoryCode { get; init; }
        public required double RimThicknessMm { get; init; }
        public double? BellyThicknessMm { get; init; }
        public double? NeckThicknessMm { get; init; }
        public required double InnerHeightMm { get; init; }
        public required byte[] PhotoBytes { get; init; }
        public string FileName { get; init; } = string.Empty;
        public bool IsFlatBase { get; init; } = true;
        public double? FieldOfView { get; init; }

    }
}
