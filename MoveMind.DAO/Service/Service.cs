using MoveMind.DAO.IRepository;
using MoveMind.DAO.IService;

namespace MoveMind.DAO.Service
{
    public class Service<TEntity> : IService<TEntity>
        where TEntity : class
    {
        protected readonly IRepository<TEntity> _repository;

        public Service(IRepository<TEntity> repository)
        {
            _repository = repository;
        }

        public virtual Task<TEntity?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return _repository.ObterPorIdAsync(id, cancellationToken: cancellationToken);
        }

        public virtual Task<TEntity[]> ObterTodosAsync(CancellationToken cancellationToken = default)
        {
            return _repository.ObterTodosAsync(cancellationToken: cancellationToken);
        }

        public virtual async Task<TEntity> AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            await _repository.AdicionarAsync(entity, cancellationToken);
            await _repository.SalvarAsync(cancellationToken);

            return entity;
        }

        public virtual async Task<TEntity> EditarAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            _repository.Atualizar(entity);
            await _repository.SalvarAsync(cancellationToken);

            return entity;
        }

        public virtual async Task DeletarAsync(int id, CancellationToken cancellationToken = default)
        {
            await _repository.RemoverPorIdAsync(id, cancellationToken);
            await _repository.SalvarAsync(cancellationToken);
        }
    }
}
