using Delineo.Core.Dto;

namespace Delineo.Core.Interface
{
    public interface IArtifactService
    {
        Task<IEnumerable<ArtifactListItemDto>> GetAllArtifactsAsync(CancellationToken cancellationToken = default);
        Task<ArtifactDto?> GetArtifactByIdAsync(int id , CancellationToken cancellationToken = default);
        Task<ArtifactDto> CreateArtifactAsync(CreateArtifactDto createArtifactDto , CancellationToken cancellationToken = default);
        Task DeleteArtifactAsync(int id, CancellationToken cancellationToken = default);
        Task<FrameValidationResultDto> ValidateFrameAsync(byte[] imageBytes, CancellationToken cancellationToken);
    }
}
