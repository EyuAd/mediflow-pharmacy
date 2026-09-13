using MediFlow.Application.Auditing;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Auditing;

public sealed class AuditService(MediFlowDbContext dbContext) : IAuditService
{
    public async Task<IReadOnlyCollection<AuditEntrySummary>> ListAsync(string? search, DateOnly? startDate, DateOnly? endDate, CancellationToken cancellationToken)
    {
        if (startDate.HasValue && endDate.HasValue && endDate < startDate) throw new ArgumentException("Audit end date cannot be before the start date.");
        var query = from audit in dbContext.AuditEvents.AsNoTracking()
                    join user in dbContext.Users on audit.ActorUserId equals user.Id into users
                    from user in users.DefaultIfEmpty()
                    select new { Audit = audit, ActorName = user == null ? "System" : user.FullName };
        var timeZone = ResolvePharmacyTimeZone();
        if (startDate.HasValue) { var startUtc = TimeZoneInfo.ConvertTimeToUtc(startDate.Value.ToDateTime(TimeOnly.MinValue), timeZone); query = query.Where(item => item.Audit.OccurredAtUtc >= startUtc); }
        if (endDate.HasValue) { var endUtc = TimeZoneInfo.ConvertTimeToUtc(endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone); query = query.Where(item => item.Audit.OccurredAtUtc < endUtc); }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Audit.Action, $"%{term}%") ||
                EF.Functions.ILike(item.Audit.EntityType, $"%{term}%") || EF.Functions.ILike(item.ActorName, $"%{term}%") ||
                (item.Audit.Reason != null && EF.Functions.ILike(item.Audit.Reason, $"%{term}%")));
        }
        return await query.OrderByDescending(item => item.Audit.OccurredAtUtc).Take(500)
            .Select(item => new AuditEntrySummary(item.Audit.Id, item.Audit.ActorUserId, item.ActorName, item.Audit.Action,
                item.Audit.EntityType, item.Audit.EntityId, item.Audit.Reason, item.Audit.OccurredAtUtc)).ToListAsync(cancellationToken);
    }

    private static TimeZoneInfo ResolvePharmacyTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa"); }
    }
}
