using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using LightJson;
using LightJson.Serialization;
using LightJsonTests.ToonTests;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LightJsonTests;

[TestClass]
[TestCategory ( "JSON5" )]
public class GeneratedJson5Tests {
    public static IEnumerable<object []> Json5Cases () => Enumerable.Range ( 0, 520 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( Json5Cases ), DynamicDataSourceType.Method )]
    public void Json5_DeserializeAndSerialize_AcceptsJson5Surface ( int caseId ) {
        var options = new JsonOptions { SerializationFlags = JsonSerializationFlags.Json5 };
        var branch = caseId % 10;
        var json = branch switch {
            0 => $"{{ // comment\n key: 'value-{caseId}',\n count: +{caseId},\n }}",
            1 => $"{{ list: [{caseId}, {caseId + 1},], text: 'single-quoted' }}",
            2 => $"{{ hex: 0x{(caseId % 255).ToString ( "X" )}, decimal: .5 }}",
            3 => $"{{ trailing: {caseId}., nested: {{ child: 'ok' }} }}",
            4 => $"{{ /* block */ flag: {(caseId % 2 == 0).ToString ().ToLowerInvariant ()} }}",
            5 => $"{{ number: {caseId}_000 }}",
            6 => $"{{ text: \"line{caseId}\\\nnext\" }}",
            7 => $"[{{ id: {caseId}, name: 'a' }}, {{ id: {caseId + 1}, name: 'b' }},]",
            8 => "{ nan: NaN, inf: Infinity, neg: -Infinity }",
            _ => "{ \"quoted-key\": 'mixed', unquoted: [+.5, 0xF,], }"
        };

        var value = options.Deserialize ( json );
        Assert.IsTrue ( value.IsJsonObject || value.IsJsonArray );

        var json5 = options.SerializeJson5 ( value );
        var reparsed = options.Deserialize ( json5 );
        Assert.AreEqual ( value.Type, reparsed.Type );

        if (branch == 8) {
            Assert.IsTrue ( double.IsNaN ( value [ "nan" ].GetNumber () ) );
            Assert.IsTrue ( double.IsPositiveInfinity ( value [ "inf" ].GetNumber () ) );
            Assert.IsTrue ( double.IsNegativeInfinity ( value [ "neg" ].GetNumber () ) );
        }
    }
}

[TestClass]
[TestCategory ( "TOON" )]
public class GeneratedToonFixtureTests : ToonTestBase {
    public static IEnumerable<object []> ToonFixtures () => new [] {
        "arrays-nested.json",
        "arrays-objects.json",
        "arrays-primitive.json",
        "arrays-tabular.json",
        "delimiters.json",
        "key-folding.json",
        "objects.json",
        "primitives.json",
        "whitespace.json"
    }.Select ( fixture => new object [] { fixture } );

    [DataTestMethod]
    [DynamicData ( nameof ( ToonFixtures ), DynamicDataSourceType.Method )]
    public void Toon_Fixtures_SerializeAccordingToSpecification ( string fixture ) {
        RunEncodeTests ( fixture );
    }
}

[TestClass]
[TestCategory ( "AOT" )]
public class GeneratedAotTests {
    public static IEnumerable<object []> AotCases () => Enumerable.Range ( 0, 330 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( AotCases ), DynamicDataSourceType.Method )]
    public void Aot_SerializerContext_CoversMappedAndUnmappedShapes ( int caseId ) {
        var options = new JsonOptions { SerializerContext = GeneratedCoverageJsonContext.Default };
        var branch = caseId % 6;

        if (branch == 0) {
            var model = CreateAotModel ( caseId );
            var json = options.Serialize ( model );
            Assert.AreEqual ( model.Name, json [ "Name" ].GetString () );
        }
        else if (branch == 1) {
            var amount = (caseId + 0.5).ToString ( CultureInfo.InvariantCulture );
            var model = options.Deserialize ( $"{{\"Name\":\"aot-{caseId}\",\"Count\":{caseId},\"Enabled\":true,\"Nested\":{{\"Code\":\"n{caseId}\",\"Amount\":{amount}}}}}" ).Get<GeneratedCoverageAotModel> ();
            Assert.AreEqual ( $"aot-{caseId}", model.Name );
            Assert.AreEqual ( caseId, model.Count );
        }
        else if (branch == 2) {
            var list = new List<GeneratedCoverageAotModel> { CreateAotModel ( caseId ), CreateAotModel ( caseId + 1 ) };
            var json = options.Serialize ( list );
            Assert.AreEqual ( 2, json.GetJsonArray ().Count );
        }
        else if (branch == 3) {
            var dict = new Dictionary<string, GeneratedCoverageAotModel> { [ "one" ] = CreateAotModel ( caseId ) };
            var json = options.Serialize ( dict );
            Assert.AreEqual ( $"aot-{caseId}", json [ "one" ] [ "Name" ].GetString () );
        }
        else if (branch == 4) {
            var json = options.Serialize ( CreateAotModel ( caseId ) ).ToString ();
            var roundTrip = options.Deserialize ( json ).Get<GeneratedCoverageAotModel> ();
            Assert.AreEqual ( caseId, roundTrip.Count );
        }
        else {
            Assert.ThrowsException<JsonException> ( () => options.Serialize ( new GeneratedCoverageUnmappedModel { Name = $"missing-{caseId}" } ) );
        }
    }

    private static GeneratedCoverageAotModel CreateAotModel ( int caseId ) => new () {
        Name = $"aot-{caseId}",
        Count = caseId,
        Enabled = caseId % 2 == 0,
        Nested = new GeneratedCoverageAotNested { Code = $"n{caseId}", Amount = caseId + 0.5m }
    };
}
