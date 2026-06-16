using System.Linq.Expressions;
using MoveMind.DAO.Data;
using Microsoft.EntityFrameworkCore;

namespace MoveMind.DAO.IRepository
{
    public interface IRepository<TContext, TEntity>
        where TContext : DbContext
        where TEntity : class
    {
        Task<TEntity?> ObterPorIdAsync<TId>(TId id, bool noTracking = true, CancellationToken cancellationToken = default);

        Task<TEntity?> PrimeiroOuPadraoAsync(
            Expression<Func<TEntity, bool>> filter,
            bool noTracking = true,
            CancellationToken cancellationToken = default);

        Task<TEntity[]> ObterTodosAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            bool noTracking = true,
            CancellationToken cancellationToken = default);

        Task<T[]> SelecionarAsync<T>(
            Expression<Func<TEntity, T>> selector,
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            bool noTracking = true,
            CancellationToken cancellationToken = default);

        Task<bool> ExisteAsync(Expression<Func<TEntity, bool>> filter, CancellationToken cancellationToken = default);

        Task<int> ContarAsync(Expression<Func<TEntity, bool>>? filter = null, CancellationToken cancellationToken = default);

        Task AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task AdicionarTodosAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

        void Atualizar(TEntity entity);

        void Remover(TEntity entity);

        Task RemoverPorIdAsync<TId>(TId id, CancellationToken cancellationToken = default);

        IQueryable<TEntity> Query(bool noTracking = false);

        TContext GetContext();

        Task<int> SalvarAsync(CancellationToken cancellationToken = default);
    }

    public interface IRepository<TEntity> : IRepository<ApplicationDbContext, TEntity>
        where TEntity : class
    {
    }
}
