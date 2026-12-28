using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;
using Nullref.TaxApp.Forms.W2Import;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;

public interface IW2ImportService
{
    /// <summary>
    /// Reads what a W-2 PDF says and returns it for the person to confirm. Nothing is saved and the Social Security number is removed: the website creates the return from the
    /// confirmed values through the ordinary return endpoints. A file that is not a readable W-2 is a 422 whose message is safe to show.
    /// </summary>
    [QueryMethod]
    Task<ParsedW2> Parse(W2UploadModel upload);
}

/// <summary>
/// Wraps the PDF parser. The document and the values read from it (SSN included) are never logged or stored, and error messages never
/// repeat them.
/// </summary>
[ScopedLifetime]
public class W2ImportService : ServiceBase, IW2ImportService
{
    /// <summary>Real W-2s are well under 1 MB; the limit only has to stop abuse.</summary>
    public const int MaxUploadBytes = 5_000_000;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    private readonly IW2Parser _parser;

    public W2ImportService(IServiceConfiguration serviceConfiguration, IW2Parser parser)
        : base(serviceConfiguration)
    {
        _parser = parser.ThrowIfArgumentNull();
    }

    /// <summary>
    /// The Social Security number is read by the parser but never leaves this service: the website shows it as asterisks and the
    /// filer types it themselves on the print step. Dropping it here means no endpoint, log or database row can ever hold it.
    /// </summary>
    internal static ParsedW2 WithoutSsn(ParsedW2 parsed) => new()
    {
        TaxYear = parsed.TaxYear,
        Employee = new ParsedW2Employee
        {
            FirstName = parsed.Employee.FirstName,
            MiddleInitial = parsed.Employee.MiddleInitial,
            LastName = parsed.Employee.LastName,
            Ssn = null,
            SsnLast4 = null,
            AddressLine1 = parsed.Employee.AddressLine1,
            City = parsed.Employee.City,
            State = parsed.Employee.State,
            PostalCode = parsed.Employee.PostalCode,
        },
        Employer = parsed.Employer,
        Box1Wages = parsed.Box1Wages,
        Box2FederalTaxWithheld = parsed.Box2FederalTaxWithheld,
        Box3SocialSecurityWages = parsed.Box3SocialSecurityWages,
        Box4SocialSecurityTaxWithheld = parsed.Box4SocialSecurityTaxWithheld,
        Box5MedicareWages = parsed.Box5MedicareWages,
        Box6MedicareTaxWithheld = parsed.Box6MedicareTaxWithheld,
        Box7SocialSecurityTips = parsed.Box7SocialSecurityTips,
        Box8AllocatedTips = parsed.Box8AllocatedTips,
        Box10DependentCareBenefits = parsed.Box10DependentCareBenefits,
        Box12Entries = parsed.Box12Entries,
        IsStatutoryEmployee = parsed.IsStatutoryEmployee,
        HasRetirementPlan = parsed.HasRetirementPlan,
        HasThirdPartySickPay = parsed.HasThirdPartySickPay,
        Warnings = parsed.Warnings,
    };

    public Task<ParsedW2> Parse(W2UploadModel upload)
    {
        upload.ThrowIfArgumentNull();

        if (upload.Content.Length == 0)
            ModelErrorCollection.ThrowError("Choose a W-2 PDF to upload.");
        if (upload.Content.Length > MaxUploadBytes)
            ModelErrorCollection.ThrowError("That file is too large. A W-2 PDF is normally under 1 MB.");
        if (!upload.Content.AsSpan().StartsWith(PdfSignature))
            ModelErrorCollection.ThrowError("That file is not a PDF. Upload the W-2 PDF from your employer or payroll provider.");

        try
        {
            using var stream = new MemoryStream(upload.Content, writable: false);
            return Task.FromResult(WithoutSsn(_parser.Parse(stream)));
        }
        catch (W2ParseException e)
        {
            ModelErrorCollection.ThrowError(e.Message);
            throw;
        }
    }
}
