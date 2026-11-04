namespace Nullref.TaxApp.DataStorage.Configuration;

internal class W2Box12EntryConfiguration : IEntityTypeConfiguration<W2Box12Entry>
{
    public void Configure(EntityTypeBuilder<W2Box12Entry> builder)
    {
        // Owned by the W-2; deleted explicitly by the services (ContextBase forces Restrict).
        builder.HasOne(e => e.W2)
            .WithMany(w => w.W2Box12EntryList)
            .HasForeignKey(e => e.W2Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
