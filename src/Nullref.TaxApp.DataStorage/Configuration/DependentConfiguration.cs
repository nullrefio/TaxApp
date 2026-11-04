namespace Nullref.TaxApp.DataStorage.Configuration;

internal class DependentConfiguration : IEntityTypeConfiguration<Dependent>
{
    public void Configure(EntityTypeBuilder<Dependent> builder)
    {
        // Owned by the return; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.TaxReturn)
            .WithMany(r => r.DependentList)
            .HasForeignKey(e => e.TaxReturnId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
