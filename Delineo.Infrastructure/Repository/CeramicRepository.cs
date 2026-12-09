using Delineo.Core.Interface;
using Delineo.Core.Model;
using Microsoft.EntityFrameworkCore;


namespace Delineo.Infrastructure.Repository
{
    public class CeramicRepository(RepositoryContext context) : RepositoryBase<CeramicArtifact>(context), ICeramicRepository
    {
        public Task<bool> ExistsByInventoryCodeAsync(string inventoryCode, CancellationToken ct = default) =>
            FindByCondition(x => x.InventoryCode == inventoryCode, trackChanges: false)
                .AnyAsync(ct);

        public Task<List<CeramicArtifact>> GetAllAsync(bool trackChanges, CancellationToken ct = default) =>
            FindAll(trackChanges).OrderByDescending(c => c.CreatedAt).ToListAsync(ct);

        public Task<CeramicArtifact?> GetByIdAsync(int id, bool trackChanges, CancellationToken ct = default) =>
            FindByCondition(c => c.Id == id, trackChanges).FirstOrDefaultAsync(ct);

        public Task<CeramicArtifact?> GetByInventoryCodeAsync(string inventoryCode, bool trackChanges, CancellationToken ct = default)=>
            FindByCondition( x=> x.InventoryCode == inventoryCode, trackChanges).FirstOrDefaultAsync(ct);
    }
}
