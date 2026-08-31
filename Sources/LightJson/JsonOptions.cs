using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LightJson.Converters;
using LightJson.Schema;
using LightJson.Serialization;
using JsonConverter = LightJson.Converters.JsonConverter;

namespace LightJson;

#nullable enable

/// <summary>
/// Provides options and configurations for using the LightJson library.
/// </summary>
public sealed class JsonOptions {
	private const string JsonEncodingObsoleteMessage = "JSON text is always UTF-8. Use the overload without an Encoding parameter.";
	private readonly static JsonOptions _default;

	internal static JsonConverter [] RequiredConverters;

	static JsonOptions () {
		RequiredConverters = [
			new ByteArrayConverter(),
			new GuidConverter(),
			new EnumConverter(),
			new DateTimeConverter(),
			new DateTimeOffsetConverter(),
			new DateOnlyConverter(),
			new TimeOnlyConverter(),
			new TimeSpanConverter(),
			new CharConverter(),
			new IpAddressConverter(),
			new UriConverter(),
			new ExceptionConverter()
		];
		_default = new JsonOptions ();
	}

	/// <summary>
	/// Gets the default <see cref="JsonOptions"/> object.
	/// </summary>
	public static JsonOptions Default { get => _default; }

	/// <summary>
	/// Gets or sets serialization flags to the <see cref="Serialization.JsonReader"/>.
	/// </summary>
	public JsonSerializationFlags SerializationFlags { get; set; } = default;

	/// <summary>
	/// Gets or sets whether the JSON serializer should write indentend, pretty formatted
	/// outputs.
	/// </summary>
	public bool WriteIndented { get; set; } = false;

	/// <summary>
	/// Gets or sets the default string comparer used for comparing properties names.
	/// </summary>
	public StringComparer PropertyNameComparer { get; set; } = StringComparer.Ordinal;

	/// <summary>
	/// Gets or sets an list of <see cref="JsonConverter"/>.
	/// </summary>
	public IList<JsonConverter> Converters { get; set; } = [];

	/// <summary>
	/// Gets or sets the function that transforms the property name of a JSON object to JSON output.
	/// </summary>
	public JsonNamingPolicy? NamingPolicy { get; set; }

	/// <summary>
	/// Gets or sets the encoder to use when encoding strings, or <see langword="null"/> to use the default encoder.
	/// </summary>
	public JavaScriptEncoder? StringEncoder { get; set; }

	/// <summary>
	/// Gets or sets an boolean indicating where the JSON parser should throw on duplicated object keys.
	/// </summary>
	public bool ThrowOnDuplicateObjectKeys { get; set; } = false;

	/// <summary>
	/// Gets or sets the maximum depth for serializing or deserializing objects.
	/// </summary>
	public int DynamicObjectMaxDepth { get; set; } = 64;

	/// <summary>
	/// Gets or sets whether the JSON deserializer should allow parsing string JSON values into numeric
	/// types.
	/// </summary>
	public bool AllowNumbersAsStrings { get; set; } = false;

	/// <summary>
	/// Gets or sets the context for serializing and deserializing JSON data with options.
	/// </summary>
	public JsonOptionsSerializerContext? SerializerContext { get; set; }

	/// <summary>
	/// Gets or sets the output for the JSON writer when writing double Infinity numbers.
	/// </summary>
	public JsonInfinityHandleOption InfinityHandler { get; set; } = JsonInfinityHandleOption.WriteNull;

	/// <summary>
	/// Gets or sets whether dictionary keys should be written to JSON in the exact way they come (true) or if they should respect the <see cref="JsonNamingPolicy"/> of these options (false).
	/// </summary>
	public bool PreserveDictionaryNamingPolicy { get; set; } = false;

	/// <summary>
	/// Creates an new <see cref="JsonOptions"/> instance with default parameters.
	/// </summary>
	public JsonOptions () {
		if (RuntimeFeature.IsDynamicCodeSupported) {
#pragma warning disable IL2026, IL3050
			this.SerializerContext = new JsonOptionsSerializerContext ();
#pragma warning restore IL2026, IL3050
		}
	}

