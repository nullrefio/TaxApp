# Nullref.TaxApp.Infrastructure

Cross-cutting helpers: `AutoTrimAttribute`, `ValidatableObjectExtensions`, `HtmlUtilityExtensions`, configuration providers (`StandardConfig`), and `Security/` (`SecretProtector` AES-GCM with key-id prefix and rotation, `PasswordHasher` PBKDF2 210k iterations, `SecureToken` opaque tokens stored as SHA-256 hashes, `PasswordPolicy`).

## Conventions

- Secrets at rest (SSN, routing and account numbers) go only through `ISecretProtector`. Models carry the last four SSN digits, never the full number.
- Never log a protected value, a token or a password.

## Known gaps and verification status

Covered by `Nullref.TaxApp.Infrastructure.Tests`. Not yet built or run.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
