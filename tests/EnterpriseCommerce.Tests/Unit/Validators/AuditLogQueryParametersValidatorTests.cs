using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Application.Validators.Audit;

namespace EnterpriseCommerce.Tests.Unit.Validators;

public class AuditLogQueryParametersValidatorTests
{
    private readonly AuditLogQueryParametersValidator _sut = new();

    [Fact]
    public async Task Validate_FromBeforeTo_Succeeds()
    {
        var now = DateTimeOffset.UtcNow;
        var result = await _sut.ValidateAsync(new AuditLogQueryParameters { From = now.AddDays(-7), To = now });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_FromAfterTo_Fails()
    {
        var now = DateTimeOffset.UtcNow;
        var result = await _sut.ValidateAsync(new AuditLogQueryParameters { From = now, To = now.AddDays(-7) });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == nameof(AuditLogQueryParameters.From) &&
            e.ErrorMessage == "from must be less than or equal to to.");
    }

    [Fact]
    public async Task Validate_OnlyFromProvided_Succeeds()
    {
        var result = await _sut.ValidateAsync(new AuditLogQueryParameters { From = DateTimeOffset.UtcNow });

        Assert.True(result.IsValid);
    }
}
