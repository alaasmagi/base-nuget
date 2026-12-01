using Base.Contracts.DataAccess;
using Base.Contracts.Domain;

namespace Base.Application;

/// <summary>
/// Provides a reusable base implementation for soft-delete-aware application services that work on domain entities
/// directly, with <see cref="Guid"/> identifiers and actors. No service mapper is needed.
/// </summary>
/// <typeparam name="TDomainEntity">The domain entity type exposed by the service and used by the repository.</typeparam>
/// <typeparam name="TRepository">The soft-delete-aware repository type used to access persisted entities.</typeparam>
public class BaseServiceSoftDelete<TDomainEntity, TRepository> : BaseServiceSoftDelete<TDomainEntity, TRepository, Guid, Guid>
    where TDomainEntity : class, IBaseEntity<Guid>, IBaseEntitySoftDelete
    where TRepository : class, IBaseRepositorySoftDelete<TDomainEntity, Guid, Guid>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BaseServiceSoftDelete{TDomainEntity, TRepository}"/> class.
    /// </summary>
    /// <param name="serviceUow">The unit of work used to persist changes.</param>
    /// <param name="serviceRepository">The soft-delete-aware repository used to access entities.</param>
    public BaseServiceSoftDelete(IBaseUow serviceUow, TRepository serviceRepository)
        : base(serviceUow, serviceRepository)
    {
    }
}

/// <summary>
/// Provides a reusable base implementation for soft-delete-aware application services that work on domain entities
/// directly. It behaves exactly like
/// <see cref="BaseServiceSoftDelete{TEntity, TDomainEntity, TRepository, TKey, TActor}"/> with the domain entity as
/// the application model, and supplies the pass-through mapper itself.
/// </summary>
/// <typeparam name="TDomainEntity">The domain entity type exposed by the service and used by the repository.</typeparam>
/// <typeparam name="TRepository">The soft-delete-aware repository type used to access persisted entities.</typeparam>
/// <typeparam name="TKey">The identifier type of the entity.</typeparam>
/// <typeparam name="TActor">The identifier type of the actor used to scope or stamp service operations.</typeparam>
public class BaseServiceSoftDelete<TDomainEntity, TRepository, TKey, TActor>
    : BaseServiceSoftDelete<TDomainEntity, TDomainEntity, TRepository, TKey, TActor>
    where TDomainEntity : class, IBaseEntity<TKey>, IBaseEntitySoftDelete
    where TRepository : class, IBaseRepositorySoftDelete<TDomainEntity, TKey, TActor>
    where TKey : IEquatable<TKey>
    where TActor : IEquatable<TActor>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BaseServiceSoftDelete{TDomainEntity, TRepository, TKey, TActor}"/>
    /// class.
    /// </summary>
    /// <param name="serviceUow">The unit of work used to persist changes.</param>
    /// <param name="serviceRepository">The soft-delete-aware repository used to access entities.</param>
    public BaseServiceSoftDelete(IBaseUow serviceUow, TRepository serviceRepository)
        : base(serviceUow, serviceRepository, DomainIdentityMapper<TDomainEntity, TKey>.Instance)
    {
    }
}
