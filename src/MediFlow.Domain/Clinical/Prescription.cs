namespace MediFlow.Domain.Clinical;

public sealed class Prescription
{
    private Prescription() { }

    public Prescription(Guid id, Guid? patientId, string? prescriptionNumber, DateOnly? prescriptionDate, string? prescriberName, string? institution, string? notes, Guid createdByUserId, DateTime createdAtUtc)
    {
        if (id == Guid.Empty || createdByUserId == Guid.Empty) throw new ArgumentException("Prescription identity is incomplete.");
        Id = id;
        PatientId = patientId;
        PrescriptionNumber = Optional(prescriptionNumber, 100, "Prescription number");
        PrescriptionDate = prescriptionDate;
        PrescriberName = Optional(prescriberName, 160, "Prescriber name");
        Institution = Optional(institution, 200, "Institution");
        Notes = Optional(notes, 2000, "Notes");
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid? PatientId { get; private set; }
    public Patient? Patient { get; private set; }
    public string? PrescriptionNumber { get; private set; }
    public DateOnly? PrescriptionDate { get; private set; }
    public string? PrescriberName { get; private set; }
    public string? Institution { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private static string? Optional(string? value, int maximum, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maximum) throw new ArgumentException($"{field} cannot exceed {maximum} characters.");
        return trimmed;
    }
}
