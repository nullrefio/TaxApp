# Nullref.TaxApp.DataStorage.Migrations

Migration runner: `DataMigrationContext`, design-time factory, `Program`, appsettings.

## Conventions

- Follow standards section 6 for adding a migration.
- Add one with `dotnet ef migrations add <Name> -p . -s . --context DataMigrationContext`, then copy the `[DbContext]`/`[Migration]` attributes onto the class and delete the `.Designer.cs`.

## Known gaps and verification status

`InitialCreate`, `Release1` and `BrowserSession` exist. `BrowserSession` was generated with `dotnet-ef` 10.0.0 (the runtime is 10.0.5, which warns), its `.Designer.cs` was folded into the class per standards section 6, and it ran against Postgres 16. `dotnet ef migrations has-pending-model-changes` reports none.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
