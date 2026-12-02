using System;
using System.Buffers;
using System.Buffers.Text;
using System.IO;
using System.Text;
using System.Threading;

namespace LightJson.Serialization {
	using ErrorType = JsonParseException.ErrorType;

	/// <summary>
	/// Represents a scanner that reads UTF-8 JSON text one UTF-16 code unit at a time.
	/// </summary>
	public sealed class TextScanner : IDisposable {
		private const int StreamBufferSize = 128 * 1024;

		private readonly Stream? stream;
		private readonly ReadOnlyMemory<byte> input;
		private readonly bool leaveOpen;
		private byte []? streamBuffer;
		private int bufferOffset;
		private int bufferLength;
		private bool streamEnded;
		private bool bomChecked;
		private bool disposedValue;
		private char pendingLowSurrogate;

		private int currentLine;
		private int currentColumn;

		/// <summary>
		/// Gets the position of the scanner within the text.
		/// </summary>
		public TextPosition Position => new TextPosition ( this.currentLine, this.currentColumn );

		/// <summary>
		/// Gets a value indicating whether there are still characters to be read.
		/// </summary>
		public bool CanRead {
			get {
				this.EnsureBomChecked ();
				return this.pendingLowSurrogate != '\0' || this.EnsureAvailable ( 1 );
			}
		}

		/// <summary>
		/// Initializes a scanner over contiguous UTF-8 JSON text.
		/// </summary>
		/// <param name="input">The UTF-8 JSON text to scan.</param>
		public TextScanner ( ReadOnlyMemory<byte> input ) {
			this.input = input;
			this.bufferLength = input.Length;
		}

		/// <summary>
		/// Initializes a scanner over a UTF-8 stream using a pooled 128 KiB buffer.
		/// </summary>
		/// <param name="stream">The UTF-8 stream to scan.</param>
		/// <param name="leaveOpen">Whether to leave <paramref name="stream"/> open when the scanner is disposed.</param>
		public TextScanner ( Stream stream, bool leaveOpen = false ) {
			this.stream = stream ?? throw new ArgumentNullException ( nameof ( stream ) );
			this.leaveOpen = leaveOpen;
			this.streamBuffer = ArrayPool<byte>.Shared.Rent ( StreamBufferSize );
		}

		/// <summary>
		/// Returns whether the specified character terminates a numeric value.
		/// </summary>
		/// <param name="n">The character to check.</param>
		public static bool IsNumericValueTerminator ( char n )
			=> n == ','
			|| n == '}'
			|| n == ']'
			|| n == '\0'
			|| n == ' '
			|| n == '\n'
			|| n == '\r'
			|| n == '\t';

		/// <summary>
		/// Reads the next character without changing the current position, or returns '\0' at the end of the input.
		/// </summary>
		public char PeekOrDefault () {
			this.EnsureBomChecked ();
			if (this.pendingLowSurrogate != '\0') {
				return this.pendingLowSurrogate;
			}

			if (!this.EnsureAvailable ( 1 )) {
				return '\0';
			}

			byte next = this.AvailableBytes [ 0 ];
			return next < 0x80 ? (char) next : this.TryPeek ( out char decoded, out _, out _ ) ? decoded : '\0';
		}

		/// <summary>
		/// Reads the next character without changing the current position.
		/// </summary>
		public char Peek () {
			this.EnsureBomChecked ();
			if (this.pendingLowSurrogate != '\0') {
				return this.pendingLowSurrogate;
			}

			if (!this.EnsureAvailable ( 1 )) {
				throw new JsonParseException ( ErrorType.IncompleteMessage, this.Position );
			}

			byte next = this.AvailableBytes [ 0 ];
			if (next < 0x80) {
				return (char) next;
			}

			_ = this.TryPeek ( out char decoded, out _, out _ );
			return decoded;
		}

		/// <summary>
		/// Reads the next character, advancing the UTF-16 text position.
		/// </summary>
		public char Read () {
			this.EnsureBomChecked ();

			if (this.pendingLowSurrogate != '\0') {
				char pendingSurrogate = this.pendingLowSurrogate;
				this.pendingLowSurrogate = '\0';
				this.currentColumn++;
				return pendingSurrogate;
			}

			if (!this.EnsureAvailable ( 1 )) {
				throw new JsonParseException ( ErrorType.IncompleteMessage, this.Position );
			}

			byte first = this.AvailableBytes [ 0 ];
			char next;
			if (first < 0x80) {
				this.AdvanceBytes ( 1 );
				next = (char) first;
			}
			else {
				_ = this.TryPeek ( out next, out int bytesConsumed, out char lowSurrogate );
				this.AdvanceBytes ( bytesConsumed );
				this.pendingLowSurrogate = lowSurrogate;
			}

			switch (next) {
				case '\r':
					if (this.EnsureAvailable ( 1 ) && this.AvailableBytes [ 0 ] == (byte) '\n') {
						this.AdvanceBytes ( 1 );
					}
					goto case '\n';

				case '\n':
					this.currentLine++;
					this.currentColumn = 0;
					return '\n';

				default:
					this.currentColumn++;
					return next;
			}
		}

