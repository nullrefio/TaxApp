using System.ComponentModel.DataAnnotations;
using Nullref.TaxApp.DataStorage.Entity;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Xunit;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

/// <summary>
/// The context validates every entity on save, so a column the wizard fills in later must accept an empty string. The
/// in-memory harness does not run that validation, which is how a return could not be created against a real database.
/// </summary>
public class BlankUntilLaterValidationTests
{
    private static List<string> FailedMembers(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results.SelectMany(r => r.MemberNames).ToList();
    }

    [Fact]
    public void A_new_return_needs_no_address_yet()
    {
        var failed = FailedMembers(new TaxReturn());

        Assert.DoesNotContain(nameof(TaxReturn.AddressLine1), failed);
        Assert.DoesNotContain(nameof(TaxReturn.City), failed);
        Assert.DoesNotContain(nameof(TaxReturn.PostalCode), failed);
    }

    [Fact]
    public void A_filer_without_an_hsa_can_be_saved()
        => Assert.DoesNotContain(nameof(Filer.HsaMonthlyCoverage), FailedMembers(new Filer()));

    [Theory]
    [InlineData(1940)]
    [InlineData(1988)]
    [InlineData(2025)]
    public void A_birth_date_in_an_ordinary_lifetime_is_accepted(int year)
    {
        var date = new NodaTime.LocalDate(year, 6, 1);

        Assert.DoesNotContain("DateOfBirth", FailedMembers(new FilerWriteModel { DateOfBirth = date }));
        Assert.DoesNotContain("DateOfBirth", FailedMembers(new DependentWriteModel { DateOfBirth = date }));
    }
}
