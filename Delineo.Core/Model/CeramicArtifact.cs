namespace Delineo.Core.Model
{
    public sealed class CeramicArtifact
    {
        public int Id { get; set; }
        public required string InventoryCode { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string OriginalPhotoPath { get; set; } = string.Empty;
        public string SvgContent { get; set; } = string.Empty;
        public ManualArtifactMeasures ManualMeasures { get; set; } = new(); // alinacak olculer
        public CalculatedArtifactMeasures CalculatedMeasures { get; set; } = new(); // matemaiksel olarak hesaplanan olculer
    }
}
