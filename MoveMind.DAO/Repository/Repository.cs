using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.IRepository;
using System.Linq.Expressions;

namespace MoveMind.DAO.Repository
{
    public class Repository<TContext, TEntity> : IRepository<TContext, TEntity>
        where TContext : DbContext
        where TEntity : class
    {
        protected readonly TContext _context;

        public Repository(TContext context)
        {
            _context = context;
        }

        public virtual async Task<TEntity?> ObterPorIdAsync<TId>(TId id, bool noTracking = true, CancellationToken cancellationToken = default)
        {
            var keyProperty = typeof(TEntity).GetProperty("Id");

            if (keyProperty is null)
            {
                throw new InvalidOperationException($"A entidade {typeof(TEntity).Name} nao possui uma propriedade Id.");
            }

            if (keyProperty.PropertyType != typeof(TId))
            {
                throw new InvalidOperationException($"O tipo do Id ({typeof(TId).Name}) nao corresponde ao tipo esperado ({keyProperty.PropertyType.Name}).");
            }

            var query = Query(noTracking);

            return await query.FirstOrDefaultAsync(e => EF.Property<TId>(e, "Id")!.Equals(id), cancellationToken);
        }

        public virtual async Task<TEntity?> PrimeiroOuPadraoAsync(
            Expression<Func<TEntity, bool>> filter,
            bool noTracking = true,
            CancellationToken cancellationToken = default)
        {
            return await Query(noTracking).FirstOrDefaultAsync(filter, cancellationToken);
        }

        public virtual async Task<TEntity[]> ObterTodosAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            bool noTracking = true,
            CancellationToken cancellationToken = default)
        {
            var query = Query(noTracking);

            if (filter is not null) query = query.Where(filter);
            if (orderBy is not null) query = orderBy(query);

            return await query.ToArrayAsync(cancellationToken);
        }

        public virtual async Task<T[]> SelecionarAsync<T>(
            Expression<Func<TEntity, T>> selector,
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            bool noTracking = true,
            CancellationToken cancellationToken = default)
        {
            var query = Query(noTracking);

            if (filter is not null) query = query.Where(filter);
            if (orderBy is not null) query = orderBy(query);

            return await query.Select(selector).ToArrayAsync(cancellationToken);
        }

        public virtual async Task<bool> ExisteAsync(Expression<Func<TEntity, bool>> filter, CancellationToken cancellationToken = default)
        {
            return await Query(true).AnyAsync(filter, cancellationToken);
        }

        public virtual async Task<int> ContarAsync(Expression<Func<TEntity, bool>>? filter = null, CancellationToken cancellationToken = default)
        {
            var query = Query(true);

            if (filter is not null) query = query.Where(filter);

            return await query.CountAsync(cancellationToken);
        }

        public virtual async Task AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            await _context.Set<TEntity>().AddAsync(entity, cancellationToken);
        }

        public virtual async Task AdicionarTodosAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            await _context.Set<TEntity>().AddRangeAsync(entities, cancellationToken);
        }

        public virtual void Atualizar(TEntity entity)
        {
            _context.Entry(entity).State = EntityState.Modified;
        }

        public virtual void Remover(TEntity entity)
        {
            _context.Set<TEntity>().Remove(entity);
        }

        public virtual async Task RemoverPorIdAsync<TId>(TId id, CancellationToken cancellationToken = default)
        {
            var entity = await ObterPorIdAsync(id, noTracking: false, cancellationToken);

            if (entity is not null)
            {
                Remover(entity);
            }
        }

        public virtual IQueryable<TEntity> Query(bool noTracking = false)
        {
            var query = _context.Set<TEntity>().AsQueryable();

            return noTracking ? query.AsNoTracking() : query;
        }

        public TContext GetContext()
        {
            return _context;
        }

        public Task<int> SalvarAsync(CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }
    }

    public class Repository<TEntity> : Repository<ApplicationDbContext, TEntity>, IRepository<TEntity>
        where TEntity : class
    {
        public Repository(ApplicationDbContext context) : base(context)
        {
        }
    }
}
