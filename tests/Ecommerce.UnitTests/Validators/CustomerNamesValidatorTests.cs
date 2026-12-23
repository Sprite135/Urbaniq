using Ecommerce.Application.DTOs.Address;
using Ecommerce.Application.DTOs.Identity;
using Ecommerce.Application.Validators.Address;
using Ecommerce.Application.Validators.Identity;

namespace Ecommerce.UnitTests.Validators;

public class CustomerNamesValidatorTests
{
    [Theory]
    [InlineData("María José Muñoz", "Jesús María")]
    [InlineData("Víctor Henry Cuba Cruz", "Trujillo")]
    public void Address_AcceptsNamesAndPlacesWithAccents(string name, string place)
    {
        var result = new CreateAddressRequestValidator().Validate(new CreateAddressRequestDto
        {
            FullName = name, Place = place, PhoneNumber = "939810000",
            Department = "Lima", Province = "Lima", District = "Jesús María",
            HouseName = "Dirección de prueba 123", Reference = "Prueba", LandMark = "Prueba"
        });
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Register_AcceptsFullNameLongerThanTwentyCharacters()
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequestDto
        {
            Name = "Jesús Sebastián Cumpa Torres", Email = "prueba@example.invalid", Password = "Audit2026!Test"
        });
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }
}
