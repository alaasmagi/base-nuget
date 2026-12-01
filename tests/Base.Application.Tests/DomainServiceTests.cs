using Base.Application;
using Base.Contracts.DataAccess;
using Base.Contracts.Domain;
using Base.Contracts.DTO;
using Base.DTO;
using Xunit;

public class DomainServiceTests
{
    public class Item : IBaseEntity<Guid>, IBaseEntitySoftDelete
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    private sealed class FakeUow : IBaseUow
    {
        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync()
        {
            Saves++;
            return Task.FromResult(1);
        }

        public Task<IMethodResponse<int>> TrySaveChangesAsync() =>
            Task.FromResult<IMethodResponse<int>>(MethodResponse<int>.Success(1));
    }

    // In-memory repository that hands out the stored instances, so tests can see that the service does not copy them.
    private sealed class FakeRepository : IBaseRepositorySoftDelete<Item>
    {
        public Dictionary<Guid, Item> Items { get; } = [];

        private static IMethodResponse<T> Ok<T>(T value) => MethodResponse<T>.Success(value);

        private IMethodResponse<Item> Find(Guid id, bool includeSoftDeleted) =>
            Items.TryGetValue(id, out var item) && (includeSoftDeleted || !item.IsDeleted)
                ? Ok(item)
                : MethodResponse<Item>.Failure(new Error(ErrorDefaults.Codes.NotFound, ErrorDefaults.Messages.NotFound));

        public Task<IMethodResponse<IEnumerable<Item>>> GetAllAsync(Guid actor = default) => GetAllAsync(false, actor);
        public Task<IMethodResponse<IEnumerable<Item>>> GetAllAsync(bool includeSoftDeleted = false, Guid actor = default) =>
            Task.FromResult(Ok<IEnumerable<Item>>(Items.Values.Where(i => includeSoftDeleted || !i.IsDeleted).ToList()));
        public Task<IMethodResponse<IEnumerable<Item>>> GetAllByPageAsync(int pageNr, int pageSize, Guid actor = default) =>
            GetAllAsync(false, actor);
        public Task<IMethodResponse<IEnumerable<Item>>> GetAllByPageAsync(int pageNr, int pageSize, bool includeSoftDeleted = false,
            Guid actor = default) => GetAllAsync(includeSoftDeleted, actor);
        public Task<IMethodResponse<int>> GetCountAsync(Guid actor = default) => Task.FromResult(Ok(Items.Count));
        public Task<IMethodResponse<int>> GetCountAsync(bool includeSoftDeleted = false, Guid actor = default) =>
            Task.FromResult(Ok(Items.Count));
        public Task<IMethodResponse<bool>> ExistsAsync(Guid id, Guid actor = default) => Task.FromResult(Ok(Items.ContainsKey(id)));
        public Task<IMethodResponse<bool>> ExistsAsync(Guid id, bool includeSoftDeleted = false, Guid actor = default) =>
            Task.FromResult(Ok(Find(id, includeSoftDeleted).Successful));
        public Task<IMethodResponse<Item>> GetByIdAsync(Guid id, Guid actor = default) => Task.FromResult(Find(id, false));
        public Task<IMethodResponse<Item>> GetByIdAsync(Guid id, bool includeSoftDeleted = false, Guid actor = default) =>
            Task.FromResult(Find(id, includeSoftDeleted));

        public Task<IMethodResponse<Item>> CreateAsync(Item entity, Guid actor = default)
        {
            Items[entity.Id] = entity;
            return Task.FromResult(Ok(entity));
        }

        public Task<IMethodResponse<Item>> UpdateAsync(Guid id, Item entity, string? expectedConcurrencyToken = default,
            Guid actor = default)
        {
            Items[id] = entity;
            return Task.FromResult(Ok(entity));
        }

        public Task<IMethodResponse<bool>> RemoveAsync(Guid id, string? expectedConcurrencyToken = default, Guid actor = default) =>
            Task.FromResult(Ok(Items.Remove(id)));

        public Task<IMethodResponse<bool>> SoftDeleteAsync(Guid id, string? expectedConcurrencyToken = default, Guid actor = default)
        {
            Items[id].IsDeleted = true;
            return Task.FromResult(Ok(true));
        }

        public Task<IMethodResponse<Item>> RestoreAsync(Guid id, string? expectedConcurrencyToken = default, Guid actor = default)
        {
            Items[id].IsDeleted = false;
            return Task.FromResult(Ok(Items[id]));
        }
    }

    private class ItemService(IBaseUow uow, FakeRepository repository) : BaseService<Item, FakeRepository>(uow, repository);

    private class SoftDeleteItemService(IBaseUow uow, FakeRepository repository)
        : BaseServiceSoftDelete<Item, FakeRepository>(uow, repository);

    [Fact]
    public async Task DomainService_PassesDomainEntitiesThroughAndCommitsWrites()
    {
        var uow = new FakeUow();
        var repository = new FakeRepository();
        var service = new ItemService(uow, repository);
        var item = new Item { Id = Guid.NewGuid(), Name = "first" };

        var created = await service.CreateAsync(item);
        item.Name = "renamed";
        var updated = await service.UpdateAsync(item.Id, item);
        var loaded = await service.GetByIdAsync(item.Id);
        var all = await service.GetAllAsync();
        var removed = await service.RemoveAsync(item.Id);

        Assert.Same(item, created.Value);
        Assert.Same(item, updated.Value);
        Assert.Same(item, loaded.Value);
        Assert.Same(item, Assert.Single(all.Value!));
        Assert.True(removed.Value);
        Assert.Equal(3, uow.Saves);
    }

    [Fact]
    public async Task DomainService_ReportsRepositoryFailures()
    {
        var service = new ItemService(new FakeUow(), new FakeRepository());

        var missing = await service.GetByIdAsync(Guid.NewGuid());

        Assert.False(missing.Successful);
        Assert.Equal(ErrorDefaults.Codes.NotFound, missing.Error!.Code);
    }

    [Fact]
    public async Task SoftDeleteDomainService_SoftDeletesAndRestoresTheSameInstance()
    {
        var uow = new FakeUow();
        var repository = new FakeRepository();
        var service = new SoftDeleteItemService(uow, repository);
        var item = new Item { Id = Guid.NewGuid(), Name = "kept" };
        await service.CreateAsync(item);

        var deleted = await service.SoftDeleteAsync(item.Id);
        var hidden = await service.GetByIdAsync(item.Id);
        var withDeleted = await service.GetByIdAsync(item.Id, includeSoftDeleted: true);
        var restored = await service.RestoreAsync(item.Id);

        Assert.True(deleted.Value);
        Assert.False(hidden.Successful);
        Assert.Same(item, withDeleted.Value);
        Assert.Same(item, restored.Value);
        Assert.False(item.IsDeleted);
    }
}
