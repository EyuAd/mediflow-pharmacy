namespace MediFlow.Infrastructure.Persistence;

internal static class SeedIds
{
    internal static readonly Guid AdminRole = Guid.Parse("11111111-1111-1111-1111-111111111111");
    internal static readonly Guid PharmacistRole = Guid.Parse("22222222-2222-2222-2222-222222222222");
    internal static readonly Guid CashierRole = Guid.Parse("33333333-3333-3333-3333-333333333333");

    internal static readonly IReadOnlyDictionary<string, Guid> Permissions = new Dictionary<string, Guid>(StringComparer.Ordinal)
    {
        ["users.manage"] = Guid.Parse("a0000000-0000-0000-0000-000000000001"),
        ["catalogue.manage"] = Guid.Parse("a0000000-0000-0000-0000-000000000002"),
        ["stock.view"] = Guid.Parse("a0000000-0000-0000-0000-000000000003"),
        ["stock.adjust"] = Guid.Parse("a0000000-0000-0000-0000-000000000004"),
        ["sales.prepare"] = Guid.Parse("a0000000-0000-0000-0000-000000000005"),
        ["sales.submit"] = Guid.Parse("a0000000-0000-0000-0000-000000000006"),
        ["prescriptions.override_warning"] = Guid.Parse("a0000000-0000-0000-0000-000000000007"),
        ["payments.receive"] = Guid.Parse("a0000000-0000-0000-0000-000000000008"),
        ["reports.financial.view"] = Guid.Parse("a0000000-0000-0000-0000-000000000009"),
        ["audit.view"] = Guid.Parse("a0000000-0000-0000-0000-000000000010"),
        ["backup.create"] = Guid.Parse("a0000000-0000-0000-0000-000000000011"),
        ["backup.restore"] = Guid.Parse("a0000000-0000-0000-0000-000000000012"),
        ["purchases.manage"] = Guid.Parse("a0000000-0000-0000-0000-000000000013"),
        ["patients.manage"] = Guid.Parse("a0000000-0000-0000-0000-000000000014"),
        ["prescriptions.manage"] = Guid.Parse("a0000000-0000-0000-0000-000000000015"),
        ["returns.approve"] = Guid.Parse("a0000000-0000-0000-0000-000000000016"),
        ["returns.execute"] = Guid.Parse("a0000000-0000-0000-0000-000000000017"),
    };
}
