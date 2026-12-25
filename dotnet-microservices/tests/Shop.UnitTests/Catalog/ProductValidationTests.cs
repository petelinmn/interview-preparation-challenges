using Shop.Catalog.Domain;

namespace Shop.UnitTests.Catalog;

public class ProductValidationTests
{
    [Fact]
    public void ValidInput_HasNoErrors() => Assert.Empty(ProductValidation.Validate("SKU-1", "Чайник", 19.99m, 5));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void EmptySku_IsInvalid(string? sku) => Assert.Contains("sku", ProductValidation.Validate(sku, "n", 1m, 0).Keys);

    [Fact]
    public void TooLongName_IsInvalid() =>
        Assert.Contains("name", ProductValidation.Validate("s", new string('x', 201), 1m, 0).Keys);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.005)]
    public void BadPrice_IsInvalid(double price) =>
        Assert.Contains("price", ProductValidation.Validate("s", "n", (decimal)price, 0).Keys);

    [Fact]
    public void NegativeStock_IsInvalid() => Assert.Contains("stock", ProductValidation.Validate("s", "n", 1m, -1).Keys);

    [Fact]
    public void ManyProblems_AreAllReported() => Assert.Equal(4, ProductValidation.Validate("", "", 0, -1).Count);
}
