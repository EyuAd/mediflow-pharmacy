namespace MediFlow.Application.Clinical;

public sealed record PatientSummary(Guid Id, string? FullName, string? Phone, string? Sex, DateOnly? DateOfBirth, int? StatedAgeYears, DateTime CreatedAtUtc);
public sealed record SavePatientRequest(string? FullName, string? Phone, string? Sex, DateOnly? DateOfBirth, int? StatedAgeYears);
public sealed record SavePrescriptionItemRequest(Guid MedicineId, string? Dosage, string? Frequency, string? Duration, string? Instructions);
public sealed record CreatePrescriptionRequest(Guid? PatientId, string? PrescriptionNumber, DateOnly? PrescriptionDate, string? PrescriberName, string? Institution, string? Notes, IReadOnlyCollection<SavePrescriptionItemRequest> Items);
public sealed record PrescriptionSummary(Guid Id, Guid? PatientId, string? PatientName, string? PrescriptionNumber, DateOnly? PrescriptionDate, string? PrescriberName, string? Institution, DateTime CreatedAtUtc, int ItemCount);
public sealed record PrescriptionDetails(PrescriptionSummary Prescription, string? Notes, IReadOnlyCollection<PrescriptionItemSummary> Items);
public sealed record PrescriptionItemSummary(Guid Id, Guid MedicineId, string MedicineName, string? Dosage, string? Frequency, string? Duration, string? Instructions, bool RequiresPrescription);
