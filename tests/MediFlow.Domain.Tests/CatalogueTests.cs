using MediFlow.Domain.Catalogue;

namespace MediFlow.Domain.Tests;

public sealed class CatalogueTests
{
    [Fact]
    public void CosmeticStoresProductDetailsAndUsesNoPrescription()
    {
        var product = new Medicine(Guid.NewGuid(), Guid.NewGuid(), "Body lotion", null, null,
            "Lotion", "Bottle", false, 5, UtcNow, "12345678", "Cosmetic", " Example ", "200 ml", "Natural");
        Assert.Equal("Cosmetic", product.ProductKind);
        Assert.Equal("Example", product.Brand);
        Assert.Equal("200 ml", product.Size);
        Assert.Equal("Natural", product.Shade);
        Assert.False(product.RequiresPrescription);
        Assert.Throws<ArgumentException>(() => product.SetDetails("Body lotion", null, null, "Lotion", "Bottle", true, 5));
    }

    [Theory]
    [InlineData("Cosmetic", true)]
    [InlineData("Invalid", false)]
    public void RejectsInvalidCosmeticRules(string kind, bool prescription)
    {
        Assert.Throws<ArgumentException>(() => new Medicine(Guid.NewGuid(), Guid.NewGuid(), "Body lotion", null, null,
            "Lotion", "Bottle", prescription, 5, UtcNow, null, kind));
    }

    private static readonly DateTime UtcNow = new(2026, 9, 13, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CategoryNormalizesNameForDuplicateDetection()
    {
        var category = new MedicineCategory(Guid.NewGuid(), "  Antibiotics  ", null, UtcNow);

        Assert.Equal("Antibiotics", category.Name);
        Assert.Equal("ANTIBIOTICS", category.NormalizedName);
    }

    [Fact]
    public void MedicineRejectsNegativeReorderLevel()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Medicine(
            Guid.NewGuid(), Guid.NewGuid(), "Amoxicillin", "Amoxicillin", "500 mg",
            "Capsule", "Capsule", true, -1, UtcNow));

        Assert.Contains("cannot be negative", exception.Message);
    }

    [Fact]
    public void MedicineCanBeDeactivatedWithoutBeingDeleted()
    {
        var medicine = new Medicine(
            Guid.NewGuid(), Guid.NewGuid(), "Paracetamol", null, "500 mg",
            "Tablet", "Tablet", false, 20, UtcNow);

        medicine.SetActive(false);

        Assert.False(medicine.IsActive);
        Assert.NotEqual(Guid.Empty, medicine.Id);
    }

    [Fact]
    public void MedicineTrimsAndStoresScannerBarcode()
    {
        var medicine = new Medicine(
            Guid.NewGuid(), Guid.NewGuid(), "Paracetamol", null, "500 mg",
            "Tablet", "Tablet", false, 20, UtcNow, "  8901234567890  ");

        Assert.Equal("8901234567890", medicine.Barcode);
    }

    [Fact]
    public void MedicineRejectsControlCharactersInBarcode()
    {
        var exception = Assert.Throws<ArgumentException>(() => new Medicine(
            Guid.NewGuid(), Guid.NewGuid(), "Paracetamol", null, "500 mg",
            "Tablet", "Tablet", false, 20, UtcNow, "ABC\n1234"));

        Assert.Contains("control characters", exception.Message);
    }
}
