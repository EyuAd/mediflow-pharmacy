namespace MediFlow.Domain.Identity;

public sealed class PermissionGrant
{
    private PermissionGrant()
    {
    }

    public PermissionGrant(Guid id, string code)
    {
        Id = id;
        Code = code;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public ICollection<RolePermissionGrant> RolePermissions { get; private set; } = [];
}
