# Nullref.TaxApp.WebsiteApi.ValidatorTests

Reflection tests that turn parts of standards.md section 25 into failing tests: controller action names match `DefaultApiResponses` (`CheckControllerActions`), every HTTP action has `[SwaggerOperation]`, GET actions have no body, controllers inject only `IMediator`, services have `[ScopedLifetime]`, service method names do not repeat the type or end in `Async`, models implement `IModel`, and models expose no entity types.

## Conventions

- Add a rule here in the same change as the rule it enforces. A deliberate exception is a named filter with a comment, never a skipped test or a `try/catch`.

## Known gaps and verification status

- **Deviation: plain reflection, not `Nullref.Common.FluentReflection`.** The fluent API's shape was not available when these were written. Port them to it; do not "fix" them back by adding exceptions.
- **Never compiled or run** (needs the private `Nullref.*` packages). A failure may be a real convention miss in existing code, or a test bug: read it before changing either.
- Not yet covered from section 25: `[HasPermission]` on actions (the app has no permission attributes yet, only `[Authorize]`), model string `MaxLength`, enum `[EnumDataType]`, `ApiSpecTest` (needs a committed swagger), installers' constructors, and "every context builds".
