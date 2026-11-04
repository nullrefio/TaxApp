namespace Nullref.TaxApp.TaxEngine.Input;

/// <summary>Form 1099-INT. Box 1 and box 3 are entered together as taxable interest.</summary>
/// <param name="TaxExemptInterest">Box 8.</param>
/// <param name="EarlyWithdrawalPenalty">Box 2.</param>
public sealed record InterestInput(
    FilerRoleConstants Role,
    decimal TaxableInterest,
    decimal TaxExemptInterest,
    decimal EarlyWithdrawalPenalty,
    decimal FederalTaxWithheld);

/// <summary>Form 1099-DIV. Boxes 5 and 7 are accepted only so the engine can stop on them.</summary>
/// <param name="OrdinaryDividends">Box 1a.</param>
/// <param name="QualifiedDividends">Box 1b.</param>
/// <param name="CapitalGainDistributions">Box 2a.</param>
/// <param name="Section199ADividends">Box 5 (REIT dividends).</param>
/// <param name="ForeignTaxPaid">Box 7.</param>
public sealed record DividendInput(
    FilerRoleConstants Role,
    decimal OrdinaryDividends,
    decimal QualifiedDividends,
    decimal CapitalGainDistributions,
    decimal FederalTaxWithheld,
    decimal Section199ADividends = 0m,
    decimal ForeignTaxPaid = 0m);

/// <summary>Form SSA-1099. <paramref name="NetBenefits"/> is box 5.</summary>
public sealed record SocialSecurityInput(
    FilerRoleConstants Role,
    decimal NetBenefits,
    decimal FederalTaxWithheld,
    bool IncludesPriorYearLumpSum = false);

/// <summary>Form 1099-R.</summary>
/// <param name="IsIra">The IRA/SEP/SIMPLE box is checked, so the amounts go on lines 4a and 4b instead of 5a and 5b.</param>
/// <param name="GrossDistribution">Box 1.</param>
/// <param name="TaxableAmount">Box 2a.</param>
public sealed record RetirementDistributionInput(
    FilerRoleConstants Role,
    bool IsIra,
    decimal GrossDistribution,
    decimal TaxableAmount,
    decimal FederalTaxWithheld,
    RetirementDistributionCodeConstants Code);

/// <summary>Form 1099-G box 1 and box 4.</summary>
public sealed record UnemploymentInput(FilerRoleConstants Role, decimal Amount, decimal FederalTaxWithheld);

/// <summary>One line of a Form 1099-B: a sale of stock, a fund or a bond. Only sales whose basis was reported to the IRS and that need no adjustment are supported.</summary>
/// <param name="Proceeds">Box 1d.</param>
/// <param name="CostBasis">Box 1e.</param>
/// <param name="IsLongTerm">Held more than one year (box 2 long-term).</param>
/// <param name="BasisReportedToIrs">Box 12 is checked: the basis was reported to the IRS.</param>
/// <param name="HasAdjustments">A wash sale (box 1g) or any other adjustment.</param>
public sealed record SaleInput(
    FilerRoleConstants Role,
    decimal Proceeds,
    decimal CostBasis,
    bool IsLongTerm,
    decimal FederalTaxWithheld,
    bool BasisReportedToIrs = true,
    bool HasAdjustments = false);

/// <param name="HasForeignAccountOrTrust">The answer to the Schedule B Part III questions; "yes" stops the return.</param>
public sealed record IncomeDocumentsInput(
    IReadOnlyList<InterestInput> Interest,
    IReadOnlyList<DividendInput> Dividends,
    IReadOnlyList<SocialSecurityInput> SocialSecurity,
    IReadOnlyList<RetirementDistributionInput> Retirement,
    IReadOnlyList<UnemploymentInput> Unemployment,
    bool HasForeignAccountOrTrust = false,
    IReadOnlyList<SaleInput>? Sales = null)
{
    public static IncomeDocumentsInput None { get; } = new([], [], [], [], []);

    internal IEnumerable<FilerRoleConstants> Roles =>
        Interest.Select(i => i.Role).Concat(Dividends.Select(d => d.Role)).Concat(SocialSecurity.Select(s => s.Role))
            .Concat(Retirement.Select(r => r.Role)).Concat(Unemployment.Select(u => u.Role)).Concat(SalesOrNone.Select(s => s.Role));

    public IReadOnlyList<SaleInput> SalesOrNone => Sales ?? [];
}