	/// <summary>
	/// Creates an new <see cref="JsonOptions"/> instance with predefined set of options.
	/// </summary>
	/// <param name="defaults">The <see cref="JsonOptionsDefaults"/> to inherit properties.</param>
	public JsonOptions ( JsonOptionsDefaults defaults ) : this () {
		if (defaults == JsonOptionsDefaults.Web) {
			this.NamingPolicy = JsonNamingPolicy.CamelCase;
			this.PropertyNameComparer = JsonSanitizedComparer.Instance;
			this.AllowNumbersAsStrings = true;
		}
		else if (defaults != JsonOptionsDefaults.General) {
			throw new ArgumentOutOfRangeException ( nameof ( defaults ) );
		}
	}

	/// <summary>
	/// Creates a new <see cref="JsonOptions"/> instance by copying properties from an existing <see cref="JsonOptions"/> instance.
	/// </summary>
	/// <param name="options">The <see cref="JsonOptions"/> instance to copy properties from.</param>
	public JsonOptions ( JsonOptions options ) : this () {
		this.SerializationFlags = options.SerializationFlags;
		this.WriteIndented = options.WriteIndented;
		this.PropertyNameComparer = options.PropertyNameComparer;
		this.Converters = options.Converters;
		this.NamingPolicy = options.NamingPolicy;
		this.StringEncoder = options.StringEncoder;
		this.ThrowOnDuplicateObjectKeys = options.ThrowOnDuplicateObjectKeys;
		this.DynamicObjectMaxDepth = options.DynamicObjectMaxDepth;
		this.AllowNumbersAsStrings = options.AllowNumbersAsStrings;
		this.SerializerContext = options.SerializerContext;
		this.InfinityHandler = options.InfinityHandler;
	}

	/// <summary>
	/// Creates an new empty <see cref="JsonObject"/> instance using this <see cref="JsonOptions"/> 
	/// options.
	/// </summary>
	public JsonObject CreateJsonObject () => new JsonObject ( this );

	/// <summary>
	/// Creates an new empty <see cref="JsonArray"/> instance using this <see cref="JsonOptions"/> 
	/// options.
	/// </summary>
	public JsonArray CreateJsonArray () => new JsonArray ( this );

	/// <summary>
	/// Creates a new <see cref="JsonArray"/> instance using this <see cref="JsonOptions"/> options and populates it with the specified items.
	/// </summary>
	/// <param name="items">The items to populate the array with.</param>
	public JsonArray CreateJsonArray ( params IEnumerable<object?> items ) => new JsonArray ( this, items );

	/// <summary>
	/// Creates a new <see cref="JsonSchema"/> instance from a JSON schema string.
	/// </summary>
	/// <param name="jsonSchemaString">The JSON schema string.</param>
	/// <returns>A new <see cref="JsonSchema"/> instance.</returns>
	public JsonSchema CreateJsonSchema ( string jsonSchemaString ) {
		var jsonObj = this.Deserialize<JsonObject> ( jsonSchemaString );
		return new JsonSchema ( jsonObj );
	}

	/// <summary>
	/// Creates a new <see cref="JsonSchema"/> instance from a <see cref="JsonObject"/>.
	/// </summary>
	/// <param name="jsonSchema">The <see cref="JsonObject"/> representing the JSON schema.</param>
	/// <returns>A new <see cref="JsonSchema"/> instance.</returns>
	public JsonSchema CreateJsonSchema ( JsonObject jsonSchema ) {
		return new JsonSchema ( jsonSchema );
	}

	/// <summary>
	/// Asynchronously creates a new <see cref="JsonSchema"/> instance from a JSON schema string.
	/// </summary>
	/// <param name="jsonSchemaString">The JSON schema string.</param>
	/// <returns>A task that represents the asynchronous operation. The task result contains a new <see cref="JsonSchema"/> instance.</returns>
	public async Task<JsonSchema> CreateJsonSchemaAsync ( string jsonSchemaString ) {
		var jsonObj = await this.DeserializeAsync<JsonObject> ( jsonSchemaString );
		return new JsonSchema ( jsonObj );
	}
	#region Serialize methods
	/// <summary>
	/// Serializes the specified object to a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="value">The object to serialize. Can be null.</param>
	/// <returns>A <see cref="JsonValue"/> representing the serialized object.</returns>
	public JsonValue Serialize ( object? value ) {
		JsonValue _value = LightJson.Serialization.JsonSerializer.SerializeObject ( value, 0, true, this );
		_value.options = this;
		return _value;
	}

