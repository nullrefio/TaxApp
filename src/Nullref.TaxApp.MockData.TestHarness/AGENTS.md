# Nullref.TaxApp.MockData.TestHarness

Console app that purges and reseeds the database in `ConnectionStrings:Default`.

## Conventions

- **Destructive.** With `MockData:PurgeData` true (the default) it deletes all data first. It does not check what database the connection string points at, so check it before running.

## Known gaps and verification status

Not run.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
