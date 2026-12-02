using System;
using System.IO;
using System.Threading.Tasks;

namespace LightJson.Serialization;

/// <summary>
/// Represents a raw JSON value that can be serialized directly to a <see cref="Stream"/>.
/// </summary>
public abstract class JsonRawValue : IImplicitJsonValue {

	/// <summary>
	/// Calculates the length of the JSON value when serialized with the specified <see cref="JsonOptions"/>.
	/// </summary>
	/// <param name="options">The options controlling JSON serialization.</param>
	/// <returns>The length in bytes of the serialized JSON value.</returns>
	public virtual long CalculateLength ( JsonOptions options ) {
		return 0;
	}

	/// <summary>
	/// Serializes the JSON value to the specified <see cref="Stream"/> synchronously.
	/// </summary>
	/// <param name="stream">The stream to which the JSON value will be written.</param>
	public abstract void SerializeToStream ( Stream stream );

	/// <summary>
	/// Serializes the JSON value to the specified <see cref="Stream"/> asynchronously.
	/// </summary>
	/// <param name="stream">The stream to which the JSON value will be written.</param>
	/// <returns>A task that represents the asynchronous operation.</returns>
	public virtual Task SerializeToStreamAsync ( Stream stream ) {
		SerializeToStream ( stream );
		return Task.CompletedTask;
	}

	/// <summary>
	/// Creates a <see cref="JsonRawValue"/> that writes its content using the provided action.
	/// </summary>
	/// <param name="writeAction">An action that writes the JSON content to a <see cref="Stream"/>.</param>
	/// <returns>A <see cref="JsonRawValue"/> instance that uses the supplied action for serialization.</returns>
	public static JsonRawValue FromAction ( Action<Stream> writeAction ) {
		ArgumentNullException.ThrowIfNull ( writeAction );
		return new InlineJsonRawValue ( writeAction );
	}

	/// <summary>
	/// Creates a <see cref="JsonRawValue"/> that writes its content using the provided asynchronous function.
	/// </summary>
	/// <param name="writeActionAsync">A function that writes JSON content to a <see cref="Stream"/> and returns a task representing the operation.</param>
	/// <returns>A <see cref="JsonRawValue"/> instance that uses the supplied asynchronous function for serialization.</returns>
	public static JsonRawValue FromAction ( Func<Stream, Task> writeActionAsync ) {
		ArgumentNullException.ThrowIfNull ( writeActionAsync );
		return new InlineJsonRawValue ( writeActionAsync );
	}

	/// <inheritdoc/>
	public string ToString ( JsonOptions options ) {
		return options.SerializeJson ( this );
	}

	/// <inheritdoc/>
	public JsonValue AsJsonValue () {
		return new JsonValue ( JsonValueType.Raw, default, this, JsonOptions.Default );
	}
}

internal sealed class InlineJsonRawValue : JsonRawValue {
	private readonly Action<Stream> writeAction;
	private readonly Func<Stream, Task>? writeActionAsync;

	public InlineJsonRawValue ( Action<Stream> writeAction ) {
		this.writeAction = writeAction;
	}

	public InlineJsonRawValue ( Func<Stream, Task> writeActionAsync ) {
		this.writeActionAsync = writeActionAsync;
		this.writeAction = stream => writeActionAsync ( stream ).GetAwaiter ().GetResult ();
	}

	public override void SerializeToStream ( Stream stream ) {
		this.writeAction ( stream );
	}

	public override Task SerializeToStreamAsync ( Stream stream ) {
		return this.writeActionAsync?.Invoke ( stream ) ?? base.SerializeToStreamAsync ( stream );
	}
}
