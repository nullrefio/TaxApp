namespace Nullref.TaxApp.DataStorage.Configuration;

internal class FilerConfiguration : IEntityTypeConfiguration<Filer>
{
    public void Configure(EntityTypeBuilder<Filer> builder)
    {
        // Owned by the return; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.TaxReturn)
            .WithMany(r => r.FilerList)
            .HasForeignKey(e => e.TaxReturnId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
