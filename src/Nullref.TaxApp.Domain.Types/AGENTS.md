# Nullref.TaxApp.Domain.Types

Every `...Constants` enum (append-only numeric values, `Unknown = 0`), `PermissionConstants` with its category mapping, and `DatabaseConstantValues.CollationName`. References nothing.

## Conventions

- Enums go on the wire as names, but their numbers are contractual in the database: append new members, never renumber or reuse.
- Each enum member carries `[Display]` and, where it is shown to people, `[Description]`.

## Known gaps and verification status

Nothing is built or tested here beyond compiling inside the other projects.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
