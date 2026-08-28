using EnterpriseCommerce.Application.DTOs.Auth;
using EnterpriseCommerce.Application.Validators.Auth;

namespace EnterpriseCommerce.Tests.Unit.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _sut = new();

    private static RegisterRequest ValidRequest(string password) => new()
    {
        Email = "jane.doe@example.com",
        Password = password,
        FirstName = "Jane",
        LastName = "Doe"
    };

    [Theory]
    [InlineData("Password1")]
    [InlineData("Str0ngPass!")]
    public async Task Validate_PasswordMeetsAllComplexityRules_Succeeds(string password)
    {
        var result = await _sut.ValidateAsync(ValidRequest(password));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("short1A", "Password must be at least 8 characters long.")]
    [InlineData("alllowercase1", "Password must contain at least one uppercase letter.")]
    [InlineData("ALLUPPERCASE1", "Password must contain at least one lowercase letter.")]
    [InlineData("NoDigitsHere", "Password must contain at least one digit.")]
    public async Task Validate_PasswordMissingComplexityRule_FailsWithExpectedMessage(string password, string expectedMessage)
    {
        var result = await _sut.ValidateAsync(ValidRequest(password));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password) && e.ErrorMessage == expectedMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public async Task Validate_InvalidEmail_Fails(string email)
    {
        var request = ValidRequest("Password1");
        var result = await _sut.ValidateAsync(new RegisterRequest
        {
            Email = email,
            Password = request.Password,
            FirstName = request.FirstName,
            LastName = request.LastName
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Email));
    }
}
