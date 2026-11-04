using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxYear.Models;
using Nullref.TaxApp.TaxEngine;
using Nullref.TaxApp.TaxEngine.Rules;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxYear.Services;

public interface ITaxYearService
{
    [QueryMethod]
    Task<TaxYearModel> Get(int taxYear);
}

[ScopedLifetime]
public class TaxYearService : ServiceBase, ITaxYearService
{
    private readonly ITaxYearRulesProvider _rulesProvider;

    public TaxYearService(IServiceConfiguration serviceConfiguration, ITaxYearRulesProvider rulesProvider)
        : base(serviceConfiguration)
    {
        _rulesProvider = rulesProvider.ThrowIfArgumentNull();
    }

    public Task<TaxYearModel> Get(int taxYear)
    {
        TaxYearRules rules;
        try
        {
            rules = _rulesProvider.Get(taxYear);
        }
        catch (ReturnInputException)
        {
            throw new EntityNotFoundException("TaxYear");
        }

        return Task.FromResult(new TaxYearModel
        {
            TaxYear = rules.TaxYear,
            IsFinal = rules.Status == "final",
            StandardDeductionSingle = rules.StandardDeduction.Single,
            StandardDeductionMarriedFilingJointly = rules.StandardDeduction.MarriedFilingJointly,
            StandardDeductionHeadOfHousehold = rules.StandardDeduction.HeadOfHousehold,
            SeniorAge = rules.AdditionalStandardDeduction.SeniorAge,
            CharitableCapSingle = rules.Charitable.Cap.Single,
            CharitableCapMarriedFilingJointly = rules.Charitable.Cap.MarriedFilingJointly,
            ChildTaxCreditPerChild = rules.ChildTaxCredit.CreditPerChild,
        });
    }
}
