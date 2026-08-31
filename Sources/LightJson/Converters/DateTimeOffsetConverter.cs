using System;
using System.Globalization;
using LightJson.Schema;

namespace LightJson.Converters;

/// <summary>
/// Represents an Json Converter which can serialize and deserialize <see cref="DateTimeOffset"/> values.
/// </summary>
public sealed class DateTimeOffsetConverter : JsonConverter {
	/// <inheritdoc/>
	public override bool CanSerialize ( Type type, JsonOptions currentOptions ) {
		return type == typeof ( DateTimeOffset );
	}

	/// <inheritdoc/>
	public override object Deserialize ( JsonValue value, Type requestedType, JsonOptions currentOptions ) {
		return DateTimeOffset.ParseExact ( value.GetString (), "o", CultureInfo.InvariantCulture, DateTimeStyles.None );
	}

	/// <inheritdoc/>
	public override JsonValue Serialize ( object value, JsonOptions currentOptions ) {
		DateTimeOffset dateTimeOffset = (DateTimeOffset) value;
		return new JsonValue ( dateTimeOffset.ToString ( "o", CultureInfo.InvariantCulture ), currentOptions );
	}

	/// <inheritdoc/>
	public override JsonSchema GetSchema ( JsonOptions options ) {
		return JsonSchema.CreateStringSchema ( format: JsonSchemaStringFormat.DateTime, description: "ISO 8601 date-time string with UTC offset" );
	}
}
