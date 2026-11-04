namespace Nullref.TaxApp.DataStorage.Configuration;

internal class TaxReturnConfiguration : IEntityTypeConfiguration<TaxReturn>
{
    public void Configure(EntityTypeBuilder<TaxReturn> builder)
    {
        // Owned by the account. ContextBase turns every relationship into Restrict, so deleting an account
        // deletes its returns (and each return's children) explicitly in the Account service.
        builder.HasOne(e => e.UserAccount)
            .WithMany(a => a.TaxReturnList)
            .HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // One saved return per account per tax year. Fluent, not [Indexed(isUnique: true)] on a composite:
        // the attribute form builds a non-unique index in Nullref.EFCore.Extensions 2026.922.700 (the
        // known package bug LocumTenens records as its deviation 2). Move it to attributes only when the
        // migration shows unique: true.
        builder.HasIndex(e => new { e.UserAccountId, e.TaxYear })
            .IsUnique();

        builder.PropertyJsonNeverNull(e => e.EligibilityAnswers);
    }
}
