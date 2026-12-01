using Base.Contracts.DTO;

namespace Base.Application;

/// <summary>
/// Passes domain entities through unchanged. Used by the domain-only service variants, whose application model is
/// the domain entity itself, so callers never have to write or register a pass-through mapper.
/// </summary>
/// <typeparam name="TDomainEntity">The domain entity type.</typeparam>
/// <typeparam name="TKey">The identifier type of the entity.</typeparam>
internal sealed class DomainIdentityMapper<TDomainEntity, TKey> : IMapper<TDomainEntity, TDomainEntity, TKey>
    where TDomainEntity : class
    where TKey : IEquatable<TKey>
{
    internal static readonly DomainIdentityMapper<TDomainEntity, TKey> Instance = new();

    public TDomainEntity? Map(TDomainEntity? entity) => entity;

    public IEnumerable<TDomainEntity>? Map(IEnumerable<TDomainEntity>? entities) => entities;
}
