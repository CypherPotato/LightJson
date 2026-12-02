using System;
using System.Collections.Generic;
using System.Linq;
using LightJson;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LightJsonTests;

[TestClass]
[TestCategory ( "API Behavior" )]
public class GeneratedApiBehaviorTests {
    public static IEnumerable<object []> PrimitiveCases () => Enumerable.Range ( 0, 220 ).Select ( i => new object [] { i } );
    public static IEnumerable<object []> ObjectAndArrayCases () => Enumerable.Range ( 0, 220 ).Select ( i => new object [] { i } );
    public static IEnumerable<object []> EvaluationCases () => Enumerable.Range ( 0, 220 ).Select ( i => new object [] { i } );
    public static IEnumerable<object []> RoundTripCases () => Enumerable.Range ( 0, 220 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( PrimitiveCases ), DynamicDataSourceType.Method )]
    public void ApiBehavior_PrimitiveAccessors_KeepExpectedSemantics ( int caseId ) {
        var selector = caseId % 11;
        JsonValue value = selector switch {
            0 => new JsonValue ( caseId ),
            1 => new JsonValue ( caseId + 0.25 ),
            2 => new JsonValue ( caseId % 2 == 0 ),
            3 => new JsonValue ( $"value-{caseId}" ),
            4 => JsonValue.Null,
            5 => JsonValue.Undefined,
            6 => new JsonValue ( 'x' ),
            7 => new JsonValue ( new JsonArray ( new object? [] { caseId, $"item-{caseId}", caseId % 2 == 0 } ) ),
            8 => new JsonValue ( new JsonObject { [ "id" ] = caseId, [ "name" ] = $"name-{caseId}" } ),
            9 => JsonValue.Serialize ( caseId * 1000L ),
            _ => JsonValue.Serialize ( (decimal) caseId / 3 )
        };

        if (value.IsNumber) {
            Assert.AreEqual ( (int) value.GetNumber (), value.GetInteger () );
            Assert.IsNotNull ( value.TryGet<int> () );
        }
        else if (value.IsBoolean) {
            Assert.AreEqual ( caseId % 2 == 0, value.GetBoolean () );
        }
        else if (value.IsString) {
            Assert.IsTrue ( value.GetString ().Length > 0 );
            Assert.AreEqual ( value.GetString (), value.TryGet<string> () );
        }
        else if (value.IsJsonArray) {
            Assert.AreEqual ( 3, value.GetJsonArray ().Count );
            Assert.AreEqual ( caseId, value.TryGet<int> ( 0 ) );
        }
        else if (value.IsJsonObject) {
            Assert.AreEqual ( caseId, value.TryGet<int> ( "id" ) );
            Assert.IsTrue ( value [ "missing" ].IsNull );
        }
        else {
            Assert.IsNull ( value.MaybeNull () );
            Assert.IsNull ( value.TryGet<string> () );
        }
    }

    [DataTestMethod]
    [DynamicData ( nameof ( ObjectAndArrayCases ), DynamicDataSourceType.Method )]
    public void ApiBehavior_ObjectAndArrayOperations_KeepExpectedSemantics ( int caseId ) {
        var options = caseId % 2 == 0 ? JsonOptions.Default : new JsonOptions ( JsonOptionsDefaults.Web );
        var obj = options.CreateJsonObject ();
        obj [ "id" ] = caseId;
        obj [ "name" ] = $"name-{caseId}";
        obj [ "active" ] = caseId % 3 == 0;
        obj.AddIfNotNull ( "optional", caseId % 5 == 0 ? JsonValue.Null : new JsonValue ( $"opt-{caseId}" ) );

        var arr = options.CreateJsonArray ();
        arr.Add ( obj );
        arr.Add ( caseId );
        arr.Add ( $"tail-{caseId}" );

        var root = new JsonObject { [ "items" ] = arr, [ "meta" ] = obj };
        var value = root.AsJsonValue ();

        Assert.AreEqual ( caseId, value [ "items" ] [ 0 ] [ "id" ].GetInteger () );
        Assert.AreEqual ( $"tail-{caseId}", value [ "items" ] [ 2 ].GetString () );
        Assert.AreEqual ( caseId % 5 != 0, obj [ "optional" ].IsDefined );

        value [ "meta" ].GetJsonObject () [ "removed" ] = JsonValue.Undefined;
        Assert.IsFalse ( value [ "meta" ] [ "removed" ].IsDefined );

        var copy = JsonValue.Deserialize ( value.ToString () );
        Assert.AreEqual ( value [ "meta" ] [ "name" ].GetString (), copy [ "meta" ] [ "name" ].GetString () );
    }

    [DataTestMethod]
    [DynamicData ( nameof ( EvaluationCases ), DynamicDataSourceType.Method )]
    public void ApiBehavior_TryGetAndEvaluation_ReturnDefaultsOnlyWhenNeeded ( int caseId ) {
        var value = JsonValue.Deserialize ( $$"""
        {
            "number": {{caseId}},
            "text": "case-{{caseId}}",
            "items": [{{caseId}}, {{caseId + 1}}, {{caseId + 2}}],
            "nested": { "enabled": {{(caseId % 2 == 0).ToString ().ToLowerInvariant ()}} }
        }
        """ );

        Assert.AreEqual ( caseId, value.TryGet<int> ( "number" ) );
        Assert.AreEqual ( $"case-{caseId}", value.TryGet<string> ( "text" ) );
        Assert.AreEqual ( caseId + 1, value [ "items" ].TryGet<int> ( 1 ) );

        var doubled = value [ "number" ].TryEvaluate ( v => v.GetInteger () * 2, -1 );
        Assert.AreEqual ( caseId * 2, doubled );

        var fallback = value [ "missing" ].TryEvaluate ( v => v.GetString (), "fallback" );
        Assert.AreEqual ( "fallback", fallback );

        var first = value [ "text" ].TryEvaluateFirst ( [
            v => throw new InvalidOperationException (),
            v => v.GetString ().ToUpperInvariant ()
        ], "none" );
        Assert.AreEqual ( $"CASE-{caseId}", first );
    }

    [DataTestMethod]
    [DynamicData ( nameof ( RoundTripCases ), DynamicDataSourceType.Method )]
    public void ApiBehavior_ComplexRoundTrips_PreserveReadableShape ( int caseId ) {
        var model = new GeneratedCoverageContainer {
            Id = Guid.Parse ( $"00000000-0000-0000-0000-{caseId % 1000000000000:000000000000}" ),
            CreatedAt = new DateTime ( 2026, 1, 1 ).AddMinutes ( caseId ),
            DueDate = new DateOnly ( 2026, 1, 1 ).AddDays ( caseId % 28 ),
            Time = new TimeOnly ( caseId % 24, caseId % 60 ),
            Duration = TimeSpan.FromSeconds ( caseId ),
            Link = new Uri ( $"https://example.com/{caseId}" ),
            Payload = [ (byte) (caseId % 255), (byte) ((caseId + 1) % 255) ],
            Scores = new Dictionary<string, int> { [ "a" ] = caseId, [ "b" ] = caseId + 1 },
            Status = (GeneratedCoverageStatus) (caseId % 4),
            People = [
                new GeneratedCoveragePerson {
                    Name = $"person-{caseId}",
                    Age = 20 + caseId % 50,
                    Active = caseId % 2 == 0,
                    Score = caseId / 10.0,
                    Tags = [ "alpha", $"case-{caseId}" ],
                    Address = new GeneratedCoverageAddress { City = "São Paulo", Zip = $"{caseId:00000}" }
                }
            ]
        };

        var json = JsonValue.Serialize ( model );
        Assert.AreEqual ( model.Id.ToString (), json [ "Id" ].GetString () );
        Assert.AreEqual ( model.People [ 0 ].Name, json [ "People" ] [ 0 ] [ "Name" ].GetString () );

        var deserialized = json.Get<GeneratedCoverageContainer> ();
        Assert.AreEqual ( model.Id, deserialized.Id );
        Assert.AreEqual ( model.People [ 0 ].Address!.Zip, deserialized.People [ 0 ].Address!.Zip );
    }
}
