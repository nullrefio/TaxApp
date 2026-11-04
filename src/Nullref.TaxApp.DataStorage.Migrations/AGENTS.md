# Nullref.TaxApp.DataStorage.Migrations

Migration runner: `DataMigrationContext`, design-time factory, `Program`, appsettings.

## Conventions

- Follow standards section 6 for adding a migration.
- Add the first one with `dotnet ef migrations add InitialCreate -p . -s . --context DataMigrationContext`.

## Known gaps and verification status

**No migration has been generated.** It needs the private packages, so it could not be created in the cloud.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
