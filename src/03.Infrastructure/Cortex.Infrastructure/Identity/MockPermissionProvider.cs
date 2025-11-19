using Cortex.Domain.Entities;
using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;
using System.Text.Json;

namespace Cortex.Infrastructure.Identity;

/// <summary>
/// Mock implementation of permission provider using users.json
/// Simulates Entra ID for Phase 1
/// </summary>
public class MockPermissionProvider : IPermissionProvider
{
    private readonly string _usersFilePath;
    private List<User>? _cachedUsers;

    public MockPermissionProvider(string usersFilePath = "users.json")
    {
        _usersFilePath = usersFilePath;
    }

    public async Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        // In Phase 1, we'll use a hardcoded admin user
        // Phase 2 will use WindowsIdentity or actual authentication
        var users = await LoadUsersAsync(cancellationToken);
        return users.FirstOrDefault(u => u.Username == "admin");
    }

    public async Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var users = await LoadUsersAsync(cancellationToken);
        return users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    }

    public Task<List<string>> GetFilePermissionsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        // For Phase 1, derive permissions from filename or default to all groups
        // Phase 2 will read Windows ACLs

        var fileName = Path.GetFileNameWithoutExtension(filePath).ToLowerInvariant();

        // Simple heuristic: if filename contains certain keywords, restrict access
        if (fileName.Contains("salary") || fileName.Contains("payroll") || fileName.Contains("hr"))
        {
            // Allow Employees to access salary data - LLM will filter to show only their own info
            return Task.FromResult(new List<string> { "HR", "Managers", "Admin", "Employees" });
        }

        if (fileName.Contains("confidential") || fileName.Contains("private"))
        {
            return Task.FromResult(new List<string> { "Managers", "Admin" });
        }

        // Default: accessible by all employees
        return Task.FromResult(new List<string> { "Employees", "Managers", "HR", "Admin" });
    }

    private async Task<List<User>> LoadUsersAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedUsers != null)
        {
            return _cachedUsers;
        }

        if (!File.Exists(_usersFilePath))
        {
            // Return default admin user if file doesn't exist
            _cachedUsers = new List<User>
            {
                new User
                {
                    Username = "admin",
                    Title = "System Administrator",
                    Groups = new List<string> { "Admin", "Managers", "HR", "Employees" },
                    Roles = new List<UserRole> { UserRole.Admin }
                }
            };
            return _cachedUsers;
        }

        var json = await File.ReadAllTextAsync(_usersFilePath, cancellationToken);
        var users = JsonSerializer.Deserialize<List<User>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<User>();

        // Derive roles from groups
        foreach (var user in users)
        {
            user.Roles = DeriveRoles(user.Groups);
        }

        _cachedUsers = users;
        return _cachedUsers;
    }

    private List<UserRole> DeriveRoles(List<string> groups)
    {
        var roles = new List<UserRole>();

        foreach (var group in groups)
        {
            var role = group.ToLowerInvariant() switch
            {
                "admin" => UserRole.Admin,
                "managers" => UserRole.Manager,
                "hr" => UserRole.HR_Manager,
                "employees" => UserRole.Employee,
                "interns" => UserRole.Intern,
                _ => UserRole.Employee
            };

            if (!roles.Contains(role))
            {
                roles.Add(role);
            }
        }

        return roles;
    }
}