	/// <summary>
	/// Serializes the specified object to a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="value">The object to serialize. Can be null.</param>
	/// <param name="enableConverters">A boolean value that indicates whether to enable converters during serialization.</param>
	/// <returns>A <see cref="JsonValue"/> representing the serialized object.</returns>
	public JsonValue Serialize ( object? value, bool enableConverters = true ) {
		JsonValue _value = LightJson.Serialization.JsonSerializer.SerializeObject ( value, 0, enableConverters, this );
		_value.options = this;
		return _value;
	}

	/// <summary>
	/// Serializes the specified <see cref="IJsonSerializable{TJsonSerializable}"/> object to a <see cref="JsonValue"/>.
	/// </summary>
	/// <typeparam name="TJsonSerializable">The type of the object to serialize, which must implement <see cref="IJsonSerializable{TJsonSerializable}"/>.</typeparam>
	/// <param name="value">The object to serialize.</param>
	/// <returns>A <see cref="JsonValue"/> representing the serialized object.</returns>
	public JsonValue Serialize<TJsonSerializable> ( TJsonSerializable value ) where TJsonSerializable : IJsonSerializable<TJsonSerializable> {
		JsonValue _value = TJsonSerializable.SerializeIntoJson ( value, this );
		_value.options = this;
		return _value;
	}

	/// <summary>
	/// Serializes the specified object into an JSON string.
	/// </summary>
	/// <param name="value">The object to serialize into an JSON string.</param>
	public string SerializeJson ( object? value ) => SerializeJson ( value, pretty: false );

	/// <summary>
	/// Serializes the specified object into an JSON string.
	/// </summary>
	/// <param name="value">The object to serialize into an JSON string.</param>
	/// <param name="pretty">If true, the JSON output will be formatted with indentation.</param>
	public string SerializeJson ( object? value, bool pretty ) => JsonWriter.Serialize ( this.Serialize ( value ), prettyOutput: pretty, unquotedPropertyKeys: false, namingPolicy: this.NamingPolicy );

	/// <summary>
	/// Serializes the specified object into a JSON5 string.
	/// </summary>
	/// <param name="value">The object to serialize into a JSON5 string. May be <see langword="null"/>.</param>
	/// <returns>The JSON5 string representation of <paramref name="value"/>.</returns>
	public string SerializeJson5 ( object? value ) => SerializeJson5 ( value, pretty: false );

	/// <summary>
	/// Serializes the specified object into a JSON5 string.
	/// </summary>
	/// <param name="value">The object to serialize into a JSON5 string. May be <see langword="null"/>.</param>
	/// <param name="pretty">If <see langword="true"/>, the JSON5 output will be formatted with indentation.</param>
	/// <returns>The JSON5 string representation of <paramref name="value"/>.</returns>
	public string SerializeJson5 ( object? value, bool pretty ) => JsonWriter.SerializeJson5 ( Serialize ( value ), pretty, NamingPolicy );

	/// <summary>
	/// Serializes the specified object into a UTF-8 encoded byte array.
	/// </summary>
	/// <param name="value">The object to serialize into a UTF-8 encoded byte array.</param>
	/// <returns>A UTF-8 encoded byte array representing the serialized object.</returns>
	public byte [] SerializeUtf8Bytes ( object? value ) {
		string jsonText = this.Serialize ( value ).ToString ();
		return Encoding.UTF8.GetBytes ( jsonText );
	}
	#endregion

