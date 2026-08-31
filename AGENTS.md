# LightJson repository guide

## Project overview

- LightJson is a lightweight .NET JSON library centered on explicit `JsonValue`, `JsonObject`, and `JsonArray` manipulation. The maintained fork adds JSON5 parsing/writing, JSON Schema, TOON output, `System.Text.Json` metadata integration, and trimming/Native AOT compatibility.
- `README.md` is the public usage overview. Package metadata and target frameworks are authoritative in `Sources/LightJson/LightJson.csproj`.
- The library targets `net8.0`, `net9.0`, and `net10.0`; the MSTest project targets `net8.0`.

## Repository map

- `Sources/LightJson/` — library source, converters, parser/writers, dynamic serialization, and schema support. Read its nested `AGENTS.md` before changing library code.
- `Sources/LightJson/Schema/` — JSON Schema generation and validation. Its nested guide refines the library rules.
- `Sources/LightJsonTests/` — MSTest coverage and checked-in TOON fixtures. Read its nested guide before changing tests.
- `.github/workflows/build-and-tests.yml` — CI intent: restore, build, and test from `Sources`.

Do not treat `bin/`, `obj/`, `.vs/`, generated XML documentation, packages, or test results as source. `Sources/LightJson.NativeAotSmoke/` currently contains only ignored local outputs, not a tracked project.

## Build and test commands

Run commands from the repository root and target tracked projects directly:

```powershell
dotnet restore Sources/LightJsonTests/LightJsonTests.csproj
dotnet build Sources/LightJson/LightJson.csproj --no-restore
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --no-restore
dotnet build Sources/LightJson/LightJson.csproj --configuration Release
```

- Prefer the test project's `--filter` support for focused validation; see `Sources/LightJsonTests/AGENTS.md`.
- Building `Sources/LightJson/LightJson.csproj` also creates NuGet and symbol packages because `GeneratePackageOnBuild` is enabled.
- Release builds treat warnings as errors and run trimming/AOT analyzers.
- Do not assume `Sources/LightJson.sln` is self-contained: it also references `../../LightJsonTester/LightJsonTester/LightJsonTester.csproj`, a sibling project outside this repository. Use the tracked `.csproj` paths unless the external checkout is intentionally available.
- The tracked CI workflow still installs .NET 6 although the current targets start at .NET 8. Treat the project files as authoritative when adjusting build automation.

## Project-wide conventions

- Preserve the public API's explicit-typing and null semantics; inspect adjacent tests before changing `JsonValue` accessors, conversions, or `Null` versus `Undefined` behavior.
- Keep implementation and tests compatible with trimming and Native AOT. Reflection-dependent APIs must retain appropriate annotations/guards, and AOT behavior belongs on the source-generated metadata path.
- Follow `Sources/LightJson/.editorconfig` for library C#: tabs, CRLF, file-scoped namespaces where used, nullable enabled, and established naming rules. Match the surrounding file when older code uses block-scoped namespaces.
- Add or update XML documentation for public API changes because the package generates documentation files.
- Preserve unrelated working-tree changes. Do not edit publish profiles or package/version metadata unless the task requires publication or packaging changes.

## Validation

1. Run the narrowest relevant test class or category.
2. Run the complete `LightJsonTests.csproj` when a change crosses serialization, converters, schemas, or writers.
3. Build the library in Release for public API, trimming, AOT, or packaging-sensitive changes.
4. Review generated package/output changes only as validation artifacts; never commit `bin/` or `obj/`.
