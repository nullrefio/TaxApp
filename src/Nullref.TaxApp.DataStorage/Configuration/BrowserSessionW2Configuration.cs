namespace Nullref.TaxApp.DataStorage.Configuration;

internal class BrowserSessionW2Configuration : IEntityTypeConfiguration<BrowserSessionW2>
{
    public void Configure(EntityTypeBuilder<BrowserSessionW2> builder)
    {
        builder.HasOne(e => e.BrowserSession)
            .WithMany(s => s.BrowserSessionW2List)
            .HasForeignKey(e => e.BrowserSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.PropertyJsonNeverNull(e => e.Parsed);
    }
}
