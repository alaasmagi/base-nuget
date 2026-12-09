using Base.Contracts.DTO;

namespace Base.Contracts.DataAccess;

/// <summary>
/// Defines a contract for removing every row a user owns, using <see cref="Guid"/> as the user identifier type.
/// </summary>
public interface IBaseRepositoryUserData : IBaseRepositoryUserData<Guid>
{
}

/// <summary>
/// Defines a contract for removing every row a user owns, e.g. when the user account is deleted.
/// </summary>
/// <typeparam name="TActor">The identifier type of the user.</typeparam>
public interface IBaseRepositoryUserData<TActor>
    where TActor : IEquatable<TActor>
{
    /// <summary>
    /// Stages the permanent removal of every entity owned by the user, including soft-deleted ones.
    /// </summary>
    /// <param name="userId">The identifier of the user whose entities are removed.</param>
    /// <returns>
    /// A task that resolves to the operation result containing the number of entities staged for removal.
    /// </returns>
    Task<IMethodResponse<int>> RemoveAllByUserAsync(TActor userId);
}
