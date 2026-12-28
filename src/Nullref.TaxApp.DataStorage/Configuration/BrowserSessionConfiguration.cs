namespace Nullref.TaxApp.DataStorage.Configuration;

internal class BrowserSessionConfiguration : IEntityTypeConfiguration<BrowserSession>
{
    public void Configure(EntityTypeBuilder<BrowserSession> builder)
    {
        // Optional: null until an account claims the session. ContextBase turns every relationship into Restrict, so deleting
        // an account removes its sessions, parsed W-2s and documents explicitly in the Account service.
        builder.HasOne(e => e.UserAccount)
            .WithMany(a => a.BrowserSessionList)
            .HasForeignKey(e => e.UserAccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.PropertyJsonNeverNull(e => e.Answers);
    }
}