		/// <summary>
		/// Advances the scanner to the next non-whitespace character.
		/// </summary>
		public void SkipWhitespace ( CancellationToken cancellation ) {
			this.EnsureBomChecked ();

			while (this.pendingLowSurrogate == '\0' && this.EnsureAvailable ( 1 )) {
				cancellation.ThrowIfCancellationRequested ();
				ReadOnlySpan<byte> bytes = this.AvailableBytes;
				byte next = bytes [ 0 ];

				if (next is (byte) ' ' or (byte) '\t') {
					int length = 1;
					while (length < bytes.Length && bytes [ length ] is (byte) ' ' or (byte) '\t') {
						length++;
					}
					this.AdvanceBytes ( length );
					this.currentColumn += length;
					continue;
				}

				if (next == (byte) '\n') {
					this.AdvanceBytes ( 1 );
					this.currentLine++;
					this.currentColumn = 0;
					continue;
				}

				if (next == (byte) '\r') {
					this.AdvanceBytes ( 1 );
					if (this.EnsureAvailable ( 1 ) && this.AvailableBytes [ 0 ] == (byte) '\n') {
						this.AdvanceBytes ( 1 );
					}
					this.currentLine++;
					this.currentColumn = 0;
					continue;
				}

				char decoded = this.Peek ();
				if (!char.IsWhiteSpace ( decoded )) {
					break;
				}
				_ = this.Read ();
			}
		}

		/// <summary>
		/// Reads a run of plain ASCII string characters into the builder, stopping at the terminating
		/// quote, an escape backslash, a control character, or a non-ASCII byte.
		/// </summary>
		/// <param name="builder">The builder that receives the plain characters.</param>
		/// <param name="quote">The quote character that terminates the string.</param>
		public void ReadPlainStringRun ( StringBuilder builder, char quote ) {
			this.EnsureBomChecked ();
			byte quoteByte = (byte) quote;
			while (this.pendingLowSurrogate == '\0' && this.EnsureAvailable ( 1 )) {
				ReadOnlySpan<byte> bytes = this.AvailableBytes;
				int length = 0;
				while (length < bytes.Length) {
					byte next = bytes [ length ];
					if (next < 0x20 || next >= 0x80 || next == (byte) '"' || next == (byte) '\\' || next == quoteByte) {
						break;
					}
					length++;
				}
				if (length == 0) {
					return;
				}
				AppendAscii ( builder, bytes [ ..length ] );
				this.AdvanceBytes ( length );
				this.currentColumn += length;
			}
		}

