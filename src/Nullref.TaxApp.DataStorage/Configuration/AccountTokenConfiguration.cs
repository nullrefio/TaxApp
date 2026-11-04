namespace Nullref.TaxApp.DataStorage.Configuration;

internal class AccountTokenConfiguration : IEntityTypeConfiguration<AccountToken>
{
    public void Configure(EntityTypeBuilder<AccountToken> builder)
    {
        // Owned by the account. ContextBase turns every relationship into Restrict, so deleting an account
        // deletes its tokens explicitly in the Account service.
        builder.HasOne(e => e.UserAccount)
            .WithMany(a => a.AccountTokenList)
            .HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
