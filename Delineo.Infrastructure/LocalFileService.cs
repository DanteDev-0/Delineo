using Delineo.Core.Interface;
using Microsoft.Extensions.Configuration;
using System.Collections.Frozen;


namespace Delineo.Infrastructure
{
    public sealed class LocalFileService(IConfiguration configuration) : IFileStorageService
    {
        private readonly string _uploadPath = configuration["FileSettings:UploadPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads", "Images");
        private static readonly FrozenSet<string> _allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        const int MaxFileSizeBytes = 20 * 1024 * 1024;
        public void DeletePhoto(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return;

            var rootPath = Path.GetFullPath(_uploadPath);
            
            if (!rootPath.EndsWith(Path.DirectorySeparatorChar))
                rootPath += Path.DirectorySeparatorChar;

            var fullPath = Path.GetFullPath(Path.Combine(rootPath, filePath));

            if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                return;

            if (File.Exists(fullPath))
                File.Delete(fullPath);

        }

        public async Task<string> SavePhotoAsync(byte[] imageBytes, string fileName, CancellationToken ct = default)
        {
            if (imageBytes is null || imageBytes.Length > MaxFileSizeBytes || imageBytes.Length == 0)
                throw new ArgumentException("buyuk dosya veya gecersiz");

            var fileExtension = Path.GetExtension(fileName)?.ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(fileExtension) || !_allowedExtensions.Contains(fileExtension))
                throw new ArgumentException("gecersiz dosya uzantisi");

            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}"; 
            
            if (!Directory.Exists(_uploadPath))
                Directory.CreateDirectory(_uploadPath);

            var filePath = Path.Combine(_uploadPath, uniqueFileName);

            try 
            {
                await File.WriteAllBytesAsync(filePath, imageBytes, ct);
            } 
            catch 
            {
                if (File.Exists(filePath))
                    File.Delete(filePath);
                throw;
            } 

            return uniqueFileName;
        }
    }
}
