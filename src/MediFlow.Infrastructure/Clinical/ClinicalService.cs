using MediFlow.Application.Clinical;
using MediFlow.Domain.Auditing;
using MediFlow.Domain.Clinical;
using MediFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediFlow.Infrastructure.Clinical;

public sealed class ClinicalService(MediFlowDbContext dbContext, TimeProvider timeProvider) : IClinicalService
{
    public async Task<IReadOnlyCollection<PatientSummary>> ListPatientsAsync(string? search, CancellationToken cancellationToken)
    {
        var query = dbContext.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                (item.FullName != null && EF.Functions.ILike(item.FullName, $"%{term}%")) ||
                (item.Phone != null && EF.Functions.ILike(item.Phone, $"%{term}%")));
        }

        return await query.OrderByDescending(item => item.CreatedAtUtc).Take(100)
            .Select(item => new PatientSummary(
                item.Id, item.FullName, item.Phone, item.Sex, item.DateOfBirth, item.StatedAgeYears, item.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<PatientSummary> CreatePatientAsync(SavePatientRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (request.DateOfBirth > DateOnly.FromDateTime(utcNow)) throw new ArgumentException("Date of birth cannot be in the future.");
        var patient = new Patient(Guid.NewGuid(), request.FullName, request.Phone, request.Sex, request.DateOfBirth, request.StatedAgeYears, utcNow);
        dbContext.Patients.Add(patient);
        AddAudit(actorUserId, "patient.created", "Patient", patient.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPatientSummary(patient);
    }

    public async Task<IReadOnlyCollection<PrescriptionSummary>> ListPrescriptionsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Prescriptions.AsNoTracking()
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(100)
            .Select(item => new PrescriptionSummary(
                item.Id, item.PatientId, item.Patient == null ? null : item.Patient.FullName,
                item.PrescriptionNumber, item.PrescriptionDate, item.PrescriberName, item.Institution,
                item.CreatedAtUtc, dbContext.PrescriptionItems.Count(line => line.PrescriptionId == item.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<PrescriptionDetails> GetPrescriptionAsync(Guid prescriptionId, CancellationToken cancellationToken)
    {
        var prescription = await dbContext.Prescriptions.AsNoTracking()
            .Where(item => item.Id == prescriptionId)
            .Select(item => new
            {
                Summary = new PrescriptionSummary(
                    item.Id, item.PatientId, item.Patient == null ? null : item.Patient.FullName,
                    item.PrescriptionNumber, item.PrescriptionDate, item.PrescriberName, item.Institution,
                    item.CreatedAtUtc, dbContext.PrescriptionItems.Count(line => line.PrescriptionId == item.Id)),
                item.Notes,
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Prescription was not found.");
        var items = await dbContext.PrescriptionItems.AsNoTracking()
            .Where(item => item.PrescriptionId == prescriptionId)
            .OrderBy(item => item.MedicineNameSnapshot)
            .Select(item => new PrescriptionItemSummary(
                item.Id, item.MedicineId, item.MedicineNameSnapshot, item.Dosage, item.Frequency,
                item.Duration, item.Instructions, item.Medicine.RequiresPrescription))
            .ToListAsync(cancellationToken);
        return new PrescriptionDetails(prescription.Summary, prescription.Notes, items);
    }

    public async Task<PrescriptionDetails> CreatePrescriptionAsync(CreatePrescriptionRequest request, Guid actorUserId, CancellationToken cancellationToken)
    {
        if (request.Items.Count is < 1 or > 50) throw new ArgumentException("A prescription must contain 1 to 50 medicine items.");
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(utcNow);
        if (request.PrescriptionDate > today) throw new ArgumentException("Prescription date cannot be in the future.");
        if (request.PatientId.HasValue && !await dbContext.Patients.AnyAsync(item => item.Id == request.PatientId, cancellationToken))
        {
            throw new ArgumentException("Selected patient was not found.");
        }

        var medicineIds = request.Items.Select(item => item.MedicineId).Distinct().ToArray();
        var medicines = await dbContext.Medicines.AsNoTracking()
            .Where(item => medicineIds.Contains(item.Id) && item.IsActive)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (medicineIds.Length != medicines.Count) throw new ArgumentException("Every prescription item must reference an active medicine.");

        var prescription = new Prescription(
            Guid.NewGuid(), request.PatientId, request.PrescriptionNumber, request.PrescriptionDate,
            request.PrescriberName, request.Institution, request.Notes, actorUserId, utcNow);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.Prescriptions.Add(prescription);
        foreach (var requestItem in request.Items)
        {
            var medicine = medicines[requestItem.MedicineId];
            dbContext.PrescriptionItems.Add(new PrescriptionItem(
                Guid.NewGuid(), prescription.Id, medicine.Id, medicine.Name, requestItem.Dosage,
                requestItem.Frequency, requestItem.Duration, requestItem.Instructions));
        }

        AddAudit(actorUserId, "prescription.created", "Prescription", prescription.Id, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetPrescriptionAsync(prescription.Id, cancellationToken);
    }

    private static PatientSummary ToPatientSummary(Patient item) => new(
        item.Id, item.FullName, item.Phone, item.Sex, item.DateOfBirth, item.StatedAgeYears, item.CreatedAtUtc);

    private void AddAudit(Guid actorUserId, string action, string entityType, Guid entityId, DateTime utcNow)
    {
        dbContext.AuditEvents.Add(new AuditEvent(Guid.NewGuid(), actorUserId, action, entityType, entityId.ToString(), null, utcNow));
    }
}
