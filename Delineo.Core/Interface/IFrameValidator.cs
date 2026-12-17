using Delineo.Core.Dto;

namespace Delineo.Core.Interface
{
    public interface IFrameValidator
    {
        FrameValidationResultDto ValidateFrame(byte[] imageBytes);
    }
}
