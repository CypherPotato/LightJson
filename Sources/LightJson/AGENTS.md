---
description: Architecture and implementation rules for the LightJson library, dynamic serialization, converters, parsers, writers, and AOT metadata paths.
---
# LightJson library guide

## Core architecture

- `JsonValue` is the central tagged value. It stores primitive data or references to `JsonObject`, `JsonArray`, and raw values, carries `JsonOptions` and a JSON path, and exposes typed access through `Get*`, `Get<T>`, indexers, `Serialize`, and `Deserialize`.
- `JsonObject` and `JsonArray` are the mutable container types. Keep their option propagation, naming behavior, paths, and conversion through `IImplicitJsonValue.AsJsonValue()` consistent with `JsonValue`.
- `JsonOptions` owns parser flags, naming and comparison policies, custom converters, maximum dynamic depth, infinity handling, dictionary-key behavior, and `JsonOptionsSerializerContext`. Use the same options instance throughout recursive work.
- `Serialization/JsonReader.cs` parses text into the LightJson value model. `JsonWriter.cs` emits JSON/JSON5, and `JsonToonWriter.cs` emits TOON. Do not route these formats through `System.Text.Json`; its metadata is used to describe CLR types, not to replace the LightJson reader/writers.

## Serialization and deserialization flow

- Public entry points in `JsonValue` and `JsonOptions` delegate CLR conversion to `Serialization/JsonSerializer.cs` and `Serialization/JsonDeserializer.cs`.
- Primitive and LightJson-native values are handled directly. User converters in `JsonOptions.Converters` are considered before built-in `JsonOptions.RequiredConverters`; preserve that override behavior in both directions.
- `IJsonSerializable<TSelf>` is the explicit custom contract. Its helper discovers and invokes the static methods dynamically and caches reflection results. Keep this path trimming-aware and covered by `IJsonSerializableTests`.
- Remaining objects use `JsonOptionsSerializerContext`: `JsonTypeInfoKind.Object`, `Enumerable`, and `Dictionary` drive recursive conversion. `JsonOptions` installs a reflection-backed resolver only when dynamic code is supported.
- For Native AOT or trimming-sensitive use, require a source-generated `JsonSerializerContext` containing every root, nested collection, and dictionary type. Missing metadata must fail clearly rather than silently switching to reflection.
- Enforce `DynamicObjectMaxDepth` on every recursive path. Preserve exception wrapping around converter and dynamic-contract failures so callers retain type/path context.

Inspect both serializer and deserializer before changing dispatch order: the placement of `IJsonSerializable<TSelf>`, converters, and metadata handling is not identical in every recursive path.

## Converters

- `Converters/JsonConverter.cs` defines type matching, serialization, deserialization, and optional schema generation. `JsonConverter<T>` is the callback-based convenience implementation.
- Keep `CanSerialize` precise because the same matcher participates in both serialization and deserialization.
- Return LightJson values from `Serialize` and an object assignable to the requested CLR type from `Deserialize`.
- When a converter changes a type's JSON shape, override `GetSchema(JsonOptions)` and validate both conversion and schema generation.
- Follow the formatting/parsing conventions of the nearest built-in converter instead of introducing a second representation for a similar CLR type.

## JSON, JSON5, and TOON

- JSON5 acceptance is controlled by `JsonSerializationFlags`; `JsonSerializationFlags.Json5` is the combined preset. Preserve strict JSON behavior when individual flags are not enabled.
- Keep reader/scanner changes paired with focused malformed-input and position/error tests.
- Writer changes must preserve naming policy, string encoding, indentation, raw values, and configured infinity handling.
- TOON behavior is fixture-driven under `Sources/LightJsonTests/ToonTests`; preserve newline normalization and existing option semantics for delimiter, indentation, key folding, and flatten depth.

## Local validation

From the repository root, use the relevant focused tests before the full project:

```powershell
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~IJsonSerializableTests|FullyQualifiedName~AotSerializationTests"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~JsonConvertersTests|FullyQualifiedName~PrimitiveConvertersTests"
dotnet test Sources/LightJsonTests/LightJsonTests.csproj --filter "FullyQualifiedName~Json5SerializationTests|FullyQualifiedName~JsonToonWriterTests|FullyQualifiedName~ToonTests"
```

Also run schema tests when conversion shape or `GetSchema` changes, and `SystemTextJsonCompatibilityTests` when touching `JsonValueInternalConverter` or metadata interop.
