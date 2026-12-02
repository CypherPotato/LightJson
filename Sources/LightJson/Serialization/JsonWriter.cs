using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace LightJson.Serialization {
	using ErrorType = JsonSerializationException.ErrorType;

	/// <summary>
	/// Writes JSON values as UTF-8 bytes to a stream.
	/// </summary>
	public sealed class JsonWriter : IDisposable {
		private const int BufferSize = 128 * 1024;
		private static readonly Encoding Utf8Encoding = new UTF8Encoding ( encoderShouldEmitUTF8Identifier: false );
		private readonly Encoder encoder = Utf8Encoding.GetEncoder ();
		private readonly HashSet<IEnumerable<JsonValue>> renderingCollections;
		private readonly bool leaveOpen;
		private readonly MemoryStream? stringOutput;
		private byte[]? buffer;
		private int bufferPosition;
		private int indent;
		private bool isNewLine;
		private bool isFlushFailed;

		/// <summary>
		/// Gets or sets the string representing a indent in the output.
		/// </summary>
		public string? IndentString { get; set; }

		/// <summary>
		/// Gets or sets the string representing a space in the output.
		/// </summary>
		public string? SpacingString { get; set; }

		/// <summary>
		/// Gets or sets the string representing a new line on the output.
		/// </summary>
		public string? NewLineString { get; set; }

		/// <summary>
		/// Gets or sets a value indicating whether JsonObject properties should be written in a deterministic order.
		/// </summary>
		public bool SortObjects { get; set; }

		/// <summary>
		/// Gets the stream to which this writer writes UTF-8 JSON data.
		/// </summary>
		public Stream InnerStream { get; }

		/// <summary>
		/// Gets or sets an boolean indicating whether this <see cref="JsonWriter"/> should
		/// write unquoted property keys or not.
		/// </summary>
		public bool UnquotedPropertyKeys { get; set; } = false;

		/// <summary>
		/// Gets or sets the <see cref="JsonNamingPolicy"/> policy for this <see cref="JsonWriter"/>.
		/// </summary>
		public JsonNamingPolicy? NamingPolicy { get; set; }

		/// <summary>
		/// Gets or sets the <see cref="TextEncoder"/> used to encode string literals.
		/// </summary>
		public TextEncoder? StringEncoder { get; set; }

		/// <summary>
		/// Gets or sets the output for the JSON writer when writing double Infinity numbers.
		/// </summary>
		public JsonInfinityHandleOption InfinityHandleOption { get; set; } = JsonInfinityHandleOption.WriteNull;

		/// <summary>
		/// Initializes a new writer backed by an internal memory stream.
		/// </summary>
		public JsonWriter () : this ( new MemoryStream (), JsonOptions.Default, leaveOpen: false, stringOutput: true ) {
		}

		private JsonWriter ( JsonOptions options ) : this ( new MemoryStream (), options, leaveOpen: false, stringOutput: true ) {
		}

		/// <summary>
		/// Initializes a writer that writes UTF-8 JSON data to the specified stream.
		/// </summary>
		/// <param name="innerStream">The stream used to write JSON values.</param>
		public JsonWriter ( Stream innerStream ) : this ( innerStream, JsonOptions.Default ) {
		}

		/// <summary>
		/// Initializes a writer that writes UTF-8 JSON data to the specified stream.
		/// </summary>
		/// <param name="innerStream">The stream used to write JSON values.</param>
		/// <param name="options">The options used to write data.</param>
		/// <param name="leaveOpen">Whether to leave <paramref name="innerStream"/> open when this writer is disposed.</param>
		public JsonWriter ( Stream innerStream, JsonOptions options, bool leaveOpen = false ) : this ( innerStream, options, leaveOpen, stringOutput: false ) {
		}

		private JsonWriter ( Stream innerStream, JsonOptions options, bool leaveOpen, bool stringOutput ) {
			ArgumentNullException.ThrowIfNull ( innerStream );
			ArgumentNullException.ThrowIfNull ( options );

			if (!innerStream.CanWrite) {
				throw new ArgumentException ( "The stream must support writing.", nameof ( innerStream ) );
			}

			if (options.WriteIndented) {
				this.UseIndentedSyntax ();
			}

			this.NamingPolicy = options.NamingPolicy;
			this.InfinityHandleOption = options.InfinityHandler;
			this.renderingCollections = [];
			this.InnerStream = innerStream;
			this.leaveOpen = leaveOpen;
			this.stringOutput = stringOutput ? (MemoryStream) innerStream : null;
			this.StringEncoder = options.StringEncoder;
			this.buffer = ArrayPool<byte>.Shared.Rent ( BufferSize );
		}

		private byte[] GetBuffer () {
			return this.buffer ?? throw new ObjectDisposedException ( nameof ( JsonWriter ) );
		}

		private void PrepareWrite () {
			_ = this.GetBuffer ();
			if (this.isNewLine) {
				this.isNewLine = false;
				this.WriteIndentation ();
			}
		}

		private void Write ( string? text ) {
			this.PrepareWrite ();
			if (text is not null) {
				this.WriteUtf8 ( text.AsSpan () );
			}
		}

		private void Write ( ReadOnlySpan<byte> bytes ) {
			this.PrepareWrite ();
			this.WriteBytes ( bytes );
		}

		private void WriteBytes ( ReadOnlySpan<byte> bytes ) {
			while (!bytes.IsEmpty) {
				var buffer = this.GetBuffer ();
				int available = BufferSize - this.bufferPosition;
				if (available == 0) {
					this.FlushBuffer ();
					continue;
				}

				int bytesToCopy = Math.Min ( bytes.Length, available );
				bytes [..bytesToCopy].CopyTo ( buffer.AsSpan ( this.bufferPosition ) );
				this.bufferPosition += bytesToCopy;
				bytes = bytes [bytesToCopy..];
			}
		}

		private void WriteUtf8 ( ReadOnlySpan<char> text ) {
			bool completed = false;
			while (!completed) {
				var buffer = this.GetBuffer ();
				int available = BufferSize - this.bufferPosition;
				if (available < 4) {
					this.FlushBuffer ();
					continue;
				}

				this.encoder.Convert (
					text,
					buffer.AsSpan ( this.bufferPosition, available ),
					flush: true,
					out int charsUsed,
					out int bytesUsed,
					out completed );

				this.bufferPosition += bytesUsed;
				text = text [charsUsed..];

				if (!completed && (this.bufferPosition == BufferSize || (charsUsed == 0 && bytesUsed == 0))) {
					this.FlushBuffer ();
				}
			}
		}

		private void FlushBuffer () {
			if (this.bufferPosition == 0) {
				return;
			}

			this.InnerStream.Write ( this.GetBuffer (), 0, this.bufferPosition );
			this.bufferPosition = 0;
		}

		private async Task FlushBufferAsync ( CancellationToken cancellationToken ) {
			if (this.bufferPosition == 0) {
				return;
			}

			await this.InnerStream.WriteAsync ( this.GetBuffer ().AsMemory ( 0, this.bufferPosition ), cancellationToken ).ConfigureAwait ( false );
			this.bufferPosition = 0;
		}

		private void WriteJsonKey ( string key ) {
			if (this.UnquotedPropertyKeys) {
				this.Write ( key );
			}
			else {
				this.WriteEncodedString ( key );
			}
		}

		private void WriteEncodedString ( string text ) {
			this.Write ( "\""u8 );

			if (this.StringEncoder is not null) {
				this.WriteUtf8 ( this.StringEncoder.Encode ( text ).AsSpan () );
			}
			else {
				int segmentStart = 0;
				for (int i = 0; i < text.Length; i++) {
					ReadOnlySpan<byte> escaped = text [i] switch {
						'\\' => "\\\\"u8,
						'\"' => "\\\""u8,
						'/' => "\\/"u8,
						'\b' => "\\b"u8,
						'\f' => "\\f"u8,
						'\n' => "\\n"u8,
						'\r' => "\\r"u8,
						'\t' => "\\t"u8,
						_ => default
					};

					if (escaped.IsEmpty) {
						continue;
					}

					this.WriteUtf8 ( text.AsSpan ( segmentStart, i - segmentStart ) );
					this.WriteBytes ( escaped );
					segmentStart = i + 1;
				}

				this.WriteUtf8 ( text.AsSpan ( segmentStart ) );
			}

			this.Write ( "\""u8 );
		}

		private void WriteIndentation () {
			for (var i = 0; i < this.indent; i++) {
				this.Write ( this.IndentString );
			}
		}

		private void WriteSpacing () {
			this.Write ( this.SpacingString );
		}

		private void WriteLine () {
			this.Write ( this.NewLineString );
			this.isNewLine = true;
		}

		private void WriteLine ( ReadOnlySpan<byte> line ) {
			this.Write ( line );
			this.WriteLine ();
		}

		private void AddRenderingCollection ( IEnumerable<JsonValue> value ) {
			if (!this.renderingCollections.Add ( value )) {
				throw new JsonSerializationException ( ErrorType.CircularReference );
			}
		}

		private void RemoveRenderingCollection ( IEnumerable<JsonValue> value ) {
			_ = this.renderingCollections.Remove ( value );
		}

		private void Render ( JsonValue value ) {
			switch (value.Type) {
				case JsonValueType.Null:
					this.Write ( "null"u8 );
					break;

				case JsonValueType.Boolean:
					this.Write ( value.GetBoolean () ? "true"u8 : "false"u8 );
					break;

				case JsonValueType.Number:
					var number = value.GetNumber ();
					if (double.IsNaN ( number )) {
						switch (this.InfinityHandleOption) {
							case JsonInfinityHandleOption.WriteZero:
								this.Write ( "0"u8 );
								break;
							case JsonInfinityHandleOption.ReplaceWithString:
								this.Write ( "\"NaN\""u8 );
								break;
							case JsonInfinityHandleOption.ThrowException:
								throw new JsonSerializationException ( ErrorType.InvalidValueType );
							case JsonInfinityHandleOption.WriteNull:
							default:
								this.Write ( "null"u8 );
								break;
						}
					}
					else if (double.IsPositiveInfinity ( number ) || double.IsNegativeInfinity ( number )) {
						switch (this.InfinityHandleOption) {
							case JsonInfinityHandleOption.WriteZero:
								this.Write ( "0"u8 );
								break;
							case JsonInfinityHandleOption.ReplaceWithString:
								this.Write ( double.IsPositiveInfinity ( number ) ? "\"Infinity\""u8 : "\"-Infinity\""u8 );
								break;
							case JsonInfinityHandleOption.ThrowException:
								throw new JsonSerializationException ( ErrorType.InvalidValueType );
							case JsonInfinityHandleOption.WriteNull:
							default:
								this.Write ( "null"u8 );
								break;
						}
					}
					else {
						Span<char> numberBuffer = stackalloc char[64];
						_ = ((decimal) number).TryFormat ( numberBuffer, out int charsWritten, provider: CultureInfo.InvariantCulture );
						this.PrepareWrite ();
						this.WriteUtf8 ( numberBuffer [..charsWritten] );
					}
					break;

				case JsonValueType.String:
					this.WriteEncodedString ( value.GetString () );
					break;

				case JsonValueType.Object:
					this.Render ( value.GetJsonObject () );
					break;

				case JsonValueType.Array:
					this.Render ( value.GetJsonArray () );
					break;

				case JsonValueType.Raw:
					this.Render ( value.GetRawValue () );
					break;

				case JsonValueType.Undefined:
					throw new JsonSerializationException ( ErrorType.RenderUndefined );

				default:
					throw new JsonSerializationException ( ErrorType.InvalidValueType );
			}
		}

		private void Render ( JsonArray value ) {
			this.AddRenderingCollection ( value );
			this.WriteLine ( "["u8 );
			this.indent++;

			using (var enumerator = value.GetEnumerator ()) {
				var hasNext = enumerator.MoveNext ();
				while (hasNext) {
					if (!enumerator.Current.IsDefined) {
						hasNext = enumerator.MoveNext ();
						continue;
					}

					this.Render ( enumerator.Current );
					hasNext = enumerator.MoveNext ();

					if (hasNext) {
						this.WriteLine ( ","u8 );
					}
					else {
						this.WriteLine ();
					}
				}
			}

			this.indent--;
			this.Write ( "]"u8 );
			this.RemoveRenderingCollection ( value );
		}

		private void Render ( JsonObject value ) {
			if (value.Count == 0) {
				this.Write ( "{}"u8 );
				return;
			}

			this.AddRenderingCollection ( value );
			this.WriteLine ( "{"u8 );
			this.indent++;

			using (var enumerator = this.GetJsonObjectEnumerator ( value )) {
				var hasNext = enumerator.MoveNext ();
				while (hasNext) {
					if (!enumerator.Current.Value.IsDefined) {
						hasNext = enumerator.MoveNext ();
						continue;
					}

					string key = enumerator.Current.Key;
					if (!value.PreserveExactNamingConvention) {
						key = this.NamingPolicy?.ConvertName ( key ) ?? key;
					}

					this.WriteJsonKey ( key );
					this.Write ( ":"u8 );
					this.WriteSpacing ();
					this.Render ( enumerator.Current.Value );

					hasNext = enumerator.MoveNext ();

					if (hasNext) {
						this.WriteLine ( ","u8 );
					}
					else {
						this.WriteLine ();
					}
				}
			}

			this.indent--;
			this.Write ( "}"u8 );
			this.RemoveRenderingCollection ( value );
		}

		private void Render ( JsonRawValue rawValue ) {
			this.PrepareWrite ();
			rawValue.SerializeToStream ( new RawValueStream ( this ) );
		}

		private IEnumerator<KeyValuePair<string, JsonValue>> GetJsonObjectEnumerator ( JsonObject jsonObject ) {
			if (this.SortObjects) {
				return jsonObject
					.GetProperties ()
					.OrderBy ( o => o.Key, StringComparer.Ordinal )
					.GetEnumerator ();
			}

			return jsonObject.GetEnumerator ();
		}

		/// <summary>
		/// Sets this <see cref="JsonWriter"/> to write using an pretty, indented JSON syntax.
		/// </summary>
		public void UseIndentedSyntax () {
			this.UseIndentedSyntax ( true );
		}

		/// <summary>
		/// Enables or disables indented syntax formatting for output.
		/// </summary>
		/// <remarks>When indented syntax is enabled, output will include four-space indentation, single spaces
		/// between elements, and line breaks for improved readability. Disabling indented syntax produces more compact
		/// output, which may be preferable for minimizing file size or transmission costs.</remarks>
		/// <param name="enableIndentedSyntax">true to enable indented syntax with spaces and new lines; false to use compact formatting without indentation or
		/// extra spacing.</param>
		public void UseIndentedSyntax ( bool enableIndentedSyntax ) {
			if (enableIndentedSyntax) {
				this.IndentString = new string ( ' ', 4 );
				this.SpacingString = " ";
				this.NewLineString = "\n";
			}
			else {
				this.IndentString = null;
				this.SpacingString = null;
				this.NewLineString = null;
			}
		}

		/// <summary>
		/// Resets the indentation level to zero.
		/// </summary>
		public void ResetIndent () {
			this.indent = 0;
		}

		/// <summary>
		/// Increases the indentation level.
		/// </summary>
		public void IncreaseIndent () {
			this.indent++;
		}

		/// <summary>
		/// Reduces the indentation level.
		/// </summary>
		public void ReduceIndent () {
			this.indent--;
		}

		/// <summary>
		/// Writes the given value to the writer.
		/// </summary>
		/// <param name="jsonValue">The JsonValue to write.</param>
		public void Write ( JsonValue jsonValue ) {
			this.indent = 0;
			this.isNewLine = true;

			this.Render ( jsonValue );

			this.renderingCollections.Clear ();
		}

		/// <summary>
		/// Writes the specified JSON comment into the writer.
		/// </summary>
		/// <param name="comment">The comment text.</param>
		/// <param name="multiLine">Optional. Specifies if the comment should be written using an multi-line syntax or inline syntax.</param>
		/// <param name="padTopLine">Optional. Specifies if the writer should write and empty line before the comment.</param>
		public void WriteComment ( string comment, bool multiLine = false, bool padTopLine = true ) {
			ArgumentNullException.ThrowIfNull ( comment );
			_ = this.GetBuffer ();

			if (padTopLine) {
				this.WriteUtf8 ( Environment.NewLine.AsSpan () );
			}

			string[] lines = comment.Split ( '\n' );

			if (multiLine) {
				this.WriteIndentation ();
				this.WriteUtf8 ( "/*".AsSpan () );
				this.WriteUtf8 ( Environment.NewLine.AsSpan () );
				for (int i = 0; i < lines.Length; i++) {
					this.WriteIndentation ();
					this.WriteUtf8 ( " * ".AsSpan () );
					this.WriteUtf8 ( lines [i].TrimEnd ().AsSpan () );
					this.WriteUtf8 ( Environment.NewLine.AsSpan () );
				}
				this.WriteIndentation ();
				this.WriteUtf8 ( "*/".AsSpan () );
				this.WriteUtf8 ( Environment.NewLine.AsSpan () );
			}
			else {
				for (int i = 0; i < lines.Length; i++) {
					this.WriteIndentation ();
					this.WriteUtf8 ( "// ".AsSpan () );
					this.WriteUtf8 ( lines [i].TrimEnd ().AsSpan () );
					this.WriteUtf8 ( Environment.NewLine.AsSpan () );
				}
			}
		}

		/// <summary>
		/// Flushes buffered JSON data to the underlying stream.
		/// </summary>
		public void Flush () {
			_ = this.GetBuffer ();
			this.FlushBuffer ();
			this.InnerStream.Flush ();
		}

		/// <summary>
		/// Asynchronously flushes buffered JSON data to the underlying stream.
		/// </summary>
		/// <param name="cancellationToken">The token used to cancel the asynchronous operation.</param>
		/// <returns>A task representing the asynchronous flush operation.</returns>
		/// <remarks>If the flush fails or is canceled, buffered data is treated as unrecoverable:
		/// <see cref="Dispose"/> returns the pool buffer without retrying the flush.</remarks>
		public async Task FlushAsync ( CancellationToken cancellationToken = default ) {
			_ = this.GetBuffer ();
			try {
				await this.FlushBufferAsync ( cancellationToken ).ConfigureAwait ( false );
				await this.InnerStream.FlushAsync ( cancellationToken ).ConfigureAwait ( false );
			}
			catch (Exception) {
				this.isFlushFailed = true;
				throw;
			}
		}

		/// <summary>
		/// Serializes a <see cref="JsonValue"/> into a JSON string using the default <see cref="JsonOptions"/>.
		/// </summary>
		/// <param name="value">The <see cref="JsonValue"/> to serialize.</param>
		/// <returns>A JSON string representation of the <paramref name="value"/>.</returns>
		public static string Serialize ( JsonValue value ) {
			return Serialize ( value, JsonOptions.Default );
		}

		/// <summary>
		/// Serializes a <see cref="JsonValue"/> into a JSON string using the specified <see cref="JsonOptions"/>.
		/// </summary>
		/// <param name="value">The <see cref="JsonValue"/> to serialize.</param>
		/// <param name="options">The <see cref="JsonOptions"/> to use for serialization.</param>
		/// <returns>A JSON string representation of the <paramref name="value"/>.</returns>
		public static string Serialize ( JsonValue value, JsonOptions options ) {
			using var jsonWriter = new JsonWriter ( options );
			jsonWriter.Write ( value );
			return jsonWriter.ToString ();
		}

		/// <summary>
		/// Serializes a <see cref="JsonValue"/> into a JSON string with optional formatting options.
		/// </summary>
		/// <param name="value">The <see cref="JsonValue"/> to serialize.</param>
		/// <param name="prettyOutput">If <c>true</c>, the JSON output will be formatted with indentation.</param>
		/// <param name="unquotedPropertyKeys">If <c>true</c>, property keys will not be quoted in the JSON output.</param>
		/// <param name="namingPolicy">The <see cref="JsonNamingPolicy"/> to use for serialization. If <c>null</c>, the default naming policy will be used.</param>
		/// <returns>A JSON string representation of the <paramref name="value"/>.</returns>
		public static string Serialize ( JsonValue value, bool prettyOutput = false, bool unquotedPropertyKeys = false, JsonNamingPolicy? namingPolicy = null ) {
			using var jsonWriter = new JsonWriter ();
			if (prettyOutput) {
				jsonWriter.UseIndentedSyntax ();
			}

			jsonWriter.NamingPolicy = namingPolicy;
			jsonWriter.UnquotedPropertyKeys = unquotedPropertyKeys;

			jsonWriter.Write ( value );
			return jsonWriter.ToString ();
		}

		/// <summary>
		/// Serializes a <see cref="JsonValue"/> into a JSON5 string with optional formatting options.
		/// </summary>
		/// <param name="value">The <see cref="JsonValue"/> to serialize.</param>
		/// <param name="prettyOutput">If <c>true</c>, the JSON5 output will be formatted with indentation.</param>
		/// <param name="namingPolicy">The <see cref="JsonNamingPolicy"/> to use for serialization. If <see langword="null"/>, the default naming policy will be used.</param>
		/// <returns>A JSON5 string representation of the <paramref name="value"/>.</returns>
		public static string SerializeJson5 ( JsonValue value, bool prettyOutput = false, JsonNamingPolicy? namingPolicy = null ) {
			return Serialize ( value, prettyOutput, unquotedPropertyKeys: true, namingPolicy );
		}

		/// <summary>
		/// Serializes a <see cref="JsonValue"/> into a JSON5 string with property keys unquoted.
		/// </summary>
		/// <param name="value">The <see cref="JsonValue"/> to serialize.</param>
		/// <returns>A JSON5 string representation of the <paramref name="value"/> with unquoted property keys.</returns>
		public static string SerializeJson5 ( JsonValue value ) {
			return Serialize ( value, prettyOutput: false, unquotedPropertyKeys: true, namingPolicy: null );
		}

		/// <summary>
		/// Returns the UTF-8 JSON written to the internal memory stream, or the underlying stream representation for externally supplied streams.
		/// </summary>
		public override string ToString () {
			if (this.buffer is not null) {
				this.FlushBuffer ();
			}

			if (this.stringOutput is not null) {
				return Utf8Encoding.GetString ( this.stringOutput.GetBuffer ().AsSpan ( 0, checked((int) this.stringOutput.Length) ) );
			}

			return this.InnerStream.ToString () ?? string.Empty;
		}

		/// <inheritdoc/>
		/// <remarks>After a failed or canceled <see cref="FlushAsync"/>, buffered data is not retried;
		/// the pool buffer is still returned and owned stream ownership is still honored.</remarks>
		public void Dispose () {
			var rentedBuffer = this.buffer;
			if (rentedBuffer is null) {
				return;
			}

			try {
				if (!this.isFlushFailed) {
					this.Flush ();
				}
			}
			finally {
				this.buffer = null;
				ArrayPool<byte>.Shared.Return ( rentedBuffer );
				if (!this.leaveOpen) {
					this.InnerStream.Dispose ();
				}
			}
		}

		/// <summary>
		/// A writer-controlled, non-closing stream that forwards raw value writes into the writer's buffered output.
		/// </summary>
		private sealed class RawValueStream ( JsonWriter writer ) : Stream {
			public override bool CanRead => false;

			public override bool CanSeek => false;

			public override bool CanWrite => true;

			public override long Length => throw new NotSupportedException ();

			public override long Position {
				get => throw new NotSupportedException ();
				set => throw new NotSupportedException ();
			}

			public override void Flush () {
			}

			public override int Read ( byte [] buffer, int offset, int count ) => throw new NotSupportedException ();

			public override long Seek ( long offset, SeekOrigin origin ) => throw new NotSupportedException ();

			public override void SetLength ( long value ) => throw new NotSupportedException ();

			public override void Write ( byte [] buffer, int offset, int count ) {
				writer.WriteBytes ( buffer.AsSpan ( offset, count ) );
			}

			public override void Write ( ReadOnlySpan<byte> buffer ) {
				writer.WriteBytes ( buffer );
			}

			public override Task WriteAsync ( byte [] buffer, int offset, int count, CancellationToken cancellationToken ) {
				writer.WriteBytes ( buffer.AsSpan ( offset, count ) );
				return Task.CompletedTask;
			}

			public override ValueTask WriteAsync ( ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default ) {
				writer.WriteBytes ( buffer.Span );
				return ValueTask.CompletedTask;
			}

			protected override void Dispose ( bool disposing ) {
				GC.SuppressFinalize ( this );
			}
		}
	}
}
