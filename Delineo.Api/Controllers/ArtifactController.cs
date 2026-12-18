using Delineo.Api.ApiRequestModel;
using Delineo.Core.Dto;
using Delineo.Core.Interface;
using Delineo.Api.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Delineo.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ArtifactController(IServiceManager serviceManager) : ControllerBase
    {
        private readonly IServiceManager _serviceManager = serviceManager;
        
        [HttpPost]
        [EnableRateLimiting(RateLimitingExtension.UploadPolicy)]
        [RequestSizeLimit(22 * 1024 * 1024)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreateArtifact([FromForm] CreateArtifactRequest request, CancellationToken cancellationToken)
        {
            if (request.Photo is null || request.Photo.Length == 0)
                return BadRequest("Gecersiz veya 20 MB sınırını asan foto");

            using var memoryStream = new MemoryStream();
            await request.Photo.CopyToAsync(memoryStream, cancellationToken);
            
            var createDto = new CreateArtifactDto
            {
                InventoryCode = request.InventoryCode,
                RimThicknessMm = request.RimThicknessMm,
                BellyThicknessMm = request.BellyThicknessMm,
                NeckThicknessMm = request.NeckThicknessMm,
                InnerHeightMm = request.InnerHeightMm,
                PhotoBytes = memoryStream.ToArray(),
                FileName = request.Photo.FileName
            };

            var result = await _serviceManager.ArtifactService.CreateArtifactAsync(createDto, cancellationToken);
            return CreatedAtAction(nameof(GetArtifactById), new { id = result.Id }, result);
        }

        [HttpGet("{id:int}")]
        [EnableRateLimiting(RateLimitingExtension.ReadPolicy)]
        public async Task<IActionResult> GetArtifactById(int id, CancellationToken cancellationToken)
        {
            var artifact = await _serviceManager.ArtifactService.GetArtifactByIdAsync(id, cancellationToken);
            if (artifact is null)
                return NotFound();

            return Ok(artifact);
        }

        [HttpGet("{id}/svg")]
        [EnableRateLimiting(RateLimitingExtension.ReadPolicy)]
        public async Task<IActionResult> GetArtifactSvg(int id, CancellationToken cancellationToken)
        {
            var artifact = await _serviceManager.ArtifactService.GetArtifactByIdAsync(id, cancellationToken);
            if (artifact is null) return NotFound();

            return Content(artifact.SvgContent, "image/svg+xml");
        }
        
        [HttpGet]
        [EnableRateLimiting(RateLimitingExtension.ReadPolicy)]
        public async Task<IActionResult> GetAllArtifacts(CancellationToken cancellationToken)
        {
            var artifactList = await _serviceManager.ArtifactService.GetAllArtifactsAsync(cancellationToken);
            return Ok(artifactList);
        }

        [HttpPost("validate-frame")]
        [EnableRateLimiting(RateLimitingExtension.FramePolicy)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ValidateFrame(IFormFile photo, CancellationToken cancellationToken)
        {
            if (photo is null || photo.Length == 0)
                return Ok(new FrameValidationResultDto { IsValid = false, Message = "Görüntü alınamadı" });

            using var ms = new MemoryStream();
            await photo.CopyToAsync(ms, cancellationToken);

            var result = await _serviceManager.ArtifactService.ValidateFrameAsync(ms.ToArray(), cancellationToken);
            return Ok(result);
        }

    }
}