		/// <summary>
		/// Tries to read a complete contiguous strict JSON number without advancing on failure.
		/// </summary>
		/// <param name="value">The parsed number when successful.</param>
		/// <param name="cancellation">The cancellation token to monitor.</param>
		/// <returns>Whether a complete strict JSON number was consumed.</returns>
		internal bool TryReadStrictNumber ( out double value, CancellationToken cancellation ) {
			value = default;
			this.EnsureBomChecked ();
			if (this.pendingLowSurrogate != '\0' || !this.EnsureAvailable ( 1 )) {
				return false;
			}

			ReadOnlySpan<byte> bytes = this.AvailableBytes;
			int length = 0;
			if (bytes [ length ] == (byte) '-') {
				length++;
				if (length == bytes.Length) {
					return false;
				}
			}

			if (bytes [ length ] == (byte) '0') {
				length++;
				if (length < bytes.Length && bytes [ length ] is >= (byte) '0' and <= (byte) '9') {
					return false;
				}
			}
			else if (bytes [ length ] is >= (byte) '1' and <= (byte) '9') {
				do {
					length++;
					if ((length & 255) == 0) {
						cancellation.ThrowIfCancellationRequested ();
					}
				} while (length < bytes.Length && bytes [ length ] is >= (byte) '0' and <= (byte) '9');
			}
			else {
				return false;
			}

			if (length < bytes.Length && bytes [ length ] == (byte) '.') {
				length++;
				int fractionStart = length;
				while (length < bytes.Length && bytes [ length ] is >= (byte) '0' and <= (byte) '9') {
					length++;
					if ((length & 255) == 0) {
						cancellation.ThrowIfCancellationRequested ();
					}
				}
				if (length == fractionStart) {
					return false;
				}
			}

			if (length < bytes.Length && bytes [ length ] is (byte) 'e' or (byte) 'E') {
				length++;
				if (length < bytes.Length && bytes [ length ] is (byte) '+' or (byte) '-') {
					length++;
				}
				int exponentStart = length;
				while (length < bytes.Length && bytes [ length ] is >= (byte) '0' and <= (byte) '9') {
					length++;
					if ((length & 255) == 0) {
						cancellation.ThrowIfCancellationRequested ();
					}
				}
				if (length == exponentStart) {
					return false;
				}
			}

			if (length == bytes.Length) {
				if (this.stream is not null && !this.streamEnded) {
					return false;
				}
			}
			else if (!IsNumericValueTerminator ( (char) bytes [ length ] )) {
				return false;
			}

			if (!Utf8Parser.TryParse ( bytes [ ..length ], out value, out int consumed ) || consumed != length) {
				return false;
			}

			cancellation.ThrowIfCancellationRequested ();
			this.AdvanceBytes ( length );
			this.currentColumn += length;
			return true;
		}

		/// <summary>
		/// Reads a run of ASCII digits into the builder and returns the number of digits consumed.
		/// </summary>
		/// <param name="builder">The builder that receives the digits.</param>
		/// <returns>The number of ASCII digits consumed.</returns>
		public int TryReadDigitRun ( StringBuilder builder ) {
			this.EnsureBomChecked ();
			if (this.pendingLowSurrogate != '\0' || !this.EnsureAvailable ( 1 )) {
				return 0;
			}
			ReadOnlySpan<byte> bytes = this.AvailableBytes;
			int length = 0;
			while (length < bytes.Length && bytes [ length ] is >= (byte) '0' and <= (byte) '9') {
				length++;
			}
			if (length == 0) {
				return 0;
			}
			AppendAscii ( builder, bytes [ ..length ] );
			this.AdvanceBytes ( length );
			this.currentColumn += length;
			return length;
		}

		/// <summary>
		/// Verifies that one of the specified characters matches the next character.
		/// </summary>
		/// <param name="next">The expected characters.</param>
		public char AssertAny ( ReadOnlySpan<char> next ) {
			char peeked = this.Peek ();
			for (int i = 0; i < next.Length; i++) {
				if (next [ i ] == peeked) {
					return peeked;
				}
			}

			throw new JsonParseException (
				"Parser expected " + string.Join ( " or ", next.ToArray () ),
				ErrorType.InvalidOrUnexpectedCharacter,
				this.Position
			);
		}

		/// <summary>
		/// Verifies that the specified character matches the next character.
		/// </summary>
		/// <param name="next">The expected character.</param>
		public void Assert ( char next ) {
			if (next < 0x80 && next is not ('\n' or '\r')) {
				this.EnsureBomChecked ();
				if (this.pendingLowSurrogate == '\0' && this.EnsureAvailable ( 1 ) && this.AvailableBytes [ 0 ] == (byte) next) {
					this.AdvanceBytes ( 1 );
					this.currentColumn++;
					return;
				}
			}

			if (this.Peek () == next) {
				_ = this.Read ();
				return;
			}

			throw new JsonParseException (
				string.Format ( "Parser expected '{0}'", next ),
				ErrorType.InvalidOrUnexpectedCharacter,
				this.Position
			);
		}

		/// <summary>
		/// Verifies that the specified ASCII UTF-8 text matches the next characters.
		/// </summary>
		/// <param name="next">The expected ASCII UTF-8 text.</param>
		public void Assert ( ReadOnlySpan<byte> next ) {
			this.EnsureBomChecked ();
			if (next.Length > 0
				&& this.pendingLowSurrogate == '\0'
				&& this.EnsureAvailable ( next.Length )
				&& this.AvailableBytes [ ..next.Length ].SequenceEqual ( next )) {
				this.AdvanceBytes ( next.Length );
				this.currentColumn += next.Length;
				return;
			}

			try {
				for (int i = 0; i < next.Length; i++) {
					this.Assert ( (char) next [ i ] );
				}
			}
			catch (JsonParseException e) when (e.Type == ErrorType.InvalidOrUnexpectedCharacter) {
				throw new JsonParseException (
					$"Parser expected '{Encoding.ASCII.GetString ( next )}'",
					ErrorType.InvalidOrUnexpectedCharacter,
					this.Position
				);
			}
		}

