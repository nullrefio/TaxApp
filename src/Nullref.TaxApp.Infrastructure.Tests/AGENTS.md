# Nullref.TaxApp.Infrastructure.Tests

xUnit tests for `SecretProtector` (round trip, nonce uniqueness, tamper, wrong key, rotation), `PasswordHasher`, `SecureToken` and `PasswordPolicy`.

## Conventions

- Tests use fixed test keys only; no real secrets.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
