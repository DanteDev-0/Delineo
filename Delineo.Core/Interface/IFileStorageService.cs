namespace Delineo.Core.Interface
{
    public interface IFileStorageService
    {
        Task<string> SavePhotoAsync(byte[] imageBytes, string fileName, CancellationToken ct = default);
        void DeletePhoto(string filePath);
    }
}