		private static void AppendAscii ( StringBuilder builder, ReadOnlySpan<byte> ascii ) {
			Span<char> utf16 = stackalloc char [ 128 ];
			while (ascii.Length > 0) {
				int count = Math.Min ( ascii.Length, utf16.Length );
				for (int i = 0; i < count; i++) {
					utf16 [ i ] = (char) ascii [ i ];
				}
				_ = builder.Append ( utf16 [ ..count ] );
				ascii = ascii [ count.. ];
			}
		}

		private ReadOnlySpan<byte> AvailableBytes => this.streamBuffer is { } buffer
			? buffer.AsSpan ( this.bufferOffset, this.bufferLength - this.bufferOffset )
			: this.input.Span [ this.bufferOffset.. ];

		private void EnsureBomChecked () {
			if (this.bomChecked) {
				return;
			}

			this.bomChecked = true;
			if (this.EnsureAvailable ( 3 )) {
				ReadOnlySpan<byte> bytes = this.AvailableBytes;
				if (bytes [ 0 ] == 0xEF && bytes [ 1 ] == 0xBB && bytes [ 2 ] == 0xBF) {
					this.AdvanceBytes ( 3 );
				}
			}
		}

		private bool EnsureAvailable ( int count ) {
			ObjectDisposedException.ThrowIf ( this.disposedValue, this );

			if (this.stream is null) {
				return this.bufferLength - this.bufferOffset >= count;
			}

			while (this.bufferLength - this.bufferOffset < count && !this.streamEnded) {
				int remaining = this.bufferLength - this.bufferOffset;
				if (remaining > 0 && this.bufferOffset > 0) {
					this.streamBuffer!.AsSpan ( this.bufferOffset, remaining ).CopyTo ( this.streamBuffer );
				}
				this.bufferOffset = 0;
				this.bufferLength = remaining;

				int read = this.stream.Read ( this.streamBuffer!, remaining, StreamBufferSize - remaining );
				if (read == 0) {
					this.streamEnded = true;
				}
				else {
					this.bufferLength += read;
				}
			}

			return this.bufferLength - this.bufferOffset >= count;
		}

		private bool TryPeek ( out char next, out int bytesConsumed, out char lowSurrogate ) {
			if (this.pendingLowSurrogate != '\0') {
				next = this.pendingLowSurrogate;
				bytesConsumed = 0;
				lowSurrogate = '\0';
				return true;
			}

			if (!this.EnsureAvailable ( 1 )) {
				next = default;
				bytesConsumed = 0;
				lowSurrogate = '\0';
				return false;
			}

			ReadOnlySpan<byte> bytes = this.AvailableBytes;
			if (bytes [ 0 ] < 0x80) {
				next = (char) bytes [ 0 ];
				bytesConsumed = 1;
				lowSurrogate = '\0';
				return true;
			}

			_ = this.EnsureAvailable ( 4 );
			bytes = this.AvailableBytes;
			OperationStatus status = Rune.DecodeFromUtf8 ( bytes, out Rune rune, out bytesConsumed );

			if (status == OperationStatus.Done) {
				if (rune.IsBmp) {
					next = (char) rune.Value;
					lowSurrogate = '\0';
					return true;
				}

				Span<char> utf16 = stackalloc char [ 2 ];
				_ = rune.EncodeToUtf16 ( utf16 );
				next = utf16 [ 0 ];
				lowSurrogate = utf16 [ 1 ];
				return true;
			}

			next = '\uFFFD';
			lowSurrogate = '\0';
			bytesConsumed = status == OperationStatus.NeedMoreData ? bytes.Length : Math.Max ( bytesConsumed, 1 );
			return true;
		}

		private void AdvanceBytes ( int count ) {
			this.bufferOffset += count;
		}

		private void Dispose ( bool disposing ) {
			if (this.disposedValue) {
				return;
			}

			if (disposing) {
				if (this.streamBuffer is { } buffer) {
					this.streamBuffer = null;
					ArrayPool<byte>.Shared.Return ( buffer );
				}

				if (!this.leaveOpen) {
					this.stream?.Dispose ();
				}
			}

			this.disposedValue = true;
		}

		/// <inheritdoc/>
		public void Dispose () {
			this.Dispose ( disposing: true );
			GC.SuppressFinalize ( this );
		}
	}
}
