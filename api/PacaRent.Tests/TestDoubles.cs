using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Services;

namespace PacaRent.Tests;

internal sealed class StaticOptionsMonitor<T>(T value) : Microsoft.Extensions.Options.IOptionsMonitor<T>
{
    public T CurrentValue { get; } = value;
    public T Get(string? name) => CurrentValue;
    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal sealed class NoOpDocuments : IDocumentStorageService
{
    public Task<string> SaveEncryptedAsync(Stream stream, string fileName, CancellationToken ct = default) =>
        Task.FromResult("ref");

    public Task<byte[]> ReadDecryptedAsync(string fileRef, CancellationToken ct = default) =>
        Task.FromResult(Array.Empty<byte>());
}

internal sealed class NoOpNotify : INotificationService
{
    public Task NotifyAsync(Guid userId, NotificationType type, string title, string body, CancellationToken ct = default) =>
        Task.CompletedTask;

    public Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Notification>>(Array.Empty<Notification>());

    public Task<bool> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default) =>
        Task.FromResult(true);
}
