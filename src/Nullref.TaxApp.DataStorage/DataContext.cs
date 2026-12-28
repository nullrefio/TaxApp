namespace Nullref.TaxApp.DataStorage;

public class DataContext : Nullref.EFCore.Extensions.ContextBase
{
    // EntityDebugValidator runs on every SaveChanges in Debug builds only (standards.md section 5):
    // the database never stores Guid.Empty or DateTime.MinValue / an Unspecified-kind DateTime.
#if DEBUG
    private const bool ValidateData = true;
#else
    private const bool ValidateData = false;
#endif

    public DataContext(IContextStartup startup, DbContextOptions options) : base(startup, options)
    {
        ChangeTracker.LazyLoadingEnabled = false;
    }

    public virtual DbSet<UserAccount> UserAccount { get; protected set; } = null!;
    public virtual DbSet<AccountToken> AccountToken { get; protected set; } = null!;
    public virtual DbSet<TaxReturn> TaxReturn { get; protected set; } = null!;
    public virtual DbSet<Filer> Filer { get; protected set; } = null!;
    public virtual DbSet<Dependent> Dependent { get; protected set; } = null!;
    public virtual DbSet<W2> W2 { get; protected set; } = null!;
    public virtual DbSet<W2Box12Entry> W2Box12Entry { get; protected set; } = null!;
    public virtual DbSet<IncomeDocument> IncomeDocument { get; protected set; } = null!;
    public virtual DbSet<ReturnCalculation> ReturnCalculation { get; protected set; } = null!;
    public virtual DbSet<BrowserSession> BrowserSession { get; protected set; } = null!;
    public virtual DbSet<BrowserSessionW2> BrowserSessionW2 { get; protected set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseLazyLoadingProxies(false);
        optionsBuilder.UseSnakeCaseNamingConvention();
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Case- and accent-insensitive by default, so the email uniqueness index means what a user assumes it means.
        modelBuilder.HasCollation(DatabaseConstantValues.CollationName, locale: "en-u-ks-primary", provider: "icu", deterministic: false);
        modelBuilder.UseCollation(DatabaseConstantValues.CollationName);

        modelBuilder.ApplyIgnoreConfigurations([System.Reflection.Assembly.GetExecutingAssembly()]);
        modelBuilder.ApplyConfigurationsFromAssembly(System.Reflection.Assembly.GetExecutingAssembly());

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<string>().UseCollation(DatabaseConstantValues.CollationName);

        // Set all floating point precision to numeric(18,4). Money columns override this with [Precision(12, 2)].
        const string NumericSetting = "numeric(18,4)";
        configurationBuilder.Properties<decimal>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<decimal?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<Single>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<Single?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float?>().HaveColumnType(NumericSetting);

        base.ConfigureConventions(configurationBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Validate();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Validate();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Validate()
    {
        if (!ValidateData) return;
        var list = ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified)
            .Select(x => x.Entity)
            .OfType<IEntity>()
            .ToList();
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateDates(list);    // no DateTime.MinValue / Unspecified kind
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateGuids(list);    // no Guid.Empty
    }

    public virtual void DeleteItem<T>(T entity)
        where T : class, IEntity
    {
        if (entity == null) return;

        var set = Set<T>();
        set.Remove(entity);
    }
}
