using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using LightJson;
using LightJson.Schema;
using LightJson.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LightJsonTests;

[TestClass]
[TestCategory ( "JSON Schema" )]
public class GeneratedJsonSchemaTests {
    public static IEnumerable<object []> SchemaCases () => Enumerable.Range ( 0, 740 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( SchemaCases ), DynamicDataSourceType.Method )]
    public void JsonSchema_ValidationAndInference_CoversSchemaShapes ( int caseId ) {
        var branch = caseId % 10;

        switch (branch) {
            case 0:
                Assert.IsTrue ( JsonSchema.CreateStringSchema ( minLength: caseId % 5, maxLength: 20, pattern: "^[a-z0-9-]+$" ).Validate ( new JsonValue ( $"abc-{caseId}" ) ).IsValid );
                break;
            case 1:
                Assert.IsFalse ( JsonSchema.CreateStringSchema ( enums: [ "red", "green", "blue" ] ).Validate ( new JsonValue ( $"missing-{caseId}" ) ).IsValid );
                break;
            case 2:
                Assert.IsTrue ( JsonSchema.CreateNumberSchema ( minimum: 0, maximum: 1000, multipleOf: 1 ).Validate ( new JsonValue ( caseId ) ).IsValid );
                break;
            case 3:
                Assert.IsFalse ( JsonSchema.CreateNumberSchema ( exclusiveMinimum: caseId + 1 ).Validate ( new JsonValue ( caseId ) ).IsValid );
                break;
            case 4:
                Assert.IsTrue ( JsonSchema.CreateArraySchema ( JsonSchema.CreateNumberSchema (), minItems: 1, maxItems: 5 ).Validate ( new JsonArray ( new object? [] { caseId, caseId + 1 } ).AsJsonValue () ).IsValid );
                break;
            case 5:
                Assert.IsFalse ( JsonSchema.CreateArraySchema ( JsonSchema.CreateStringSchema (), uniqueItems: true ).Validate ( new JsonArray ( new object? [] { "same", "same" } ).AsJsonValue () ).IsValid );
                break;
            case 6:
                var objectSchema = JsonSchema.CreateObjectSchema (
                    new Dictionary<string, JsonSchema> {
                        [ "id" ] = JsonSchema.CreateNumberSchema (),
                        [ "name" ] = JsonSchema.CreateStringSchema ( minLength: 1 )
                    },
                    [ "id", "name" ] );
                Assert.IsTrue ( objectSchema.Validate ( new JsonObject { [ "id" ] = caseId, [ "name" ] = $"name-{caseId}" }.AsJsonValue () ).IsValid );
                break;
            case 7:
                var requiredSchema = JsonSchema.CreateObjectSchema (
                    new Dictionary<string, JsonSchema> { [ "required" ] = JsonSchema.CreateBooleanSchema () },
                    [ "required" ] );
                Assert.IsFalse ( requiredSchema.Validate ( new JsonObject { [ "other" ] = true }.AsJsonValue () ).IsValid );
                break;
            case 8:
                var schema = JsonSchema.CreateFromType<GeneratedCoverageContainer> ( new JsonOptions ( JsonOptionsDefaults.Web ) );
                var json = schema.AsJsonValue ();
                Assert.AreEqual ( "object", json [ "type" ].GetString () );
                Assert.IsTrue ( json [ "properties" ].IsJsonObject );
                break;
            default:
                var nullable = JsonSchema.CreateStringSchema ().Nullable ();
                Assert.IsTrue ( nullable.Validate ( JsonValue.Null ).IsValid );
                Assert.IsFalse ( nullable.CombineType ( JsonValueType.Number ).Validate ( new JsonValue ( true ) ).IsValid );
                break;
        }
    }
}

