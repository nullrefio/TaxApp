# Nullref.TaxApp.DataStorage.Services.Core.Tests

xUnit tests for the pure parts of Services.Core, reaching internals through `InternalsVisibleTo`: `ToEngineInput` (ordering and mapping), `ComputeInputHash` (stale detection) and gate stops.

## Conventions

- Pure logic is tested on entities built in memory.
- Service tests use `Support/ServiceTestHarness.cs`: a real `DataContext` on the EF in-memory provider (`new ContextStartup(null)`), a hand-moved clock (`Advance`), and the services around it wired by hand. Build one service per call so each call is a new context, like a new request. `BrowserSessionServiceTests` shows the pattern (session limits, expiry, claim rules, other-account 404).

## Verification status

Builds and runs in the cloud workspace (Linux, .NET 10): all tests pass, including the in-memory service tests.
