using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

public class CalculationExtensionsTests
{
    private static DateTime Utc(int y, int m, int d) => new(y, m, d, 0, 0, 0, DateTimeKind.Utc);

    private static DbEntity.TaxReturn JointReturn()
    {
        var spouse = new DbEntity.Filer { Role = FilerRoleConstants.Spouse, FirstName = "Jordan", LastName = "A", DateOfBirth = Utc(1992, 2, 3) };
        var primary = new DbEntity.Filer { Role = FilerRoleConstants.Primary, FirstName = "Avery", LastName = "A", DateOfBirth = Utc(1990, 6, 15), IsBlind = true };

        var spouseW2 = new DbEntity.W2 { FilerId = spouse.Id, Box1Wages = 20000, Box2FederalTaxWithheld = 1000 };
        var primaryW2 = new DbEntity.W2 { FilerId = primary.Id, Box1Wages = 60000, Box2FederalTaxWithheld = 5000 };
        primaryW2.W2Box12EntryList.Add(new DbEntity.W2Box12Entry { Code = Box12CodeConstants.TT, Amount = 800 });

        var taxReturn = new DbEntity.TaxReturn { TaxYear = 2026, FilingStatus = FilingStatusConstants.MarriedFilingJointly, CharitableCashGifts = 300 };
        // Added in the "wrong" order on purpose: the engine input must come out primary first.
        taxReturn.FilerList.Add(spouse);
        taxReturn.FilerList.Add(primary);
        taxReturn.W2List.Add(spouseW2);
        taxReturn.W2List.Add(primaryW2);
        taxReturn.DependentList.Add(new DbEntity.Dependent
        {
            FirstName = "Kid", DateOfBirth = Utc(2018, 3, 1), Relationship = DependentRelationshipConstants.Child,
            MonthsLivedWithFiler = 12, HasWorkValidSsn = true,
        });
        return taxReturn;
    }

    [Fact]
    public void ToEngineInput_orders_filers_and_w2s_primary_first_and_maps_every_field()
    {
        var input = JointReturn().ToEngineInput();

        Assert.Equal(2026, input.TaxYear);
        Assert.Equal(FilingStatusConstants.MarriedFilingJointly, input.FilingStatus);
        Assert.Equal([FilerRoleConstants.Primary, FilerRoleConstants.Spouse], input.Filers.Select(f => f.Role));
        Assert.True(input.Filers[0].IsBlind);
        Assert.Equal(new DateOnly(1990, 6, 15), input.Filers[0].DateOfBirth);
        Assert.Equal([FilerRoleConstants.Primary, FilerRoleConstants.Spouse], input.W2s.Select(w => w.FilerRole));
        Assert.Equal(60000m, input.W2s[0].Box1Wages);
        var entry = Assert.Single(input.W2s[0].Box12Entries);
        Assert.Equal(Box12CodeConstants.TT, entry.Code);
        Assert.Single(input.Dependents);
        Assert.Equal(300m, input.CharitableCashGifts);
    }

    [Fact]
    public void ToEngineInput_maps_retirement_savings_student_loan_and_credit_flags()
    {
        var taxReturn = JointReturn();
        taxReturn.StudentLoanInterest = 1800;
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        primary.TraditionalIraContribution = 4000;
        primary.RetirementDistributionsTestingPeriod = 250;
        primary.IsFullTimeStudent = true;
        taxReturn.W2List.Single(w => w.FilerId == primary.Id).IsRetirementPlan = true;
        var kid = taxReturn.DependentList.Single();
        kid.IsPermanentlyDisabled = true;
        kid.CouldBeClaimedByOther = true;

        var input = taxReturn.ToEngineInput();

        var saving = Assert.Single(input.RetirementSavings!);
        Assert.Equal(FilerRoleConstants.Primary, saving.Role);
        Assert.Equal(4000m, saving.TraditionalIraContribution);
        Assert.Equal(0m, saving.RothIraContribution);
        Assert.Equal(250m, saving.TestingPeriodDistributions);
        Assert.Equal(1800m, input.StudentLoanInterest);
        Assert.True(input.Filers[0].IsFullTimeStudent);
        Assert.True(input.Filers[0].HasWorkValidSsn);
        Assert.True(input.W2s[0].IsRetirementPlan);
        Assert.False(input.W2s[1].IsRetirementPlan);
        Assert.True(input.Dependents[0].IsPermanentlyDisabled);
        Assert.True(input.Dependents[0].CouldBeClaimedByOther);
    }

