namespace Goedel.Cryptography.Dare;

/// <summary>Chunked encryption/decryption interface.</summary>
public interface IChunk {

    /// <summary>Number of bytes read on input.</summary>
    public int InputChunk { get; }

    /// <summary>Number of bytes written to output.</summary>
    public int OutputChunk { get; }

    /// <summary>Process a chunk of data.</summary>
    /// <param name="input">The input data.</param>
    /// <param name="output">The output data.</param>
    /// <returns>The number of output bytes.</returns>
    public int Chunk(ReadOnlySpan<byte> input, Span<byte> output);

    /// <summary>Process the final chunk of data.</summary>
    /// <param name="input">The input data.</param>
    /// <param name="output">The output data.</param>
    /// <returns>The number of output bytes.</returns>
    public int Finalize(ReadOnlySpan<byte> input, Span<byte> output);

    /// <summary>The salt valye.</summary>
    public byte[] Salt { get; }

    /// <summary>The primary key</summary>
    public byte[] Key { get; }

    /// <summary>Transform the input <paramref name="input"/> and return an array 
    /// containing the result.</summary>
    /// <param name="input">The input data.</param>
    /// <returns>The result of applying the transformer.</returns>
    public byte[] Transform(byte[] input) {

        var size = input.Length;
        using var buffer = new MemoryStream();
        var chunk = new byte[OutputChunk];

        for (var i = 0; i < size; i += InputChunk) {
            if (i + InputChunk <= size) {
                // regular block
                var plaintextSpan = new ReadOnlySpan<byte>(input, i, InputChunk);

                Chunk(plaintextSpan, chunk);

                buffer.Write(chunk);

                }
            else {
                // final block
                var plaintextSpan = new ReadOnlySpan<byte>(input, i, size - i);
                var last = new Span<byte>(chunk, 0, size - i + OutputChunk - InputChunk);

                var bytes = Finalize(plaintextSpan, last);

                buffer.Write(chunk, 0, bytes);
                }
            }

        return buffer.ToArray();

        }


    }
