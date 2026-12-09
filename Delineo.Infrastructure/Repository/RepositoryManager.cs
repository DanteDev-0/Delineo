using Delineo.Core.Interface;

namespace Delineo.Infrastructure.Repository
{
    public class RepositoryManager : IRepositoryManager
    {
        private readonly RepositoryContext _context;

        private readonly Lazy<ICeramicRepository> _ceramicRepository;
        public RepositoryManager(RepositoryContext context)
        {
            _context = context;
            _ceramicRepository = new Lazy<ICeramicRepository>(() => new CeramicRepository(_context));

        }
        public ICeramicRepository CeramicRepository => _ceramicRepository.Value;

        public Task SaveAsync(CancellationToken cancellationToken = default) => _context.SaveChangesAsync(cancellationToken);
        
    }
}
