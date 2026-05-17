using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using LightJson.Serialization;

namespace LightJson;

using System.Diagnostics.CodeAnalysis;
using System.Text;

/// <summary>
/// Provides useful JSON extension methods for various classes.
/// </summary>
public static class JsonValueExtensions {
	private const string JsonEncodingObsoleteMessage = "JSON text is always UTF-8. Use the overload without an Encoding parameter.";

	/// <summary>
	/// Reads an <see cref="HttpContent"/> as a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <returns>The parsed <see cref="JsonValue"/>.</returns>
	public static JsonValue ReadAsJsonValue ( this HttpContent httpContent, JsonOptions? options = null ) {

		var responseMessageStream = httpContent.ReadAsStream ();
		using StreamReader sr = new StreamReader ( responseMessageStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using JsonReader jr = new JsonReader ( sr, options ?? JsonOptions.Default );

		return jr.Parse ();
	}

	/// <summary>
	/// Reads an <see cref="HttpContent"/> as a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <returns>The parsed <see cref="JsonValue"/>.</returns>
	[System.Obsolete ( JsonEncodingObsoleteMessage )]
	public static JsonValue ReadAsJsonValue ( this HttpContent httpContent, Encoding? encoding, JsonOptions? options = null ) {
		return httpContent.ReadAsJsonValue ( options );
	}

	/// <summary>
	/// Reads an <see cref="HttpContent"/> as a <typeparamref name="TResult"/>.
	/// </summary>
	/// <typeparam name="TResult">The type to deserialize the JSON to.</typeparam>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <returns>The deserialized object of type <typeparamref name="TResult"/>.</returns>
	public static TResult ReadAsJsonValue<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] TResult> ( this HttpContent httpContent, JsonOptions? options = null ) {

		var responseMessageStream = httpContent.ReadAsStream ();
		using StreamReader sr = new StreamReader ( responseMessageStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using JsonReader jr = new JsonReader ( sr, options ?? JsonOptions.Default );

		var json = jr.Parse ();
		return json.Get<TResult> ();
	}

	/// <summary>
	/// Reads an <see cref="HttpContent"/> as a <typeparamref name="TResult"/>.
	/// </summary>
	/// <typeparam name="TResult">The type to deserialize the JSON to.</typeparam>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <returns>The deserialized object of type <typeparamref name="TResult"/>.</returns>
	[System.Obsolete ( JsonEncodingObsoleteMessage )]
	public static TResult ReadAsJsonValue<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] TResult> ( this HttpContent httpContent, Encoding? encoding, JsonOptions? options = null ) {
		return httpContent.ReadAsJsonValue<TResult> ( options );
	}

	/// <summary>
	/// Asynchronously reads an <see cref="HttpContent"/> as a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <param name="cancellation">A cancellation token to observe.</param>
	/// <returns>A task that represents the asynchronous read operation. The task result contains the parsed <see cref="JsonValue"/>.</returns>
	public static async Task<JsonValue> ReadAsJsonValueAsync ( this HttpContent httpContent, JsonOptions? options = null, CancellationToken cancellation = default ) {
		var responseMessageStream = await httpContent.ReadAsStreamAsync ();
		using StreamReader sr = new StreamReader ( responseMessageStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using JsonReader jr = new JsonReader ( sr, options ?? JsonOptions.Default );

		return await jr.ParseAsync ( cancellation );
	}

	/// <summary>
	/// Asynchronously reads an <see cref="HttpContent"/> as a <see cref="JsonValue"/>.
	/// </summary>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <param name="cancellation">A cancellation token to observe.</param>
	/// <returns>A task that represents the asynchronous read operation. The task result contains the parsed <see cref="JsonValue"/>.</returns>
	[System.Obsolete ( JsonEncodingObsoleteMessage )]
	public static async Task<JsonValue> ReadAsJsonValueAsync ( this HttpContent httpContent, Encoding? encoding, JsonOptions? options = null, CancellationToken cancellation = default ) {
		return await httpContent.ReadAsJsonValueAsync ( options, cancellation );
	}

	/// <summary>
	/// Asynchronously reads an <see cref="HttpContent"/> as a <typeparamref name="TObject"/>.
	/// </summary>
	/// <typeparam name="TObject">The type to deserialize the JSON to.</typeparam>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <param name="cancellation">A cancellation token to observe.</param>
	/// <returns>A task that represents the asynchronous read operation. The task result contains the deserialized object of type <typeparamref name="TObject"/>.</returns>
	public static async Task<TObject> ReadAsJsonValueAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] TObject> ( this HttpContent httpContent, JsonOptions? options = null, CancellationToken cancellation = default ) {
		var responseMessageStream = await httpContent.ReadAsStreamAsync ();
		using StreamReader sr = new StreamReader ( responseMessageStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false );
		using JsonReader jr = new JsonReader ( sr, options ?? JsonOptions.Default );

		JsonValue value = await jr.ParseAsync ( cancellation );
		return value.Get<TObject> ();
	}

	/// <summary>
	/// Asynchronously reads an <see cref="HttpContent"/> as a <typeparamref name="TObject"/>.
	/// </summary>
	/// <typeparam name="TObject">The type to deserialize the JSON to.</typeparam>
	/// <param name="httpContent">The HTTP content to read.</param>
	/// <param name="encoding">Obsolete. JSON text is always read as UTF-8.</param>
	/// <param name="options">The JSON options to use. If <see langword="null"/>, <see cref="JsonOptions.Default"/> is used.</param>
	/// <param name="cancellation">A cancellation token to observe.</param>
	/// <returns>A task that represents the asynchronous read operation. The task result contains the deserialized object of type <typeparamref name="TObject"/>.</returns>
	[System.Obsolete ( JsonEncodingObsoleteMessage )]
	public static async Task<TObject> ReadAsJsonValueAsync<[DynamicallyAccessedMembers ( DynamicallyAccessedMemberTypes.All )] TObject> ( this HttpContent httpContent, Encoding? encoding, JsonOptions? options = null, CancellationToken cancellation = default ) {
		return await httpContent.ReadAsJsonValueAsync<TObject> ( options, cancellation );
	}
}
