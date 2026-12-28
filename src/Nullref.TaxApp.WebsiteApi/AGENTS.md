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

## Browser sessions (2026-11-05)

`BrowserSessionController` (`api/v1/browser-session`, anonymous per action except `claim`), `BrowserSessionMiddleware` (reads header `X-Browser-Session` onto `IBrowserSessionContext`, registered after `UseUserContext`), rate-limit policies `session-create` (20/hour/IP) and `session-upload` (30/hour/IP) in `RateLimiterInstaller` (`RateLimiting:SessionCreatePermitLimit`, `SessionUploadPermitLimit`). Verified by hand in the cloud with curl against Postgres 16: create, get, answers, W-2 save, claim, second account gets 404, edit after claim 422, no header 404/401, non-PDF upload 422. `POST w2/read` was not run with a real W-2 PDF (the fixtures are outside the cloud copy). The `ValidatorTests` convention tests pass.
