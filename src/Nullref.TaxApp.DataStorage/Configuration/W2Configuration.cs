namespace Nullref.TaxApp.DataStorage.Configuration;

internal class W2Configuration : IEntityTypeConfiguration<W2>
{
    public void Configure(EntityTypeBuilder<W2> builder)
    {
        // Owned by the return and by the filer it belongs to; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.TaxReturn)
            .WithMany(r => r.W2List)
            .HasForeignKey(e => e.TaxReturnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Filer)
            .WithMany(f => f.W2List)
            .HasForeignKey(e => e.FilerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
