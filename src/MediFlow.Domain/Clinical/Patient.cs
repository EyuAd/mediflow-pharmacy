namespace MediFlow.Domain.Clinical;

public sealed class Patient
{
    private static readonly HashSet<string> AllowedSexValues = new(StringComparer.Ordinal)
    {
        "Female", "Male", "Other", "Unknown",
    };

    private Patient() { }

    public Patient(Guid id, string? fullName, string? phone, string? sex, DateOnly? dateOfBirth, int? statedAgeYears, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Patient ID is required.", nameof(id));
        Id = id;
        SetDetails(fullName, phone, sex, dateOfBirth, statedAgeYears);
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public string? FullName { get; private set; }
    public string? Phone { get; private set; }
    public string? Sex { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public int? StatedAgeYears { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public void SetDetails(string? fullName, string? phone, string? sex, DateOnly? dateOfBirth, int? statedAgeYears)
    {
        var name = Optional(fullName, 160, "Patient name");
        var contact = Optional(phone, 40, "Phone");
        if (name is null && contact is null) throw new ArgumentException("Enter at least a patient name or phone number.");
        if (dateOfBirth.HasValue && statedAgeYears.HasValue) throw new ArgumentException("Use either date of birth or stated age, not both.");
        if (statedAgeYears is < 0 or > 150) throw new ArgumentOutOfRangeException(nameof(statedAgeYears), "Stated age must be between 0 and 150 years.");

        var normalizedSex = Optional(sex, 20, "Sex");
        if (normalizedSex is not null && !AllowedSexValues.Contains(normalizedSex)) throw new ArgumentException("Sex value is not valid.", nameof(sex));
        FullName = name;
        Phone = contact;
        Sex = normalizedSex;
        DateOfBirth = dateOfBirth;
        StatedAgeYears = statedAgeYears;
    }

    private static string? Optional(string? value, int maximum, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maximum) throw new ArgumentException($"{field} cannot exceed {maximum} characters.");
        return trimmed;
    }
}
