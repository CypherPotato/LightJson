---
description: MSTest conventions, focused filters, AOT contexts, and fixture rules for the LightJson test project.
---
# LightJson tests guide

## Test structure

- This is a `net8.0` MSTest project. Use `[TestClass]`, `[TestMethod]`, and the existing `Assert`/`CollectionAssert` style.
- Keep tests near the behavior area: core/container serialization, converters, JSON5, schemas, AOT metadata, `System.Text.Json` compatibility, options, or TOON.
- Name new tests `Area_Scenario_ExpectedBehavior` when practical, matching examples such as `AotSerialization_WithGeneratedContext_Serializes`.
- Prefer one focused behavioral assertion path per test. For regression fixes, include the failing edge case and preserve a success case around the same boundary.

## Focused execution

Run from the repository root:

```powershell
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~JsonSchemaValidationTests"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~AotSerializationTests|FullyQualifiedName~JsonSchemaAotTests"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "TestCategory=AOT"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj
```

Existing generated coverage files use categories including `API Behavior`, `Converters`, `System.Text.Json Interop`, `JSON5`, `TOON`, `AOT`, `JSON Schema`, `JSON Structure Validation`, and `JsonOptions`. Use `FullyQualifiedName` filters for ordinary test classes that have no category.

## AOT and metadata tests

- Define source-generated contexts as partial `JsonSerializerContext` types with `[JsonSerializable]` attributes.
- Include every concrete collection/dictionary type needed by a tested model, not just the root model.
- Test both mapped success and missing-metadata failure when changing AOT-sensitive behavior. These tests validate metadata-driven behavior; they are not a substitute for publishing and running a native binary.

## Generated coverage and fixtures

- Files named `Generated*.cs` are checked-in test sources, not disposable build output. Edit them when the behavior they cover changes; do not regenerate or replace them speculatively.
- TOON fixtures under `ToonTests/fixtures/encode/` are authoritative checked-in inputs and expected outputs. `ToonTestBase` locates them through the repository tree rather than copying them to the test output.
- Add a focused fixture and matching test class for new TOON syntax. Preserve LF normalization in expected comparisons and run tests from a checkout that retains the `Sources/LightJsonTests/ToonTests/fixtures` path.

## Validation discipline

- Start with the affected class/category, then run the full test project for shared options, dispatch, parser/writer, converter, or schema changes.
- Build `Sources/LightJson/LightJson.csproj --configuration Release` in addition to tests for trimming, AOT, public API, or packaging-sensitive changes.
- Report compilation failures separately from failed assertions; do not weaken unrelated tests to make a focused change pass.
