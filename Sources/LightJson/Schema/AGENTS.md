---
description: Architecture, supported behavior, AOT boundaries, and validation rules for LightJson JSON Schema generation and validation.
---
# JSON Schema guide

## Scope and entry points

- `JsonSchema.cs` owns the public schema value, manual builders, type composition, serialization, and instance validation.
- `JsonSchemaLoader.cs` generates schemas from CLR types and delegate signatures. `JsonOptions.CreateJsonSchema(...)` loads an existing schema represented as JSON.
- `JsonSchemaValidationResult` and `JsonSchemaValidationError` are the structured validation result; preserve keyword and JSON-path context in new errors.
- The implementation intentionally supports a practical core subset of JSON Schema Draft 7. Do not imply full-spec compliance or add broad spec machinery for a focused keyword change.

## Schema generation

- `CreateFromType` handles nullable types and recursion first, then enums, custom converter schemas, primitives/well-known types, arrays, `JsonTypeInfo` metadata, and finally reflection when dynamic code is available.
- Keep reflection and `JsonTypeInfo` generation behavior aligned for property names, ignored/required properties, nullability, collections, dictionaries, nested objects, and self-references.
- In trimming/AOT scenarios, use `JsonOptions.SerializerContext` with source-generated metadata. If a non-primitive type is absent and dynamic code is unavailable, fail with the existing actionable error instead of reflecting.
- `CreateFromDelegate` reflects over delegate parameters and is not an AOT-safe generation path. Keep naming-policy conversion and required-parameter inference consistent with type generation.
- User converters are queried before object metadata. A converter that changes the wire shape should return the corresponding schema from `GetSchema`.
- Preserve enum behavior controlled by `EnumConverter.EnumToString`, including supported `System.Text.Json` enum attributes.
- Circular CLR types currently produce a descriptive object schema rather than `$ref`; preserve termination and test any change to recursion representation.

## Validation boundaries

Validation is recursive through `ValidateNode` and currently covers:

- `type`, including nullable type arrays;
- object `required` and declared `properties`;
- array `minItems`, `maxItems`, `uniqueItems`, and `items`;
- string `minLength`, `maxLength`, `pattern`, `enum`, and supported `format` values;
- number `minimum`, `maximum`, `exclusiveMinimum`, `exclusiveMaximum`, and `multipleOf`.

Supported formats are defined in `JsonSchemaStringFormat` and implemented in `JsonSchema.ValidateStringFormat`. Unknown formats currently throw rather than act as annotations. When adding or changing a keyword, update recursive validation, keyword-specific errors, loaded-schema coverage, nested coverage, and manual-builder/generation coverage as applicable.

Do not silently advertise preserved arbitrary schema JSON as validated behavior. Unsupported keywords remain data in the schema but are not automatically enforced. In particular, generated `additionalProperties` is not validated, `integer` currently shares number type matching without an integral-value check, and `$ref`/composition keywords are outside the implemented subset.

## Local validation

Run schema tests from the repository root:

```powershell
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~JsonSchemaGenerationTests|FullyQualifiedName~JsonSchemaValidationTests"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~JsonSchemaAotTests"
```

Add converter tests when `GetSchema` or converter precedence changes. For parity changes, cover both default reflection-backed options and an explicit source-generated context.
