

namespace Delineo.Core.Dto
{
    public class FrameValidationResultDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public int DetectedMarkerCount { get; set; }
        public double BlurScore { get; set; }
    }
}