	#region Deserialize methods
	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="sr"/> text reader.
	/// </summary>
	/// <param name="sr">The text reader containing the JSON data to deserialize.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="sr"/> is null.</exception>
	public JsonValue Deserialize ( TextReader sr ) {
		ArgumentNullException.ThrowIfNull ( sr );

		using var jr = new JsonReader ( sr, this );
		return jr.Parse ();
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="jsonText"/> string.
	/// </summary>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="jsonText"/> is null.</exception>
	public JsonValue Deserialize ( string jsonText ) {
		ArgumentNullException.ThrowIfNull ( jsonText );

		return this.Deserialize ( new StringReader ( jsonText ) );
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="utf8JsonString"/> read-only span of characters.
	/// </summary>
	/// <param name="utf8JsonString">The read-only span of characters containing the JSON data to deserialize.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	public JsonValue Deserialize ( in ReadOnlySpan<char> utf8JsonString ) {
		return this.Deserialize ( new StringReader ( new string ( utf8JsonString ) ) );
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	public JsonValue Deserialize ( in ReadOnlySpan<byte> jsonText ) {
		return this.Deserialize ( new StringReader ( Encoding.UTF8.GetString ( jsonText ) ) );
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public JsonValue Deserialize ( in ReadOnlySpan<byte> jsonText, Encoding? encoding ) {
		return this.Deserialize ( jsonText );
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="leaveOpen">Whether to leave the stream open after deserialization. Defaults to false.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="inputStream"/> is null.</exception>
	public JsonValue Deserialize ( Stream inputStream, bool leaveOpen = false ) {
		ArgumentNullException.ThrowIfNull ( inputStream );

		using var sr = new StreamReader ( inputStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: leaveOpen );
		using var jr = new JsonReader ( sr, this, leaveOpen );
		return jr.Parse ();
	}

	/// <summary>
	/// Deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="leaveOpen">Whether to leave the stream open after deserialization. Defaults to false.</param>
	/// <returns>The deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="inputStream"/> is null.</exception>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public JsonValue Deserialize ( Stream inputStream, Encoding? encoding, bool leaveOpen = false ) {
		return this.Deserialize ( inputStream, leaveOpen );
	}

	/// <summary>
	/// Deserializes a JSON string into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="jsonText">The JSON string to deserialize.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( string jsonText ) where T : notnull => this.Deserialize ( jsonText ).Get<T> ();

	/// <summary>
	/// Deserializes a JSON string from a read-only span of characters into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="utf8JsonString">The read-only span of characters containing the JSON data to deserialize.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( in ReadOnlySpan<char> utf8JsonString ) where T : notnull => this.Deserialize ( utf8JsonString ).Get<T> ();

	/// <summary>
	/// Deserializes a JSON string from a read-only span of UTF-8 bytes into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="utf8JsonString">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( in ReadOnlySpan<byte> utf8JsonString ) where T : notnull => this.Deserialize ( utf8JsonString ).Get<T> ();

	/// <summary>
	/// Deserializes a JSON string from a read-only span of UTF-8 bytes into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="utf8JsonString">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( in ReadOnlySpan<byte> utf8JsonString, Encoding? encoding ) where T : notnull => this.Deserialize<T> ( utf8JsonString );

	/// <summary>
	/// Deserializes a JSON string from a <see cref="TextReader"/> into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="reader">The <see cref="TextReader"/> containing the JSON data to deserialize.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( TextReader reader ) where T : notnull => this.Deserialize ( reader ).Get<T> ();

	/// <summary>
	/// Deserializes a UTF-8 JSON string from a <see cref="Stream"/> into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="inputStream">The <see cref="Stream"/> containing the JSON data to deserialize.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( Stream inputStream ) where T : notnull => this.Deserialize ( inputStream ).Get<T> ();

	/// <summary>
	/// Deserializes a UTF-8 JSON string from a <see cref="Stream"/> into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="inputStream">The <see cref="Stream"/> containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <returns>An instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public T Deserialize<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( Stream inputStream, Encoding? encoding ) where T : notnull => this.Deserialize<T> ( inputStream );

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="sr"/> text reader.
	/// </summary>
	/// <param name="sr">The text reader containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="sr"/> is null.</exception>
	public async Task<JsonValue> DeserializeAsync ( TextReader sr, CancellationToken cancellation = default ) {
		ArgumentNullException.ThrowIfNull ( sr );

		using var jr = new JsonReader ( sr, this );
		return await jr.ParseAsync ( cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> string.
	/// </summary>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="jsonText"/> is null.</exception>
	public async Task<JsonValue> DeserializeAsync ( string jsonText, CancellationToken cancellation = default ) {
		ArgumentNullException.ThrowIfNull ( jsonText );

		return await this.DeserializeAsync ( new StringReader ( jsonText ), cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="inputStream"/> is null.</exception>
	public async Task<JsonValue> DeserializeAsync ( Stream inputStream, CancellationToken cancellation = default ) {
		ArgumentNullException.ThrowIfNull ( inputStream );

		using var sr = new StreamReader ( inputStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using var jr = new JsonReader ( sr, this );
		return await jr.ParseAsync ( cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="inputStream"/> is null.</exception>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async Task<JsonValue> DeserializeAsync ( Stream inputStream, Encoding? encoding, CancellationToken cancellation = default ) {
		return await this.DeserializeAsync ( inputStream, cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="jsonText"/> is null.</exception>
	public async Task<JsonValue> DeserializeAsync ( ReadOnlyMemory<byte> jsonText, CancellationToken cancellation = default ) {
		return await this.DeserializeAsync ( new StringReader ( Encoding.UTF8.GetString ( jsonText.Span ) ), cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="jsonText"/> is null.</exception>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async Task<JsonValue> DeserializeAsync ( ReadOnlyMemory<byte> jsonText, Encoding? encoding, CancellationToken cancellation = default ) {
		return await this.DeserializeAsync ( jsonText, cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="utf8JsonString"/> read-only memory of characters.
	/// </summary>
	/// <param name="utf8JsonString">The read-only memory of characters containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning the deserialized <see cref="JsonValue"/>.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="utf8JsonString"/> is null.</exception>
	public async Task<JsonValue> DeserializeAsync ( ReadOnlyMemory<char> utf8JsonString, CancellationToken cancellation = default ) {
		return await this.DeserializeAsync ( new StringReader ( new string ( utf8JsonString.Span ) ), cancellation );
	}

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="reader"/> text reader into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="reader">The text reader containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( TextReader reader, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync ( reader, cancellation )).Get<T> ();

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> string into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( string jsonText, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync ( jsonText, cancellation )).Get<T> ();

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( ReadOnlyMemory<byte> jsonText, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync ( jsonText, cancellation )).Get<T> ();

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( ReadOnlyMemory<byte> jsonText, Encoding? encoding, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync<T> ( jsonText, cancellation ) );

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="utf8JsonString"/> read-only memory of characters into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="utf8JsonString">The read-only memory of characters containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( ReadOnlyMemory<char> utf8JsonString, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync ( utf8JsonString, cancellation )).Get<T> ();

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8 into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( Stream inputStream, CancellationToken cancellation = default ) where T : notnull => (await this.DeserializeAsync ( inputStream, cancellation )).Get<T> ();

	/// <summary>
	/// Asynchronously deserializes a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8 into an instance of type <typeparamref name="T"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize into.</typeparam>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning an instance of <typeparamref name="T"/> representing the deserialized JSON data.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async Task<T> DeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( Stream inputStream, Encoding? encoding, CancellationToken cancellation = default ) where T : notnull => await this.DeserializeAsync<T> ( inputStream, cancellation );
	#endregion

	#region TryDeserialize methods
	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	public bool TryDeserialize ( Stream inputStream, out JsonValue result ) {
		using var sr = new StreamReader ( inputStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using var jr = new JsonReader ( sr, this );
		return jr.TryParse ( out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public bool TryDeserialize ( Stream inputStream, Encoding? encoding, out JsonValue result ) {
		return this.TryDeserialize ( inputStream, out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="sr"/> text reader.
	/// </summary>
	/// <param name="sr">The text reader containing the JSON data to deserialize.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	public bool TryDeserialize ( TextReader sr, out JsonValue result ) {
		using var jr = new JsonReader ( sr, this );
		return jr.TryParse ( out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> string.
	/// </summary>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	/// <exception cref="ArgumentNullException">Thrown if <paramref name="jsonText"/> is null.</exception>
	public bool TryDeserialize ( string jsonText, out JsonValue result ) {
		ArgumentNullException.ThrowIfNull ( jsonText );
		using var sr = new StringReader ( jsonText );
		using var jr = new JsonReader ( sr, this );

		return jr.TryParse ( out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="utf8JsonString"/> read-only span of characters.
	/// </summary>
	/// <param name="utf8JsonString">The read-only span of characters containing the JSON data to deserialize.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	public bool TryDeserialize ( in ReadOnlySpan<char> utf8JsonString, out JsonValue result ) {
		using var sr = new StringReader ( new string ( utf8JsonString ) );
		using var jr = new JsonReader ( sr, this );

		return jr.TryParse ( out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	public bool TryDeserialize ( in ReadOnlySpan<byte> jsonText, out JsonValue result ) {
		using var sr = new StringReader ( Encoding.UTF8.GetString ( jsonText ) );
		using var jr = new JsonReader ( sr, this );

		return jr.TryParse ( out result );
	}

	/// <summary>
	/// Attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="result">The deserialized <see cref="JsonValue"/> if deserialization is successful.</param>
	/// <returns>True if deserialization is successful; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public bool TryDeserialize ( in ReadOnlySpan<byte> jsonText, Encoding? encoding, out JsonValue result ) {
		return this.TryDeserialize ( jsonText, out result );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="reader"/> text reader.
	/// </summary>
	/// <param name="reader">The text reader containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	public async Task<JsonDeserializationResult> TryDeserializeAsync ( TextReader reader, CancellationToken cancellation = default ) {
		using var jr = new JsonReader ( reader, this );
		return await jr.TryParseAsync ( cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	public Task<JsonDeserializationResult> TryDeserializeAsync ( Stream inputStream, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( new StreamReader ( inputStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="inputStream"/> stream as UTF-8.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public Task<JsonDeserializationResult> TryDeserializeAsync ( Stream inputStream, Encoding? encoding, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( inputStream, cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> string.
	/// </summary>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	public Task<JsonDeserializationResult> TryDeserializeAsync ( string jsonText, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( new StringReader ( jsonText ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> read-only memory of characters.
	/// </summary>
	/// <param name="jsonText">The read-only memory of characters containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	public Task<JsonDeserializationResult> TryDeserializeAsync ( ReadOnlyMemory<char> jsonText, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( new StringReader ( new string ( jsonText.Span ) ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	public Task<JsonDeserializationResult> TryDeserializeAsync ( ReadOnlyMemory<byte> jsonText, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( new StringReader ( Encoding.UTF8.GetString ( jsonText.Span ) ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a tuple containing a boolean indicating whether deserialization was successful and the deserialized <see cref="JsonValue"/>.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public Task<JsonDeserializationResult> TryDeserializeAsync ( ReadOnlyMemory<byte> jsonText, Encoding? encoding, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync ( jsonText, cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value of type <typeparamref name="T"/> from the specified <see cref="TextReader"/>.
	/// </summary>
	/// <typeparam name="T">The type to deserialize the JSON value to.</typeparam>
	/// <param name="reader">The <see cref="TextReader"/> containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a <see cref="JsonDeserializationResult{T}"/>.</returns>
	public async Task<JsonDeserializationResult<T>> TryDeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( TextReader reader, CancellationToken cancellation = default ) {
		using var jr = new JsonReader ( reader, this );
		var resultJson = await jr.TryParseAsync ( cancellation );
		if (resultJson.Success) {
			var resultObject = resultJson.Result.TryGet<T> ();
			return new JsonDeserializationResult<T> ( null, resultJson.Result, (T?) resultObject );
		}

		return new JsonDeserializationResult<T> ( resultJson.Error, resultJson.Result, default );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value of type <typeparamref name="T"/> from the specified string.
	/// </summary>
	/// <typeparam name="T">The type to deserialize the JSON value to.</typeparam>
	/// <param name="jsonText">The string containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a <see cref="JsonDeserializationResult{T}"/>.</returns>
	public Task<JsonDeserializationResult<T>> TryDeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( string jsonText, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync<T> ( new StringReader ( jsonText ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value of type <typeparamref name="T"/> from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <typeparam name="T">The type to deserialize the JSON value to.</typeparam>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a <see cref="JsonDeserializationResult{T}"/>.</returns>
	public Task<JsonDeserializationResult<T>> TryDeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( ReadOnlyMemory<byte> jsonText, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync<T> ( new StringReader ( Encoding.UTF8.GetString ( jsonText.Span ) ), cancellation );
	}

	/// <summary>
	/// Asynchronously attempts to deserialize a JSON value of type <typeparamref name="T"/> from the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes.
	/// </summary>
	/// <typeparam name="T">The type to deserialize the JSON value to.</typeparam>
	/// <param name="jsonText">The read-only memory of bytes containing the JSON data to deserialize.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A task representing the asynchronous deserialization operation, returning a <see cref="JsonDeserializationResult{T}"/>.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public Task<JsonDeserializationResult<T>> TryDeserializeAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] T> ( ReadOnlyMemory<byte> jsonText, Encoding? encoding, CancellationToken cancellation = default ) {
		return this.TryDeserializeAsync<T> ( jsonText, cancellation );
	}
	#endregion

	#region IsValid methods
	/// <summary>
	/// Determines whether the specified <paramref name="jsonText"/> string is valid JSON.
	/// </summary>
	/// <param name="jsonText">The string to check for validity.</param>
	/// <returns>True if the string is valid JSON; otherwise, false.</returns>
	public bool IsValidJson ( string jsonText ) {
		return this.TryDeserialize ( jsonText, out _ );
	}

	/// <summary>
	/// Determines whether the specified <paramref name="jsonText"/> read-only span of characters is valid JSON.
	/// </summary>
	/// <param name="jsonText">The read-only span of characters to check for validity.</param>
	/// <returns>True if the span is valid JSON; otherwise, false.</returns>
	public bool IsValidJson ( in ReadOnlySpan<char> jsonText ) {
		return this.TryDeserialize ( jsonText, out _ );
	}

	/// <summary>
	/// Determines whether the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes is valid JSON.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes to check for validity.</param>
	/// <returns>True if the span is valid JSON; otherwise, false.</returns>
	public bool IsValidJson ( in ReadOnlySpan<byte> jsonText ) {
		return this.TryDeserialize ( jsonText, out _ );
	}

	/// <summary>
	/// Determines whether the specified <paramref name="jsonText"/> read-only span of UTF-8 bytes is valid JSON.
	/// </summary>
	/// <param name="jsonText">The read-only span of bytes to check for validity.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <returns>True if the span is valid JSON; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public bool IsValidJson ( in ReadOnlySpan<byte> jsonText, Encoding? encoding ) {
		return this.IsValidJson ( jsonText );
	}

	/// <summary>
	/// Determines whether the JSON data in the specified <paramref name="reader"/> text reader is valid.
	/// </summary>
	/// <param name="reader">The text reader containing the JSON data to check for validity.</param>
	/// <returns>True if the JSON data is valid; otherwise, false.</returns>
	public bool IsValidJson ( TextReader reader ) {
		return this.TryDeserialize ( reader, out _ );
	}

	/// <summary>
	/// Determines whether the UTF-8 JSON data in the specified <paramref name="inputStream"/> stream is valid.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to check for validity.</param>
	/// <returns>True if the JSON data is valid; otherwise, false.</returns>
	public bool IsValidJson ( Stream inputStream ) {
		return this.TryDeserialize ( inputStream, out _ );
	}

	/// <summary>
	/// Determines whether the UTF-8 JSON data in the specified <paramref name="inputStream"/> stream is valid.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to check for validity.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <returns>True if the JSON data is valid; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public bool IsValidJson ( Stream inputStream, Encoding? encoding ) {
		return this.IsValidJson ( inputStream );
	}

	/// <summary>
	/// Asynchronously determines whether the specified <paramref name="jsonText"/> string is valid JSON.
	/// </summary>
	/// <param name="jsonText">The string to check for validity.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the string is valid JSON; otherwise, false.</returns>
	public async ValueTask<bool> IsValidJsonAsync ( string jsonText, CancellationToken cancellation = default ) {
		return (await this.TryDeserializeAsync ( jsonText, cancellation ).ConfigureAwait ( false )).Success;
	}

	/// <summary>
	/// Asynchronously determines whether the JSON data in the specified <paramref name="reader"/> text reader is valid.
	/// </summary>
	/// <param name="reader">The text reader containing the JSON data to check for validity.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the JSON data is valid; otherwise, false.</returns>
	public async ValueTask<bool> IsValidJsonAsync ( TextReader reader, CancellationToken cancellation = default ) {
		return (await this.TryDeserializeAsync ( reader, cancellation ).ConfigureAwait ( false )).Success;
	}

	/// <summary>
	/// Asynchronously determines whether the UTF-8 JSON data in the specified <paramref name="inputStream"/> stream is valid.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to check for validity.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the JSON data is valid; otherwise, false.</returns>
	public async ValueTask<bool> IsValidJsonAsync ( Stream inputStream, CancellationToken cancellation = default ) {
		return (await this.TryDeserializeAsync ( inputStream, cancellation ).ConfigureAwait ( false )).Success;
	}

	/// <summary>
	/// Asynchronously determines whether the UTF-8 JSON data in the specified <paramref name="inputStream"/> stream is valid.
	/// </summary>
	/// <param name="inputStream">The stream containing the JSON data to check for validity.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the JSON data is valid; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async ValueTask<bool> IsValidJsonAsync ( Stream inputStream, Encoding? encoding, CancellationToken cancellation = default ) {
		return await this.IsValidJsonAsync ( inputStream, cancellation ).ConfigureAwait ( false );
	}

	/// <summary>
	/// Asynchronously determines whether the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes is valid JSON.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes to check for validity.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the span is valid JSON; otherwise, false.</returns>
	public async ValueTask<bool> IsValidJsonAsync ( ReadOnlyMemory<byte> jsonText, CancellationToken cancellation = default ) {
		return (await this.TryDeserializeAsync ( jsonText, cancellation ).ConfigureAwait ( false )).Success;
	}

	/// <summary>
	/// Asynchronously determines whether the specified <paramref name="jsonText"/> read-only memory of UTF-8 bytes is valid JSON.
	/// </summary>
	/// <param name="jsonText">The read-only memory of bytes to check for validity.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="cancellation">The cancellation token to use for the asynchronous operation. Defaults to <see cref="CancellationToken.None"/>.</param>
	/// <returns>A value task representing the asynchronous operation, returning true if the span is valid JSON; otherwise, false.</returns>
	[Obsolete ( JsonEncodingObsoleteMessage )]
	public async ValueTask<bool> IsValidJsonAsync ( ReadOnlyMemory<byte> jsonText, Encoding? encoding, CancellationToken cancellation = default ) {
		return await this.IsValidJsonAsync ( jsonText, cancellation ).ConfigureAwait ( false );
	}
	#endregion
}

/// <summary>
/// Represents an JSON dynamic serialization mode.
/// </summary>
[Flags]
public enum DynamicSerializationMode {
	/// <summary>
	/// Represents that the JSON serializer can write dynamic JSON for non-mapped objects.
	/// </summary>
	Write,

	/// <summary>
	/// Represents that the JSON serializer can read dynamic JSON for non-mapped objects.
	/// </summary>
	Read,

	/// <summary>
	/// Represents that the JSON serializer can read and write dynamic JSON for non-mapped objects.
	/// </summary>
	Both = Read | Write
}

/// <summary>
/// Represents the action to deal with float infinite numbers.
/// </summary>
public enum JsonInfinityHandleOption {
	/// <summary>
	/// Write JSON null on Infinity numbers.
	/// </summary>
	WriteNull,

	/// <summary>
	/// Write JSON zero on Infinity numbers.
	/// </summary>
	WriteZero,

	/// <summary>
	/// Write JSON string "Infinity", "-Infinity" or "NaN".
	/// </summary>
	ReplaceWithString,

	/// <summary>
	/// Throws an exception when an Infinity or NaN number is encountered.
	/// </summary>
	ThrowException
}
