using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using MyERP.Application.Abstractions;
using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Behaviors;
using MyERP.Application.Common;
using MyERP.Domain.Enums;

namespace MyERP.UnitTests.Behaviors;

public class IdempotencyBehaviorTests
{
    private sealed record FakeCommand(Guid IdempotencyKey, string Name = "a") : IIdempotentCommand;

    private sealed record NonIdempotentCommand(string Name = "a");

    private static string Hash<T>(T request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    private sealed class InMemoryStore : IIdempotencyStore
    {
        private readonly Dictionary<(Guid Key, string Scope), string> _stored = [];

        public Task<string?> FindRequestHashAsync(Guid key, string scope, CancellationToken cancellationToken) =>
            Task.FromResult(_stored.TryGetValue((key, scope), out var hash) ? hash : null);

        public void Register(Guid key, string scope, string requestHash) =>
            _stored[(key, scope)] = requestHash;

        public void Discard(Guid key, string scope) =>
            _stored.Remove((key, scope));
    }

    private sealed class TwinCommitStore : IIdempotencyStore
    {
        public string? CommittedHash { get; set; }
        public string? ExpectedHash { get; set; }

        public Task<string?> FindRequestHashAsync(Guid key, string scope, CancellationToken cancellationToken) =>
            Task.FromResult(CommittedHash);

        public void Register(Guid key, string scope, string requestHash)
        {
        }

        public void Discard(Guid key, string scope) => CommittedHash = ExpectedHash;
    }

    [Fact]
    public async Task NonIdempotentRequest_PassesThrough()
    {
        var behavior = new IdempotencyBehavior<NonIdempotentCommand, Result>(new InMemoryStore());
        var called = false;

        var result = await behavior.Handle(
            new NonIdempotentCommand(),
            _ => { called = true; return Task.FromResult(Result.Success()); },
            default);

        Assert.True(called);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task EmptyKey_IsRejectedWithoutRunningHandler()
    {
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(new InMemoryStore());
        var called = false;

        var result = await behavior.Handle(
            new FakeCommand(Guid.Empty),
            _ => { called = true; return Task.FromResult(Result.Success()); },
            default);

        Assert.False(called);
        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    [Fact]
    public async Task FirstUse_RunsHandlerAndStoresKey()
    {
        var store = new InMemoryStore();
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(store);
        var command = new FakeCommand(Guid.NewGuid(), "a");

        var result = await behavior.Handle(
            command, _ => Task.FromResult(Result.Success()), default);

        Assert.True(result.Succeeded);
        Assert.NotNull(await store.FindRequestHashAsync(
            command.IdempotencyKey, nameof(FakeCommand), default));
    }

    [Fact]
    public async Task RepeatWithSameData_ReturnsSuccessWithoutRunningHandler()
    {
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(new InMemoryStore());
        var command = new FakeCommand(Guid.NewGuid(), "a");
        var calls = 0;
        RequestHandlerDelegate<Result> next =
            _ => { calls++; return Task.FromResult(Result.Success()); };

        await behavior.Handle(command, next, default);
        var second = await behavior.Handle(command, next, default);

        Assert.True(second.Succeeded);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RepeatWithDifferentData_ReturnsConflict()
    {
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(new InMemoryStore());
        var key = Guid.NewGuid();
        var calls = 0;
        RequestHandlerDelegate<Result> next =
            _ => { calls++; return Task.FromResult(Result.Success()); };

        await behavior.Handle(new FakeCommand(key, "a"), next, default);
        var second = await behavior.Handle(new FakeCommand(key, "b"), next, default);

        Assert.False(second.Succeeded);
        Assert.Equal(ErrorKind.Conflict, second.Kind);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task FailedCommand_DiscardsKeySoItCanBeRetried()
    {
        var store = new InMemoryStore();
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(store);
        var command = new FakeCommand(Guid.NewGuid(), "a");
        var calls = 0;
        RequestHandlerDelegate<Result> failing =
            _ => { calls++; return Task.FromResult(Result.Failure("nope")); };

        await behavior.Handle(command, failing, default);
        Assert.Null(await store.FindRequestHashAsync(
            command.IdempotencyKey, nameof(FakeCommand), default));

        await behavior.Handle(command, failing, default);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task GenuineException_IsRethrown()
    {
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(new InMemoryStore());
        var command = new FakeCommand(Guid.NewGuid(), "a");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => behavior.Handle(
                command,
                _ => throw new InvalidOperationException("boom"),
                default));
    }

    [Fact]
    public async Task ExceptionAfterTwinCommitted_IsTreatedAsRepeat()
    {
        var store = new TwinCommitStore();
        var behavior = new IdempotencyBehavior<FakeCommand, Result>(store);
        var command = new FakeCommand(Guid.NewGuid(), "a");
        store.ExpectedHash = Hash(command);

        var result = await behavior.Handle(
            command,
            _ => throw new InvalidOperationException("race"),
            default);

        Assert.True(result.Succeeded);
    }
}
