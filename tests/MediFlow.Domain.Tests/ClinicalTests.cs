using MediFlow.Domain.Clinical;

namespace MediFlow.Domain.Tests;

public sealed class ClinicalTests
{
    [Fact]
    public void PatientRequiresAtLeastOneIdentifier()
    {
        Assert.Throws<ArgumentException>(() => new Patient(
            Guid.NewGuid(), null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void PatientCannotUseBirthDateAndStatedAgeTogether()
    {
        Assert.Throws<ArgumentException>(() => new Patient(
            Guid.NewGuid(), "Test Patient", null, null, new DateOnly(1990, 1, 1), 36, DateTime.UtcNow));
    }

    [Fact]
    public void PrescriptionItemSnapshotsMedicineName()
    {
        var item = new PrescriptionItem(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " Amoxicillin 500 mg ",
            "1 capsule", "Twice daily", "7 days", null);

        Assert.Equal("Amoxicillin 500 mg", item.MedicineNameSnapshot);
    }
}
