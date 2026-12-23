using System;
using System.Threading.Tasks;
using LittleHours.Application.UseCases.Companion;
using Xunit;

namespace LittleHours.Application.Tests.Companion;

public sealed class CompanionProfileManagementUseCaseTests
{
    private readonly FakeCompanionProfileRepository _repository = new();

    [Fact]
    public async Task GetOrCreateAsync_ShouldCreateDefaultCompanion()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        var profile = await useCase.GetOrCreateAsync();

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal("Milo", profile.Name);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task GetOrCreateAsync_ShouldReturnExistingCompanion()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        var first = await useCase.GetOrCreateAsync();
        var second = await useCase.GetOrCreateAsync();

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Name, second.Name);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_ShouldPersistUpdatedName()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        var original = await useCase.GetOrCreateAsync();

        var renamed = await useCase.RenameAsync("  Luna  ");

        Assert.Equal(original.Id, renamed.Id);
        Assert.Equal("Luna", renamed.Name);
        Assert.Equal("Luna", _repository.Profile!.Name.Value);
        Assert.Equal(2, _repository.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_ShouldNotSaveUnchangedName()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        await useCase.GetOrCreateAsync();

        var result = await useCase.RenameAsync(" Milo ");

        Assert.Equal("Milo", result.Name);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_ShouldRejectInvalidName()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        await useCase.GetOrCreateAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => useCase.RenameAsync("   "));

        Assert.Equal("Milo", _repository.Profile!.Name.Value);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_ShouldRequireExistingProfile()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.RenameAsync("Luna"));

        Assert.Null(_repository.Profile);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task GetOrCreateAsync_ShouldRestoreRenamedCompanion()
    {
        var useCase =
            new CompanionProfileManagementUseCase(_repository);

        await useCase.GetOrCreateAsync();

        var renamed = await useCase.RenameAsync("Luna");

        var anotherUseCase =
            new CompanionProfileManagementUseCase(_repository);

        var restored = await anotherUseCase.GetOrCreateAsync();

        Assert.Equal(renamed.Id, restored.Id);
        Assert.Equal("Luna", restored.Name);
        Assert.Equal(2, _repository.SaveCount);
    }
}
