using Cortex.Domain.Entities;
using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;

namespace Cortex.Infrastructure.Identity;

/// <summary>
/// Permission provider that reads real Windows ACLs from files
/// Maps Windows security groups to application groups
/// </summary>
public class WindowsAclPermissionProvider : IPermissionProvider
{
    private readonly string _usersFilePath;
    private List<User>? _cachedUsers;

    // Mapping of Windows group names to application groups
    private readonly Dictionary<string, string> _groupMapping = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Administrators", "Admin" },
        { "Domain Admins", "Admin" },
        { "Managers", "Managers" },
        { "HR", "HR" },
        { "HR Department", "HR" },
        { "Employees", "Employees" },
        { "Users", "Employees" },
        { "Domain Users", "Employees" },
        { "Interns", "Interns" }
    };

    public WindowsAclPermissionProvider(string usersFilePath = "users.json")
    {
        _usersFilePath = usersFilePath;
    }

    public async Task<User?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        // Get current Windows user
        var currentUser = WindowsIdentity.GetCurrent();
        var username = currentUser.Name.Split('\\').Last(); // Remove domain prefix

        var users = await LoadUsersAsync(cancellationToken);
        return users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            ?? users.FirstOrDefault(u => u.Username == "admin"); // Fallback to admin
    }

    public async Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var users = await LoadUsersAsync(cancellationToken);
        return users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    }

    public Task<List<string>> GetFilePermissionsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return Task.FromResult(new List<string>());
            }

            // Get file security information
            var fileInfo = new FileInfo(filePath);
            var fileSecurity = fileInfo.GetAccessControl();
            var accessRules = fileSecurity.GetAccessRules(true, true, typeof(SecurityIdentifier));

            var allowedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Process each access rule
            foreach (FileSystemAccessRule rule in accessRules)
            {
                // Only consider Allow rules with Read permissions
                if (rule.AccessControlType != AccessControlType.Allow)
                {
                    continue;
                }

                if (!HasReadPermission(rule.FileSystemRights))
                {
                    continue;
                }

                // Translate SID to group name
                try
                {
                    var sid = (SecurityIdentifier)rule.IdentityReference;
                    var account = sid.Translate(typeof(NTAccount));
                    var groupName = account.Value.Split('\\').Last(); // Remove domain prefix

                    // Map Windows group to application group
                    if (_groupMapping.TryGetValue(groupName, out var appGroup))
                    {
                        allowedGroups.Add(appGroup);
                    }
                    else if (groupName.Equals("Everyone", StringComparison.OrdinalIgnoreCase))
                    {
                        // Everyone means all employee groups
                        allowedGroups.Add("Employees");
                        allowedGroups.Add("Managers");
                        allowedGroups.Add("HR");
                        allowedGroups.Add("Admin");
                    }
                }
                catch
                {
                    // Skip groups we can't translate
                    continue;
                }
            }

            // If no groups found, default to all employees (fail-open for usability)
            if (allowedGroups.Count == 0)
            {
                allowedGroups.Add("Employees");
                allowedGroups.Add("Managers");
                allowedGroups.Add("HR");
                allowedGroups.Add("Admin");
            }

            return Task.FromResult(allowedGroups.ToList());
        }
        catch (Exception)
        {
            // On error, default to all employees (fail-open)
            return Task.FromResult(new List<string> { "Employees", "Managers", "HR", "Admin" });
        }
    }

    private bool HasReadPermission(FileSystemRights rights)
    {
        // Check if rights include any read-related permissions
        return (rights & (FileSystemRights.Read | FileSystemRights.ReadData | FileSystemRights.ReadAndExecute)) != 0;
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
