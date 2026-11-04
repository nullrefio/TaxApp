namespace Nullref.TaxApp.DataStorage.Configuration;

internal class ReturnCalculationConfiguration : IEntityTypeConfiguration<ReturnCalculation>
{
    public void Configure(EntityTypeBuilder<ReturnCalculation> builder)
    {
        // Owned by the return; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.TaxReturn)
            .WithMany(r => r.ReturnCalculationList)
            .HasForeignKey(e => e.TaxReturnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.PropertyJsonNeverNull(e => e.Lines);
    }
}
