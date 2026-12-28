# TaxApp

A wizard for simple W-2-only US federal returns (tax year 2026) that produces a printable Form 1040 packet. The plan is `W-2 Tax Wizard Plan.md`; the code is in `src/`, and `src/AGENTS.md` is the master guide (projects, dependency order, commands, known gaps). Coding rules: `C:\code\standards\standards.md`.

## Ports

| Service | Port | Set in |
| --- | --- | --- |
| API (`Nullref.TaxApp.WebsiteApi`) | 5290 | `src/Nullref.TaxApp.WebsiteApi/Properties/launchSettings.json` |
| Website (`ng serve`) | 4217 | `src/Nullref.TaxApp.Website/package.json` and `angular.json`; the API's `Cors:AllowedOrigins` lists exactly this origin |

The website reaches the API through `proxy.conf.js`, which reads `TAXAPP_API_URL` (default `http://localhost:5290`).

## Not yet done

See "Known gaps and verification status" in `src/AGENTS.md`. `Nullref.*` packages come from `https://nuget.nullref.io` (`src/nuget.config`); the solution builds and its tests pass with them.
