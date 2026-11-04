# Nullref.TaxApp.WebsiteApi

ASP.NET host: `Program`, `Startup` (JSON with NodaTime, CORS allow-list, local JWT, rate-limit policy `auth`, security headers, secret protector, tax rules and form packet singletons), controllers that only call `_mediator.Send`, Swagger.

`POST api/v1/w2-import` (`W2ImportController`, multipart `file`, 5 MB limit) returns the parsed W-2 for the website to confirm. The website then creates the return through the ordinary endpoints. `IW2Parser` is registered in `Startup`.

## Conventions

- Controller action names follow `DefaultApiResponses` prefixes (`Get`, `Create`, `Update`, `Delete`, ...); `DefaultApiResponses.CheckControllerActions` enforces it but no test calls it yet.
- Development secrets go in `appsettings.Development.json` (not committed); copy from the `.example` file.
- API port 5290 (`launchSettings.json`); the website is on 4217 and is the only CORS origin.

## Known gaps and verification status

Not built or run.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
