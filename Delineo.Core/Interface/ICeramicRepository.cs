using Delineo.Core.Model;

namespace Delineo.Core.Interface
{
    public interface ICeramicRepository
    {
        Task<List<CeramicArtifact>> GetAllAsync(bool trackChanges, CancellationToken ct = default);
        Task<CeramicArtifact?> GetByIdAsync(int id, bool trackChanges, CancellationToken ct = default);
        Task<CeramicArtifact?> GetByInventoryCodeAsync(string inventoryCode, bool trackChanges, CancellationToken ct = default);
        Task<bool> ExistsByInventoryCodeAsync(string inventoryCode, CancellationToken ct = default);
        void Create(CeramicArtifact entity);
        void Update(CeramicArtifact entity);
        void Delete(CeramicArtifact entity);

    }
}
