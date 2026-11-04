# Nullref.TaxApp.DataStorage.Services.Core.Tests

xUnit tests for the pure parts of Services.Core, reaching internals through `InternalsVisibleTo`: `PacketDataBuilder` (which forms are printed and what goes in them), `ToEngineInput` (ordering and mapping), `ComputeInputHash` (stale detection) and gate stops.

## Conventions

- Entities are built in memory; there is no database in these tests.
- Add database-backed service tests only once the `DataContext` test setup (`IContextStartup`, in-memory provider) is confirmed to compile.

## Known gaps and verification status

**Never compiled or run**: Services.Core needs the private `Nullref.*` packages, which the cloud session could not reach. Expect a few small compile fixes on first build.
