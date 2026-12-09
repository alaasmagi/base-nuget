using Base.Contracts.Domain;
using Base.Contracts.DTO;
using Base.DataAccess.EF;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class RemoveAllByUserTests : IDisposable
{
    public class Note : IBaseEntity<Guid>, IBaseEntityUserId<Guid>, IBaseEntitySoftDelete
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public bool IsDeleted { get; set; }
    }

    public class Tag : IBaseEntity<Guid>
    {
        public Guid Id { get; set; }
    }

    private class TestDbContext(DbContextOptions options) : DbContext(options)
    {
        public DbSet<Note> Notes => Set<Note>();
        public DbSet<Tag> Tags => Set<Tag>();
    }

    // Domain and database types are the same here, so mapping is the identity.
    private class IdentityMapper<T> : IMapper<T, T> where T : class
    {
        public T? Map(T? entity) => entity;
        public IEnumerable<T>? Map(IEnumerable<T>? entities) => entities;
    }

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly TestDbContext _dbContext;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();

    public RemoveAllByUserTests()
    {
        _connection.Open();
        _dbContext = new TestDbContext(new DbContextOptionsBuilder().UseSqlite(_connection).Options);
        _dbContext.Database.EnsureCreated();
        _dbContext.Notes.AddRange(
            new Note { Id = Guid.NewGuid(), UserId = _userId },
            new Note { Id = Guid.NewGuid(), UserId = _userId, IsDeleted = true },
            new Note { Id = Guid.NewGuid(), UserId = _otherUserId });
        _dbContext.SaveChanges();
        _dbContext.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task RemoveAllByUserAsync_StagesOnlyTheUsersRows()
    {
        var repository = new BaseRepository<Note, Note, IdentityMapper<Note>>(_dbContext, new IdentityMapper<Note>());

        var result = await repository.RemoveAllByUserAsync(_userId);

        Assert.True(result.Successful);
        Assert.Equal(2, result.Value);
        Assert.Equal(3, await _dbContext.Notes.CountAsync());

        await _dbContext.SaveChangesAsync();

        var remaining = await _dbContext.Notes.SingleAsync();
        Assert.Equal(_otherUserId, remaining.UserId);
    }

    [Fact]
    public async Task RemoveAllByUserAsync_SoftDeleteRepository_AlsoRemovesSoftDeletedRows()
    {
        var repository = new BaseRepositorySoftDelete<Note, Note, IdentityMapper<Note>>(_dbContext, new IdentityMapper<Note>());

        var result = await repository.RemoveAllByUserAsync(_userId);
        await _dbContext.SaveChangesAsync();

        Assert.Equal(2, result.Value);
        Assert.False(await _dbContext.Notes.AnyAsync(note => note.UserId == _userId));
    }

    [Fact]
    public async Task RemoveAllByUserAsync_DefaultUserId_Throws()
    {
        var repository = new BaseRepository<Note, Note, IdentityMapper<Note>>(_dbContext, new IdentityMapper<Note>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.RemoveAllByUserAsync(Guid.Empty));
    }

    [Fact]
    public async Task RemoveAllByUserAsync_EntityNotUserOwned_Throws()
    {
        var repository = new BaseRepository<Tag, Tag, IdentityMapper<Tag>>(_dbContext, new IdentityMapper<Tag>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.RemoveAllByUserAsync(_userId));
    }
}
