

using Delineo.Core.Model;

namespace Delineo.Core.Dto
{
    //Tekil cikti
    public record ArtifactDto
    {
        public int Id { get; init; }
        public required string InventoryCode { get; init; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public string OriginalPhotoPath { get; init; } = string.Empty;
        public string SvgContent { get; init; } = string.Empty;
        public ManualArtifactMeasures ManualArtifactMeasures { get; init; } = new ManualArtifactMeasures();
        public CalculatedArtifactMeasures CalculatedArtifactMeasures { get; init; } = new CalculatedArtifactMeasures();

    }
}
