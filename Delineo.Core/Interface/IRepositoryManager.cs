namespace Delineo.Core.Interface
{
    public interface IRepositoryManager
    {
        ICeramicRepository CeramicRepository { get; }
        Task SaveAsync(CancellationToken cancellationToken = default);
    }
}
