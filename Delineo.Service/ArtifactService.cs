using AutoMapper;
using Delineo.Core.Dto;
using Delineo.Core.Interface;
using Delineo.Core.Model;

namespace Delineo.Service
{
    public class ArtifactService(IRepositoryManager manager,IArtifactCalculatorService calculatorService ,ISvgGenerator svgGenerator ,
        IProfileExtractor profileExtractor ,IMapper mapper,IFileStorageService fileStorageService, IFrameValidator frameValidator) : IArtifactService
    {
        private readonly IRepositoryManager _manager = manager;
        private readonly IArtifactCalculatorService _calculatorService = calculatorService;
        private readonly ISvgGenerator _svgGenerator = svgGenerator;
        private readonly IProfileExtractor _profileExtractor = profileExtractor;
        private readonly IMapper _mapper = mapper;
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly IFrameValidator _frameValidator = frameValidator;
        public async Task<ArtifactDto> CreateArtifactAsync(CreateArtifactDto createArtifactDto, CancellationToken cancellationToken = default)
        {
            if (createArtifactDto.PhotoBytes is null || createArtifactDto.PhotoBytes.Length == 0)
                throw new ArgumentException("Fotoğraf boş olamaz.");

            
            var artifact = _mapper.Map<CeramicArtifact>(createArtifactDto);

            var extractedProfile = _profileExtractor.ExtractCeramicProfilePoints(createArtifactDto.PhotoBytes ,createArtifactDto.FieldOfView);
            var ceramicProfile = _calculatorService.Calculate(extractedProfile, artifact.ManualMeasures, artifact.InventoryCode, createArtifactDto.IsFlatBase);

            var generatedSvg = _svgGenerator.DrawSvg(ceramicProfile);
            if (string.IsNullOrWhiteSpace(generatedSvg))
                throw new InvalidOperationException("SVG çizimi oluşturulamadı.");

            artifact.SvgContent = generatedSvg;
            artifact.CalculatedMeasures = _mapper.Map<CalculatedArtifactMeasures>(ceramicProfile.CalculatedMeasures);

            
            var savedFile = await _fileStorageService.SavePhotoAsync(createArtifactDto.PhotoBytes, createArtifactDto.FileName, cancellationToken);

            artifact.OriginalPhotoPath = savedFile;

            try
            {
                _manager.CeramicRepository.Create(artifact);
                await _manager.SaveAsync(cancellationToken);
            }
            catch
            {
                _fileStorageService.DeletePhoto(savedFile);
                throw;
            }

            return _mapper.Map<ArtifactDto>(artifact);

        }

        public async Task DeleteArtifactAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _manager.CeramicRepository.GetByIdAsync(id, true,cancellationToken) ?? throw new InvalidOperationException("kayit bulunamadi");
            var filePath = entity.OriginalPhotoPath;

            _manager.CeramicRepository.Delete(entity);
            await _manager.SaveAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(filePath))
            {
                try
                {
                    _fileStorageService.DeletePhoto(filePath);
                } 
                catch 
                {
                    //log eklenecek
                }
                
            }
            
        }

        public async Task<IEnumerable<ArtifactListItemDto>> GetAllArtifactsAsync(CancellationToken cancellationToken = default)
        {
            var entities = await _manager.CeramicRepository.GetAllAsync(false, cancellationToken) ?? throw new InvalidOperationException("kayit bulunamadi");
            return _mapper.Map<IEnumerable<ArtifactListItemDto>>(entities);
        }

        public async Task<ArtifactDto?> GetArtifactByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _manager.CeramicRepository.GetByIdAsync(id, false, cancellationToken);

            if (entity is null)
                return null;

            return _mapper.Map<ArtifactDto>(entity);
        }

        public async Task<FrameValidationResultDto> ValidateFrameAsync(byte[] imageBytes, CancellationToken cancellationToken) =>
            await Task.Run(() => _frameValidator.ValidateFrame(imageBytes), cancellationToken);

    }
}
