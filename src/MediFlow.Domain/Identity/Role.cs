namespace MediFlow.Domain.Identity;

public sealed class Role
{
    private Role()
    {
    }

    public Role(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ICollection<RolePermissionGrant> RolePermissions { get; private set; } = [];
}
