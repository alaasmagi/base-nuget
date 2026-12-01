using Base.Contracts.DataAccess;
using Base.Contracts.Domain;

namespace Base.Application;

/// <summary>
/// Provides a reusable base implementation for application services that work on domain entities directly, with
/// <see cref="Guid"/> identifiers and actors. No service mapper is needed: the service exposes the repository's domain
/// entity type.
/// </summary>
/// <typeparam name="TDomainEntity">The domain entity type exposed by the service and used by the repository.</typeparam>
/// <typeparam name="TRepository">The repository type used to access persisted entities.</typeparam>
public class BaseService<TDomainEntity, TRepository> : BaseService<TDomainEntity, TRepository, Guid, Guid>
    where TDomainEntity : class, IBaseEntity<Guid>
    where TRepository : class, IBaseRepository<TDomainEntity, Guid, Guid>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BaseService{TDomainEntity, TRepository}"/> class.
    /// </summary>
    /// <param name="serviceUow">The unit of work used to persist changes.</param>
    /// <param name="serviceRepository">The repository used to access entities.</param>
    public BaseService(IBaseUow serviceUow, TRepository serviceRepository)
        : base(serviceUow, serviceRepository)
    {
    }
}

/// <summary>
/// Provides a reusable base implementation for application services that work on domain entities directly. It behaves
/// exactly like <see cref="BaseService{TEntity, TDomainEntity, TRepository, TKey, TActor}"/> with the domain entity as
/// the application model, and supplies the pass-through mapper itself.
/// </summary>
/// <typeparam name="TDomainEntity">The domain entity type exposed by the service and used by the repository.</typeparam>
/// <typeparam name="TRepository">The repository type used to access persisted entities.</typeparam>
/// <typeparam name="TKey">The identifier type of the entity.</typeparam>
/// <typeparam name="TActor">The identifier type of the actor used to scope or stamp service operations.</typeparam>
public class BaseService<TDomainEntity, TRepository, TKey, TActor>
    : BaseService<TDomainEntity, TDomainEntity, TRepository, TKey, TActor>
    where TDomainEntity : class, IBaseEntity<TKey>
    where TRepository : class, IBaseRepository<TDomainEntity, TKey, TActor>
    where TKey : IEquatable<TKey>
    where TActor : IEquatable<TActor>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BaseService{TDomainEntity, TRepository, TKey, TActor}"/> class.
    /// </summary>
    /// <param name="serviceUow">The unit of work used to persist changes.</param>
    /// <param name="serviceRepository">The repository used to access entities.</param>
    public BaseService(IBaseUow serviceUow, TRepository serviceRepository)
        : base(serviceUow, serviceRepository, DomainIdentityMapper<TDomainEntity, TKey>.Instance)
    {
    }
}
