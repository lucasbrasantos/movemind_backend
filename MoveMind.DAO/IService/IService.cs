namespace MoveMind.DAO.IService
{
    public interface IService<TEntity>
        where TEntity : class
    {
        Task<TEntity?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);

        Task<TEntity[]> ObterTodosAsync(CancellationToken cancellationToken = default);

        Task<TEntity> AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task<TEntity> EditarAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task DeletarAsync(int id, CancellationToken cancellationToken = default);
    }
}
