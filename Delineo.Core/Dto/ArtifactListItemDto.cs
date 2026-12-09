

namespace Delineo.Core.Dto
{
    // geri dondurelecek olan liste
    public record ArtifactListItemDto
    {
        public int Id { get; init; }
        public required string InventoryCode { get; init; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public double OuterHeightMm { get; init; }
        public double RimDiameterMm { get; init; }
        public double MaxBellyDiameterMm { get; init; }
        public double BaseDiameterMm { get; init; }

    }
}