    [Fact]
    public void ToEngineInput_maps_education_and_dependent_care_only_when_there_are_expenses()
    {
        var taxReturn = JointReturn();
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        primary.EducationExpenses = 4000;
        primary.EducationTaxFreeAssistance = 500;
        primary.EducationClaimsAotc = true;
        var kid = taxReturn.DependentList.Single();
        kid.DependentCareExpenses = 2500;
        kid.EducationTaxFreeAssistance = 900; // assistance without expenses means no education claim

        var input = taxReturn.ToEngineInput();

        var education = input.Filers[0].Education;
        Assert.NotNull(education);
        Assert.Equal(4000m, education!.QualifiedExpenses);
        Assert.Equal(500m, education.TaxFreeAssistance);
        Assert.True(education.ClaimsAotc);
        Assert.Null(input.Filers[1].Education);
        Assert.Equal(2500m, input.Dependents[0].DependentCareExpenses);
        Assert.Null(input.Dependents[0].Education);
    }

    [Fact]
    public void ToEngineInput_maps_sales_and_capital_loss_carryovers()
    {
        var taxReturn = JointReturn();
        taxReturn.ShortTermCapitalLossCarryover = 1200;
        taxReturn.LongTermCapitalLossCarryover = 300;
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        taxReturn.IncomeDocumentList.Add(new DbEntity.IncomeDocument
        {
            FilerId = primary.Id, Kind = IncomeDocumentKindConstants.Sale, PayerName = "Broker",
            Proceeds = 9000, CostBasis = 4000, IsLongTerm = true, FederalTaxWithheld = 50, BasisReportedToIrs = true,
        });

        var input = taxReturn.ToEngineInput();

        var sale = Assert.Single(input.IncomeDocuments!.SalesOrNone);
        Assert.Equal(FilerRoleConstants.Primary, sale.Role);
        Assert.Equal(9000m, sale.Proceeds);
        Assert.Equal(4000m, sale.CostBasis);
        Assert.True(sale.IsLongTerm);
        Assert.Equal(50m, sale.FederalTaxWithheld);
        Assert.Equal(1200m, input.ShortTermCapitalLossCarryover);
        Assert.Equal(300m, input.LongTermCapitalLossCarryover);
    }

    [Fact]
    public void Input_hash_is_stable_and_changes_with_the_inputs_or_the_rules_version()
    {
        var first = JointReturn().ToEngineInput().ComputeInputHash("TaxYear2026");
        var again = JointReturn().ToEngineInput().ComputeInputHash("TaxYear2026");
        Assert.Equal(64, first.Length);
        Assert.Equal(first, again);

        var changed = JointReturn();
        changed.W2List.First().Box1Wages += 1;
        Assert.NotEqual(first, changed.ToEngineInput().ComputeInputHash("TaxYear2026"));
        Assert.NotEqual(first, JointReturn().ToEngineInput().ComputeInputHash("TaxYear2027"));
    }

    [Fact]
    public void Gate_answers_become_stops_with_the_forms_needed()
    {
        var answers = new DbEntity.EligibilityAnswers { HasOtherIncome = true, IsItemizing = true };

        var stops = answers.ToStops();

        Assert.Equal([GateReasonConstants.OtherIncome, GateReasonConstants.Itemizing], stops.Select(s => s.Reason));
        Assert.All(stops, s => Assert.False(string.IsNullOrWhiteSpace(s.FormsNeeded)));
        Assert.Empty(new DbEntity.EligibilityAnswers().ToStops());
    }

    [Fact]
    public void ToEngineInput_maps_dependent_filer_educator_estimated_payments_and_box5()
    {
        var taxReturn = JointReturn();
        taxReturn.FilingStatus = FilingStatusConstants.MarriedFilingJointly;
        taxReturn.EstimatedPayments = 1200;
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        primary.CanBeClaimedAsDependent = true;
        primary.IsEligibleEducator = true;
        primary.EducatorExpenses = 275;
        taxReturn.W2List.Single(w => w.FilerId == primary.Id).Box5MedicareWages = 61000;

        var input = taxReturn.ToEngineInput();

        Assert.Equal(1200m, input.EstimatedPayments);
        Assert.True(input.Filers[0].CanBeClaimedAsDependent);
        Assert.True(input.Filers[0].IsEligibleEducator);
        Assert.Equal(275m, input.Filers[0].EducatorExpenses);
        Assert.False(input.Filers[1].CanBeClaimedAsDependent);
        Assert.Equal(61000m, input.W2s[0].Box5MedicareWages);
    }

