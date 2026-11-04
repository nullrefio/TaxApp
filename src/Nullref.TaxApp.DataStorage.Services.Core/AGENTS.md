# Nullref.TaxApp.DataStorage.Services.Core

Feature services behind CQRS: Account, PasswordReset, TaxYear, TaxReturn, Eligibility, Filer, Dependent, W2, Calculation and Form. Each feature has `Services/`, `Models/` and `Utilities/`; `[QueryMethod]`/`[CommandMethod]` on the service interface generates the MediatR request.

`Features/W2Import`: `W2ImportService.Parse` wraps `IW2Parser` for the upload endpoint (size and `%PDF-` checks, parse errors as 422). No database, nothing stored. Not compiled in the cloud, and the generated query name `ParseW2ImportQuery` follows the `FindFormQuery` pattern but is unconfirmed.

## Conventions

- A return belongs to one account: load it through `OwnedBy(_userContextService.UserId)`; someone else's return is a 404.
- `FormService` is the only place SSNs are decrypted.
- Services never take the caller as a parameter.
- See `src/AGENTS.md` for service-layer decisions and gaps.

## Known gaps and verification status

`Nullref.TaxApp.DataStorage.Services.Core.Tests` covers the pure pieces (`PacketDataBuilder`, engine-input mapping, input hash, gate stops). Service methods that need a `DataContext` are not tested yet. Nothing here is built in the cloud (private packages).

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