[TestClass]
[TestCategory ( "JSON Structure Validation" )]
public class GeneratedJsonStructureValidationTests {
    public static IEnumerable<object []> StructureCases () => Enumerable.Range ( 0, 330 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( StructureCases ), DynamicDataSourceType.Method )]
    public void JsonStructureValidation_CompareStructures_ReturnsExpectedResult ( int caseId ) {
        var validator = new JsonStructureValidator {
            AllowEmptyArrays = caseId % 3 != 0,
            AllowNullValues = caseId % 4 != 0,
            IgnoreEmptyObjects = caseId % 5 != 0
        };
        var branch = caseId % 6;

        var input = branch switch {
            0 => JsonValue.Deserialize ( $$"""{"id":{{caseId}},"name":"item","items":[{"a":1}]}""" ),
            1 => JsonValue.Deserialize ( $$"""{"id":"{{caseId}}","name":"item"}""" ),
            2 => JsonValue.Deserialize ( """{"items":[]}""" ),
            3 => JsonValue.Deserialize ( """{"nested":{"a":1,"b":true}}""" ),
            4 => JsonValue.Deserialize ( """{"nullable":null}""" ),
            _ => JsonValue.Deserialize ( """[{"id":1,"ok":true}]""" )
        };
        var expected = branch switch {
            0 => JsonValue.Deserialize ( """{"id":0,"name":"","items":[{"a":0}]}""" ),
            1 => JsonValue.Deserialize ( """{"id":0,"name":""}""" ),
            2 => JsonValue.Deserialize ( """{"items":[0]}""" ),
            3 => JsonValue.Deserialize ( """{"nested":{"a":0,"b":false}}""" ),
            4 => JsonValue.Deserialize ( """{"nullable":""}""" ),
            _ => JsonValue.Deserialize ( """[{"id":0,"ok":false}]""" )
        };

        var result = validator.CheckStructure ( input, expected );
        var shouldPass = branch is 0 or 3 or 5 || (branch == 2 && validator.AllowEmptyArrays) || (branch == 4 && validator.AllowNullValues);

        Assert.AreEqual ( shouldPass, result.Success, result.Error );
        Assert.AreEqual ( shouldPass, validator.StructureEquals ( input, expected ) );
    }
}

[TestClass]
[TestCategory ( "JsonOptions" )]
public class GeneratedJsonOptionsTests {
    public static IEnumerable<object []> OptionsCases () => Enumerable.Range ( 0, 440 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( OptionsCases ), DynamicDataSourceType.Method )]
    public async Task JsonOptions_ApiAndConfiguration_AreRespected ( int caseId ) {
        var branch = caseId % 10;

        switch (branch) {
            case 0:
                var web = new JsonOptions ( JsonOptionsDefaults.Web );
                Assert.AreEqual ( "value", web.Deserialize ( """{"Some Value":"value"}""" ) [ "someValue" ].GetString () );
                Assert.AreEqual ( caseId, web.Deserialize ( $$"""{ "n": "{{caseId}}" }""" ) [ "n" ].GetInteger () );
                break;
            case 1:
                var copySource = new JsonOptions { WriteIndented = true, AllowNumbersAsStrings = true, ThrowOnDuplicateObjectKeys = true };
                var copy = new JsonOptions ( copySource );
                Assert.IsTrue ( copy.WriteIndented );
                Assert.IsTrue ( copy.AllowNumbersAsStrings );
                Assert.IsTrue ( copy.ThrowOnDuplicateObjectKeys );
                break;
            case 2:
                var naming = new JsonOptions { NamingPolicy = JsonNamingPolicy.CamelCase };
                Assert.IsTrue ( naming.SerializeJson ( new GeneratedCoveragePerson { Name = "Ana", Age = caseId } ).Contains ( "name" ) );
                break;
            case 3:
                var duplicateStrict = new JsonOptions { ThrowOnDuplicateObjectKeys = true };
                Assert.ThrowsException<JsonParseException> ( () => duplicateStrict.Deserialize ( """{"a":1,"a":2}""" ) );
                break;
            case 4:
                var relaxed = new JsonOptions { SerializationFlags = JsonSerializationFlags.Json5 };
                Assert.IsTrue ( relaxed.IsValidJson ( "{ key: 'value', }" ) );
                break;
            case 5:
                var utf8 = JsonOptions.Default.SerializeUtf8Bytes ( new { Value = caseId } );
                Assert.IsTrue ( JsonOptions.Default.IsValidJson ( utf8, Encoding.UTF8 ) );
                Assert.AreEqual ( caseId, JsonOptions.Default.Deserialize ( utf8, Encoding.UTF8 ) [ "Value" ].GetInteger () );
                break;
            case 6:
                var encoder = new JsonOptions { StringEncoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                Assert.AreEqual ( "São Paulo", encoder.Deserialize ( encoder.SerializeJson ( new { City = "São Paulo" } ) ) [ "City" ].GetString () );
                break;
            case 7:
                var schema = JsonOptions.Default.CreateJsonSchema ( """{"type":"string","minLength":1}""" );
                Assert.IsTrue ( schema.Validate ( new JsonValue ( $"x{caseId}" ) ).IsValid );
                break;
            case 8:
                var result = await JsonOptions.Default.TryDeserializeAsync<GeneratedCoveragePerson> ( $$"""{"Name":"n{{caseId}}","Age":{{caseId}},"Active":true,"Score":1.5,"Tags":["a"]}""" );
                Assert.IsTrue ( result.Success );
                Assert.AreEqual ( caseId, result.ResultObject!.Age );
                break;
            default:
                var validity = await JsonOptions.Default.IsValidJsonAsync ( $$"""{"id":{{caseId}}}""" );
                Assert.IsTrue ( validity );
                break;
        }
    }
}
