# Nullref.TaxApp.MockData

`MockDataSeeder`: demo accounts demo1..N@example.com (shared password `DemoPassword-123`); demo1 is empty, the rest hold single, joint and head-of-household returns with W-2s for tax year 2026.

The people, employers and W-2 amounts are not generated here: `MockPersonas` reads `../../mock-returns/personas.json` and `manifest.json` (embedded resources), the same files that describe the mock W-2 PDFs, so a seeded return matches the PDF a user would upload. Regenerate them with `mock-returns/generate_w2s.py`, then reseed.

## Conventions

- Fake data only; test SSNs start with 9 and are never issued.
- Box 12 codes D and DD are stored (both are on the rules allow-list) and D also sets the W-2's retirement plan box; code W is deliberately absent from the demo W-2s because the app stops on it.

## Known gaps and verification status

Not run against Postgres. The persona loader was compiled and run against the real JSON files, but the seeder itself has not been compiled or run, and the embedded-resource path in the csproj is unverified.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.

## Phase 2 examples

Beyond W-2s the seeder adds, by account index: bank interest (every 3rd), a long-term stock sale (5th), an HSA (6th) and a traditional IRA contribution (7th).
