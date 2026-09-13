using MediFlow.Domain.Catalogue;

namespace MediFlow.Domain.Clinical;

public sealed class PrescriptionItem
{
    private PrescriptionItem() { }

    public PrescriptionItem(Guid id, Guid prescriptionId, Guid medicineId, string medicineNameSnapshot, string? dosage, string? frequency, string? duration, string? instructions)
    {
        if (id == Guid.Empty || prescriptionId == Guid.Empty || medicineId == Guid.Empty) throw new ArgumentException("Prescription item identity is incomplete.");
        if (string.IsNullOrWhiteSpace(medicineNameSnapshot)) throw new ArgumentException("Medicine name snapshot is required.", nameof(medicineNameSnapshot));
        Id = id;
        PrescriptionId = prescriptionId;
        MedicineId = medicineId;
        MedicineNameSnapshot = medicineNameSnapshot.Trim();
        Dosage = Optional(dosage, 200, "Dosage");
        Frequency = Optional(frequency, 200, "Frequency");
        Duration = Optional(duration, 200, "Duration");
        Instructions = Optional(instructions, 1000, "Instructions");
    }

    public Guid Id { get; private set; }
    public Guid PrescriptionId { get; private set; }
    public Prescription Prescription { get; private set; } = null!;
    public Guid MedicineId { get; private set; }
    public Medicine Medicine { get; private set; } = null!;
    public string MedicineNameSnapshot { get; private set; } = string.Empty;
    public string? Dosage { get; private set; }
    public string? Frequency { get; private set; }
    public string? Duration { get; private set; }
    public string? Instructions { get; private set; }

    private static string? Optional(string? value, int maximum, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maximum) throw new ArgumentException($"{field} cannot exceed {maximum} characters.");
        return trimmed;
    }
}
