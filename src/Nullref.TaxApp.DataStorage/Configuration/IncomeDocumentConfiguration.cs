namespace Nullref.TaxApp.DataStorage.Configuration;

internal class IncomeDocumentConfiguration : IEntityTypeConfiguration<IncomeDocument>
{
    public void Configure(EntityTypeBuilder<IncomeDocument> builder)
    {
        // Owned by the return and by the filer it belongs to; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.TaxReturn)
            .WithMany(r => r.IncomeDocumentList)
            .HasForeignKey(e => e.TaxReturnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Filer)
            .WithMany(f => f.IncomeDocumentList)
            .HasForeignKey(e => e.FilerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
