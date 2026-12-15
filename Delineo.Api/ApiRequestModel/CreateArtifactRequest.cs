using System.ComponentModel.DataAnnotations;

namespace Delineo.Api.ApiRequestModel
{
    public sealed class CreateArtifactRequest
    {
        [Required]
        public string InventoryCode { get; set; } = string.Empty;
        [Required]
        public double RimThicknessMm { get; set; }
        public double? BellyThicknessMm { get; set; }
        public double? NeckThicknessMm { get; set; }
        [Required]
        public double InnerHeightMm { get; set; }
        [Required]
        public IFormFile Photo { get; set; } = null!;

        public bool IsFlatBase { get; set; } = true;
    }
}
