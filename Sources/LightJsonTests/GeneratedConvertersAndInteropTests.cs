using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using LightJson;
using LightJson.Converters;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LightJsonTests;

[TestClass]
[TestCategory ( "Converters" )]
public class GeneratedConvertersTests {
    public static IEnumerable<object []> ConverterCases () => Enumerable.Range ( 0, 330 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( ConverterCases ), DynamicDataSourceType.Method )]
    public void Converters_RoundTripAndSchema_KeepBuiltInContracts ( int caseId ) {
        var options = new JsonOptions ();
        var branch = caseId % 11;

        switch (branch) {
            case 0:
                var guid = Guid.Parse ( $"00000000-0000-0000-0000-{caseId % 1000000000000:000000000000}" );
                Assert.AreEqual ( guid, options.Serialize ( guid ).Get<Guid> () );
                var guidSchema = options.GetJsonConverter ( typeof ( Guid ) )!.GetSchema ( options );
                Assert.IsNotNull ( guidSchema );
                Assert.AreEqual ( "string", guidSchema.AsJsonValue () [ "type" ].GetString () );
                break;
            case 1:
                var dateTime = new DateTime ( 2026, 1, 1, 12, 0, 0 ).AddMinutes ( caseId );
                Assert.AreEqual ( dateTime, options.Serialize ( dateTime ).Get<DateTime> () );
                break;
            case 2:
                var dateOnly = new DateOnly ( 2026, 1, 1 ).AddDays ( caseId % 28 );
                Assert.AreEqual ( dateOnly, options.Serialize ( dateOnly ).Get<DateOnly> () );
                break;
            case 3:
                var timeOnly = new TimeOnly ( caseId % 24, caseId % 60, caseId % 60 );
                Assert.AreEqual ( timeOnly, options.Serialize ( timeOnly ).Get<TimeOnly> () );
                break;
            case 4:
                var span = TimeSpan.FromMilliseconds ( caseId * 17 );
                Assert.AreEqual ( span, options.Serialize ( span ).Get<TimeSpan> () );
                break;
            case 5:
                var bytes = new [] { (byte) (caseId % 255), (byte) ((caseId + 7) % 255), (byte) ((caseId + 13) % 255) };
                CollectionAssert.AreEqual ( bytes, options.Serialize ( bytes ).Get<byte []> () );
                break;
            case 6:
                var uri = new Uri ( $"https://example.com/path/{caseId}?q={caseId % 7}" );
                Assert.AreEqual ( uri, options.Serialize ( uri ).Get<Uri> () );
                break;
            case 7:
                var ip = IPAddress.Parse ( $"192.168.{caseId % 255}.{(caseId + 1) % 255}" );
                Assert.AreEqual ( ip, options.Serialize ( ip ).Get<IPAddress> () );
                break;
            case 8:
                var ch = (char) (65 + caseId % 26);
                Assert.AreEqual ( ch, options.Serialize ( ch ).Get<char> () );
                break;
            case 9:
                var status = (GeneratedCoverageStatus) (caseId % 4);
                Assert.AreEqual ( status, options.Serialize ( status ).Get<GeneratedCoverageStatus> () );
                break;
            default:
                var converter = new JsonConverter<GeneratedCoverageAddress> (
                    value => new GeneratedCoverageAddress { City = value [ "city" ].GetString (), Zip = value [ "zip" ].GetString () },
                    value => new JsonObject { [ "city" ] = value.City, [ "zip" ] = value.Zip } );
                options.Converters.Add ( converter );
                var address = new GeneratedCoverageAddress { City = $"city-{caseId}", Zip = $"{caseId:00000}" };
                Assert.AreEqual ( address, options.Serialize ( address ).Get<GeneratedCoverageAddress> () );
                break;
        }
    }
}

[TestClass]
[TestCategory ( "System.Text.Json Interop" )]
public class GeneratedSystemTextJsonInteropTests {
    public static IEnumerable<object []> InteropCases () => Enumerable.Range ( 0, 220 ).Select ( i => new object [] { i } );

    [DataTestMethod]
    [DynamicData ( nameof ( InteropCases ), DynamicDataSourceType.Method )]
    public void SystemTextJsonInterop_SerializesAndDeserializesLightJsonValues ( int caseId ) {
        var value = (caseId % 4) switch {
            0 => JsonValue.Deserialize ( $$"""{"id":{{caseId}},"name":"case-{{caseId}}","items":[1,2,3]}""" ),
            1 => new JsonArray ( new object? [] { caseId, $"case-{caseId}", caseId % 2 == 0 } ).AsJsonValue (),
            2 => new JsonValue ( $"text-{caseId}" ),
            _ => new JsonObject { [ "flag" ] = caseId % 2 == 0, [ "score" ] = caseId + 0.5 }.AsJsonValue ()
        };

        var json = JsonSerializer.Serialize ( value );
        var roundTrip = JsonSerializer.Deserialize<JsonValue> ( json );

        Assert.AreEqual ( value.ToString (), roundTrip.ToString () );

        if (value.IsJsonObject) {
            var obj = JsonSerializer.Deserialize<JsonObject> ( json );
            Assert.AreEqual ( value.GetJsonObject ().Count, obj!.Count );
        }
        else if (value.IsJsonArray) {
            var arr = JsonSerializer.Deserialize<JsonArray> ( json );
            Assert.AreEqual ( value.GetJsonArray ().Count, arr!.Count );
        }
    }
}