    [Fact]
    public void ToEngineInput_keeps_several_w2s_for_one_person()
    {
        var taxReturn = JointReturn();
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        taxReturn.W2List.Add(new DbEntity.W2 { FilerId = primary.Id, Box1Wages = 15000, Box2FederalTaxWithheld = 900 });

        var input = taxReturn.ToEngineInput();

        Assert.Equal(3, input.W2s.Count);
        Assert.Equal(2, input.W2s.Count(w => w.FilerRole == FilerRoleConstants.Primary));
    }

    [Fact]
    public void ToEngineInput_maps_hsa_details_only_for_filers_who_have_one()
    {
        var taxReturn = JointReturn();
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        primary.HasHsa = true;
        primary.HsaMonthlyCoverage = "111111222222";
        primary.HsaPersonalContributions = 1200m;
        primary.HsaDistributions = 500m;
        primary.HsaQualifiedExpensesPaid = 300m;
        primary.HsaFamilyLimitShare = 0.5m;
        primary.HsaIsDisabled = true;

        var input = taxReturn.ToEngineInput();

        var hsa = Assert.Single(input.HsaAccounts!);
        Assert.Equal(FilerRoleConstants.Primary, hsa.Role);
        Assert.Equal(12, hsa.MonthlyCoverage.Count);
        Assert.Equal(HsaCoverageConstants.SelfOnly, hsa.MonthlyCoverage[0]);
        Assert.Equal(HsaCoverageConstants.Family, hsa.MonthlyCoverage[11]);
        Assert.Equal(1200m, hsa.PersonalContributions);
        Assert.Equal(500m, hsa.Distributions);
        Assert.Equal(300m, hsa.QualifiedExpensesPaid);
        Assert.True(hsa.IsDisabled);
    }

    [Fact]
    public void ToEngineInput_maps_income_documents_by_kind_and_the_foreign_account_answer()
    {
        var taxReturn = JointReturn();
        var primary = taxReturn.FilerList.Single(f => f.Role == FilerRoleConstants.Primary);
        taxReturn.EligibilityAnswers.HasForeignAccountOrTrust = true;
        taxReturn.IncomeDocumentList.Add(new DbEntity.IncomeDocument
        {
            FilerId = primary.Id, Kind = IncomeDocumentKindConstants.Interest, PayerName = "Bank",
            TaxableInterest = 120m, TaxExemptInterest = 10m, EarlyWithdrawalPenalty = 5m, FederalTaxWithheld = 2m,
        });
        taxReturn.IncomeDocumentList.Add(new DbEntity.IncomeDocument
        {
            FilerId = primary.Id, Kind = IncomeDocumentKindConstants.Retirement, PayerName = "Pension",
            IsIra = true, GrossDistribution = 900m, TaxableAmount = 800m,
            DistributionCode = RetirementDistributionCodeConstants.EarlyNoException,
        });

        var documents = taxReturn.ToEngineInput().IncomeDocuments!;

        var interest = Assert.Single(documents.Interest);
        Assert.Equal(FilerRoleConstants.Primary, interest.Role);
        Assert.Equal(120m, interest.TaxableInterest);
        Assert.Equal(5m, interest.EarlyWithdrawalPenalty);
        var retirement = Assert.Single(documents.Retirement);
        Assert.True(retirement.IsIra);
        Assert.Equal(RetirementDistributionCodeConstants.EarlyNoException, retirement.Code);
        Assert.Empty(documents.Dividends);
        Assert.True(documents.HasForeignAccountOrTrust);
    }

    [Fact]
    public void Retired_gate_answers_no_longer_stop_a_return()
    {
        var answers = new DbEntity.EligibilityAnswers
        {
            HasMultipleW2PerPerson = true,
            CanBeClaimedAsDependent = true,
            HasEstimatedPaymentsOrAppliedRefund = true,
        };

        Assert.Empty(answers.ToStops());
    }

    [Theory]
    [InlineData("123-45-6789", "123456789")]
    [InlineData(" 9 0 0 ", "900")]
    public void DigitsOnly_strips_everything_but_digits(string value, string expected)
        => Assert.Equal(expected, value.DigitsOnly());
}
