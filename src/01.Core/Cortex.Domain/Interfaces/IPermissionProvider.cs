using Cortex.Domain.Entities;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for providing identity and permission services
/// </summary>
public interface IPermissionProvider
{
    Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    Task<List<string>> GetFilePermissionsAsync(string filePath, CancellationToken cancellationToken = default);
    Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default);
}
