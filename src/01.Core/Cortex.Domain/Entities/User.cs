using Cortex.Domain.Enums;

namespace Cortex.Domain.Entities;

/// <summary>
/// Represents a user in the Cortex system with role-based permissions
/// </summary>
public class User
{
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> Groups { get; set; } = new();

    /// <summary>
    /// Derived roles for permission filtering
    /// </summary>
    public List<UserRole> Roles { get; set; } = new();
}
