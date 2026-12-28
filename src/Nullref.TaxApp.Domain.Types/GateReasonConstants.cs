namespace Nullref.TaxApp.Domain.Types;

/// <summary>
/// Why the eligibility gate stopped a return. One member per row of the gate table in the plan. Append only.
/// </summary>
public enum GateReasonConstants
{
    Unknown = 0,

    [Display(Name = "Other income")]
    [Description("Interest, dividends, unemployment, Social Security, retirement withdrawals, 1099-NEC/K, rental or gambling income, or any digital asset (crypto) activity, needs Schedules 1, B, C, D or E")]
    OtherIncome = 1,

    [Display(Name = "More than one W-2 for the same person")]
    [Description("Needs Schedule 3 (excess Social Security)")]
    MultipleW2PerPerson = 2,

    [Display(Name = "Claimable as a dependent")]
    [Description("Someone else can claim you as a dependent, which needs the dependent standard deduction worksheet")]
    ClaimableAsDependent = 3,

    [Display(Name = "Married filing separately or qualifying surviving spouse")]
    [Description("Uses different tables and rules")]
    MarriedFilingSeparatelyOrSurvivingSpouse = 4,

    [Display(Name = "Not a U.S. citizen or resident all year")]
    [Description("Needs Form 1040-NR or a dual-status return")]
    NotResidentAllYear = 5,

    [Display(Name = "Marketplace health insurance")]
    [Description("Form 1095-A needs Form 8962")]
    MarketplaceInsurance = 6,

    [Display(Name = "HSA, IRA or student loan interest")]
    [Description("Needs Schedule 1 Part II or Form 8889")]
    AdjustmentsToIncome = 7,

    [Display(Name = "Child or dependent care costs")]
    [Description("Needs Form 2441")]
    DependentCareCosts = 8,

    [Display(Name = "Education credit")]
    [Description("A tuition credit needs Form 8863")]
    EducationCredit = 9,

    [Display(Name = "Itemizing")]
    [Description("Needs Schedule A")]
    Itemizing = 10,

    [Display(Name = "New-vehicle loan interest")]
    [Description("Needs Schedule 1-A Part IV")]
    NewVehicleLoanInterest = 11,

    [Display(Name = "Estimated payments or prior-year refund applied")]
    [Description("Needs Form 1040 line 26")]
    EstimatedPaymentsOrAppliedRefund = 12,

    [Display(Name = "W-2 box 8 allocated tips")]
    [Description("Needs Form 4137")]
    W2AllocatedTips = 13,

    [Display(Name = "W-2 box 10 dependent care benefits")]
    [Description("Needs Form 2441")]
    W2DependentCareBenefits = 14,

    [Display(Name = "W-2 box 13 statutory employee")]
    [Description("Needs Schedule C")]
    W2StatutoryEmployee = 15,

    [Display(Name = "W-2 box 12 code not supported")]
    [Description("Codes W, A, B, M, N and any code not on the allow-list need Form 8889 or Schedule 2")]
    Box12CodeNotAllowed = 16,

    [Display(Name = "HSA contributions over the limit")]
    [Description("Excess HSA contributions need Form 5329")]
    HsaContributionOverLimit = 17,

    [Display(Name = "Net Investment Income Tax")]
    [Description("Investment income with income over the threshold needs Form 8960")]
    InvestmentIncomeTax = 18,

    [Display(Name = "Foreign account or trust")]
    [Description("A foreign account or trust brings FBAR filing and Schedule B Part III")]
    ForeignAccountOrTrust = 19,

    [Display(Name = "REIT dividends (1099-DIV box 5)")]
    [Description("The qualified business income deduction needs Form 8995")]
    ReitDividends = 20,

    [Display(Name = "Foreign tax paid (1099-DIV box 7)")]
    [Description("The foreign tax credit needs Form 1116 or the direct credit rules")]
    ForeignTaxCredit = 21,

    [Display(Name = "Dependent with investment income")]
    [Description("A dependent with investment income over the limit needs Form 8615")]
    DependentInvestmentIncome = 22,

    [Display(Name = "Income document box not supported")]
    [Description("A box on a 1099 or SSA-1099 needs a form or worksheet this app does not have")]
    IncomeDocumentBox = 23,

    [Display(Name = "Child claimable by someone else")]
    [Description("A child who could also be claimed by someone else living with them needs the Earned Income Credit tie-breaker rules (Schedule EIC)")]
    EitcTieBreaker = 24,

    [Display(Name = "IRA contribution not supported")]
    [Description("A nondeductible traditional IRA contribution needs Form 8606; a Roth contribution over the income limit or any contribution over the limit needs Form 5329")]
    IraContributionNotSupported = 25,

    [Display(Name = "IRA deduction with taxable Social Security")]
    [Description("The IRA deduction and the taxable part of Social Security depend on each other and need the iterative worksheets in Publication 590-A")]
    IraDeductionWithSocialSecurity = 26,

    [Display(Name = "Dependent care with a student or disabled spouse")]
    [Description("A spouse with no earned income who was a student or disabled is treated as earning $250 or $500 a month, which Form 2441 works out from the months")]
    DependentCareDeemedIncome = 27,

    [Display(Name = "Care expenses for a child who turned 13")]
    [Description("Only care before the 13th birthday counts, which Form 2441 needs split out")]
    DependentCareTurnedThirteen = 28,

    [Display(Name = "Education credit for a student under 24")]
    [Description("A student under 24 may not get the refundable part of the American Opportunity Credit, which Form 8863 decides from support and parent questions")]
    EducationCreditStudentUnderTwentyFour = 29,

    [Display(Name = "Stock sales need Form 8949")]
    [Description("A sale whose basis was not reported to the IRS, or with a wash sale or other adjustment, needs Form 8949 and the full Schedule D")]
    CapitalGainsNeedForm8949 = 30,
}
