using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text;

using Goedel.Cryptography;
using Goedel.Cryptography.Algorithms;
using Goedel.Cryptography.Dare;

using static System.Net.WebRequestMethods;

namespace Goedel.Cryptography.Dare;

/// <summary>Base class for GCM handlers.</summary>
public class GcmHandlerBase : Disposable {
    readonly byte[] AssociatedData = "TBS".ToBytes();

    /// <summary>The number of IV bytes, while the standard allows this to vary, 
    /// constrained implementations make it fixed for practical purposes.</summary>
    protected int IvBytes { get; } = 12;

    /// <summary>Number of bytes in the salt.</summary>
    protected int SaltBytes { get; } = 16;

    /// <summary>Number of tag bytes.</summary>
    protected int TagBytes { get; } = 16;

    /// <summary>Number of key bytes.</summary>
    protected int KeyBytes { get; } = 32;


    /// <inheritdoc/>
    public byte[] Key { get; }

    /// <inheritdoc/>
    public byte[] Salt { get; }

    /// <summary>If true, use SIV mode and insert the IV into each block.</summary>
    protected bool Siv { get; } = false;

    /// <summary>Number of SIV bytes inserted into the stream, is always zero or <see cref="IvBytes"/></summary>
    protected int SivBytes => Siv ? IvBytes : 0;

    /// <summary>Plaintext chnunk size.</summary>
    public int ChunkSize { get; }

    /// <summary>Ciphertext chunk size.</summary>
    public int ChunkSizeCiphertext => ChunkSize + SivBytes + TagBytes;

    /// <summary>Length of the plaintext recovered from a ciphertext of 
    /// <paramref name="ciphertextLength"/> bytes</summary>
    /// <param name="ciphertextLength"></param>
    /// <returns>The number of bytes.</returns>
    public long PlaintextLength(
        long ciphertextLength) => ciphertextLength - TagBytes - SivBytes;

    /// <summary>Number of chunks required to encode a plaintext of <paramref name="length"/> bytes.</summary>
    /// <param name="length"></param>
    /// <returns>The number of chunks.</returns>
    protected long ChunkCount(long length) => length / ChunkSize +
        (length % ChunkSize == 0 ? 0 : 1);

    /// <summary>Number of chunks required to encode a ciphertext of <paramref name="length"/> bytes.</summary>
    /// <param name="length"></param>
    /// <returns>The number of chunks.</returns>
    protected long ChunkCountCiphertext(long length) => length / ChunkSizeCiphertext +
        (length % ChunkSizeCiphertext == 0 ? 0 : 1);


    /// <summary>Length of the plaintext recovered from a chunked encoding of length
    /// <paramref name="ciphertextLength"/> bytes.</summary>
    /// <param name="ciphertextLength"></param>
    /// <returns>The number of bytes.</returns>
    public long PlaintextLengthChunked(
        long ciphertextLength) => ciphertextLength -
                    (TagBytes + SivBytes) * ChunkCountCiphertext(ciphertextLength);

    /// <summary>Returns the length of the ciphertext package in the preferred encoding</summary>
    /// <param name="plaintext">Length of the plaintext.</param>
    /// <param name="siv">If true, compute a synthetic IV per chunk.</param>
    /// <returns>The ciphertext length.</returns>
    //public virtual long CiphertextLength (long plaintext) => plaintext + SaltBytes + TagBytes;
    public long CiphertextLength(long plaintext,
                bool siv = false) => plaintext + TagBytes + SivBytes;

    /// <summary>Length of the ciphertext of a chunked encoding of a plaintext of
    /// <paramref name="plaintext"/> bytes.</summary>
    /// <param name="plaintext"></param>
    /// <returns>The number of bytes.</returns>
    public long CiphertextLengthChunked(
                long plaintext) => plaintext + (TagBytes + SivBytes) * ChunkCount(plaintext);

    /// <summary>Constructor for base handler class.</summary>
    /// <param name="key">The key.</param>
    /// <param name="salt">The salt.</param>
    /// <param name="algorithm">The encryption algorithm.</param>
    /// <param name="chunkSize">The chunk size.</param>
    /// <exception cref="CipherModeNotSupported">The algorithm <paramref name="algorithm"/>
    /// is not supported.</exception>
    public GcmHandlerBase(
            byte[] key = null,
            byte[] salt = null,
            CryptoAlgorithmId algorithm = CryptoAlgorithmId.AES256GCM, 
            int chunkSize = 4096) {

        var algbase = algorithm & CryptoAlgorithmId.BaseEncryptionMask;
        switch (algbase) {
            case CryptoAlgorithmId.AES256: {
                KeyBytes = 32;
                break;
                }
            case CryptoAlgorithmId.AES192: {
                KeyBytes = 24;
                break;
                }
            case CryptoAlgorithmId.AES128: {
                KeyBytes = 16;
                break;
                }
            default: throw new CipherModeNotSupported();
            }

        var algmode = algorithm & CryptoAlgorithmId.BulkModeMask;
        switch (algmode) {
            case CryptoAlgorithmId.ModeGcm:
            case CryptoAlgorithmId.ModeGcmChunked: {
                break;
                }
            case CryptoAlgorithmId.ModeGcmSiv: 
            case CryptoAlgorithmId.ModeGcmChunkedSiv: {
                Siv = true;
                break;
                }
            default: throw new CipherModeNotSupported();
            }

        Key = key ?? Platform.GetRandomBytes(KeyBytes);
        Salt = salt ?? Platform.GetRandomBytes(KeyBytes);
        ChunkSize = chunkSize;
        }

    /// <summary>Encode a data chunk.</summary>
    /// <param name="input">The plaintext to encode.</param>
    /// <param name="kdfIn">Input to the key schedule</param>
    /// <param name="output">Buffer to receive siv mask (if used), ciphertext and tag.</param>

    public void EncodeChunk(
                    byte[] kdfIn,
                    ReadOnlySpan<byte> input,
                    Span<byte> output) {

        var digest = Shake256.HashData(kdfIn, IvBytes + KeyBytes);
        if (Siv) {
            var sivMask = Shake256.HashData(kdfIn, IvBytes);
            var spanSiv = new ReadOnlySpan<byte>(sivMask);
            var spanSivdest = output.Slice(0, SivBytes);

            sivMask.CopyTo(spanSivdest);

            for (var i = 0; i < SivBytes; i++) {
                digest[i] |= spanSiv[i];
                }
            }

        // inputs
        var keySpan = new ReadOnlySpan<byte>(digest, 0, KeyBytes);
        var nonceSpan = new Span<byte>(digest, KeyBytes, IvBytes);


        //Console.WriteLine($"key {keySpan.ToArray().ToStringBase16()}");
        //Console.WriteLine($"nonce {nonceSpan.ToArray().ToStringBase16()}");

        //var plaintextSpan = new ReadOnlySpan<byte>(plaintext);
        var associatedData = new ReadOnlySpan<byte>(AssociatedData);

        //Console.WriteLine($"ad {associatedData.ToArray().ToStringBase16()}");

        // outputs
        var ciphertextSpan = output.Slice(SivBytes, input.Length);
        var tagSpan = output.Slice(SivBytes + input.Length, TagBytes);

        // Perform a single encrypt operation
        var aes = new AesGcm(keySpan, TagBytes);
        aes.Encrypt(nonceSpan, input, ciphertextSpan, tagSpan, associatedData);


        //Console.WriteLine($"digest {digest.ToStringBase16()}");
        //Console.WriteLine($"input {input.ToArray().ToStringBase16()}");
        //Console.WriteLine($"output {output.ToArray().ToStringBase16()}");


        //Console.WriteLine($"tag {tagSpan.ToArray().ToStringBase16()}");
        //Console.WriteLine($"ciphertext {ciphertextSpan.ToArray().ToStringBase16()}");

        //Console.WriteLine();
        }



    /// <summary>Decode a data chunk.</summary>
    /// <param name="input">The ciphertext package to decode.</param>
    /// <param name="output">Buffer to receive recovered plaintext.</param>
    /// <param name="kdfIn">Input to the key schedule</param>
    public void DecodeChunk(
                    byte[] kdfIn,
                    ReadOnlySpan<byte> input,
                    Span<byte> output) {

        var digest = Shake256.HashData(kdfIn, IvBytes + KeyBytes);
        //Console.WriteLine($"digest {digest.ToStringBase16()}");
        //Console.WriteLine($"input {input.ToArray().ToStringBase16()}");


        if (Siv) {
            // apply the siv  mask to the computed nonce
            for (var i = 0; i < SivBytes; i++) {
                digest[i] |= input[i];
                }
            }

        // inputs
        var keySpan = new ReadOnlySpan<byte>(digest, 0, KeyBytes);
        var nonceSpan = new Span<byte>(digest, KeyBytes, IvBytes);

        //Console.WriteLine($"key       {keySpan.ToArray().ToStringBase16()}");
        //Console.WriteLine($"nonce     {nonceSpan.ToArray().ToStringBase16()}");

        //var plaintextSpan = new ReadOnlySpan<byte>(plaintext);
        var associatedData = new ReadOnlySpan<byte>(AssociatedData);
        //Console.WriteLine($"ad        {associatedData.ToArray().ToStringBase16()}");

        // outputs
        var ciphertext = input.Slice(SivBytes, output.Length);
        var tagSpan = input.Slice(SivBytes + output.Length, TagBytes);



        //Console.WriteLine($"tag        {tagSpan.ToArray().ToStringBase16()}");
        //Console.WriteLine($"ciphertext {ciphertext.ToArray().ToStringBase16()}");

        // Perform a single encrypt operation
        var aes = new AesGcm(keySpan, TagBytes);
        aes.Decrypt(nonceSpan, ciphertext, tagSpan, output, associatedData);

        //Console.WriteLine($"input {input.ToArray().ToStringBase16()}");
        //Console.WriteLine($"output {output.ToArray().ToStringBase16()}");
        }
    }

/// <summary>GCM wrapper class.</summary>
public class GcmWrapper : GcmHandlerBase {

    /// <summary>Constructor, return a new instance.</summary>
    /// <param name="key">The primary key value.</param>
    /// <param name="salt">The salt value.</param>
    /// <param name="algorithm">The encryption algorithm.</param>
    public GcmWrapper(
            byte[] key = null,
            byte[] salt = null,
            CryptoAlgorithmId algorithm = CryptoAlgorithmId.AES256GCM) : base(null, salt, algorithm) {
        }


    /// <summary>Encode <paramref name="plaintext"/> and return the ciphertext 
    /// package consisting of the salt, ciphertext and tag encrypted under a new 
    /// derrived key.</summary>
    /// <param name="plaintext">The plaintext.</param>
    /// <returns>The ciphertext package</returns>
    public byte[] Encode(
                ReadOnlySpan<byte> plaintext) {

        // Compute the per encrypt nonce and key.
        var kdfIn = new byte[KeyBytes + SaltBytes];
        Buffer.BlockCopy(Key, 0, kdfIn, 0, KeyBytes);
        Buffer.BlockCopy(Salt, 0, kdfIn, KeyBytes, SaltBytes);

        // create the output
        var result = new byte[CiphertextLength(plaintext.Length)];

        // Add the ciphertext and tag
        EncodeChunk(kdfIn, plaintext, new Span<byte>(result));

        return result;
        }

    }
/// <summary>Wrapper class providing chunked GCM encoding.</summary>
public class GcmWrapperChunked: GcmHandlerBase, IChunk {

    /// <inheritdoc/>
    public int InputChunk => ChunkSize;

    /// <inheritdoc/>
    public int OutputChunk => ChunkSizeCiphertext;

    byte[] KdfInput { get; set; }

    ulong Counter { get; set; } = 0;


    /// <summary>Constructor, return a new instance.</summary>
    /// <param name="key">The primary key value.</param>
    /// <param name="salt">The salt value.</param>
    /// <param name="algorithm"></param>
    /// <param name="chunkSize">The chunk size. This is intentionally restricted to the 
    /// range of a signed 32 bit integer. The internal counter in GCM is 32 bits after
    /// which the cipher stream wraps allowing a trivial recovery attack. Thus the 
    /// maximum secure chunk size is 2^39-256 bits. Since we expect blocks
    /// to be comfortably shorter than 2^31 bytes, specifying the chunk size
    /// as an integer enforces this constraint.</param>
    public GcmWrapperChunked(
        byte[] key = null,
        byte[] salt = null,
        CryptoAlgorithmId algorithm = CryptoAlgorithmId.AES256GCM,
        int chunkSize = 4096) : base(key, salt, algorithm, chunkSize) {

        KdfInput = new byte[KeyBytes + SaltBytes + 16];
        Buffer.BlockCopy(Key, 0, KdfInput, 0, KeyBytes);
        Buffer.BlockCopy(Salt, 0, KdfInput, KeyBytes, SaltBytes);
        }


    /// <inheritdoc/>
    public int Chunk(ReadOnlySpan<byte> plaintext, Span<byte> ciphertext) {
        (plaintext.Length == ChunkSize).AssertTrue(InvalidChunkSize.Throw);

        // Compute the per encrypt nonce and key.
        return ChunkInternal(plaintext, ciphertext);
        }

    /// <inheritdoc/>
    public int Finalize(ReadOnlySpan<byte> plaintext, Span<byte> ciphertext) {
        if (plaintext.Length == 0) {
            return 0;
            }
        return ChunkInternal(plaintext, ciphertext);
        }


    int ChunkInternal(ReadOnlySpan<byte> data, Span<byte> ciphertext) {

        // Update the key schedule
        var count = Counter.NetworkOrder();
        Buffer.BlockCopy(count, 0, KdfInput, KeyBytes + SaltBytes, 8);

        Console.WriteLine($"Encode {Counter}: {KdfInput.ToStringBase16FormatHex()}");

        // encode the chunk
        EncodeChunk(KdfInput, data, ciphertext);

        return data.Length + TagBytes + SivBytes;
        }


    }

/// <summary>GCM decryption handler.</summary>
public class GcmUnwrapper : GcmHandlerBase {


    /// <summary>Constructor, return a new instance.</summary>
    /// <param name="key">The primary key value.</param>
    /// <param name="salt">The salt value.</param>
    /// <param name="algorithm"></param>
    public GcmUnwrapper(
            byte[] key,
            byte[] salt,
            CryptoAlgorithmId algorithm = CryptoAlgorithmId.AES256GCM) : base(key, salt, algorithm: algorithm) {
        }

    /// <summary>Block decode.</summary>
    /// <param name="ciphertext">The ciphertext to decode.</param>
    /// <returns>The decrypted plaintext.</returns>
    public byte[] Decode(
            ReadOnlySpan<byte> ciphertext
            ) {

        // Compute the per encrypt nonce and key.
        var kdfIn = new byte[KeyBytes + SaltBytes];
        Buffer.BlockCopy(Key, 0, kdfIn, 0, KeyBytes);
        Buffer.BlockCopy(Salt, 0, kdfIn, KeyBytes, SaltBytes);

        var result = new byte[PlaintextLength(ciphertext.Length)];

        DecodeChunk(kdfIn, ciphertext, new Span<byte>(result));
        return result;
        }


    }

/// <summary>Wrapper class providing chunked GCM decoding.</summary>
public class GcmUnwrapperChunked : GcmHandlerBase, IChunk {


    /// <inheritdoc/>
    public int InputChunk => ChunkSizeCiphertext ;

    /// <inheritdoc/>
    public int OutputChunk => ChunkSize;

    ulong Counter { get; set; } = 0;

    byte[] KdfInput { get; set; }

    /// <summary>Constructor, return a new instance.</summary>
    /// <param name="key">The primary key value.</param>
    /// <param name="salt">The salt value.</param>
    /// <param name="algorithm"></param>
    /// <param name="chunkSize">The chunk size. This is intentionally restricted to the 
    /// range of a signed 32 bit integer. The internal counter in GCM is 32 bits after
    /// which the cipher stream wraps allowing a trivial recovery attack. Thus the 
    /// maximum secure chunk size is 2^39-256 bits. Since we expect blocks
    /// to be comfortably shorter than 2^31 bytes, specifying the chunk size
    /// as an integer enforces this constraint.</param>
    public GcmUnwrapperChunked(
            byte[] key,
            byte[] salt,
            CryptoAlgorithmId algorithm = CryptoAlgorithmId.AES256GCM,
            int chunkSize = 4096) : base(key, salt, algorithm, chunkSize) {

        KdfInput = new byte[KeyBytes + SaltBytes + 16];
        Buffer.BlockCopy(Key, 0, KdfInput, 0, KeyBytes);
        Buffer.BlockCopy(Salt, 0, KdfInput, KeyBytes, SaltBytes);

        }



    /// <inheritdoc/>
    public int Chunk(ReadOnlySpan<byte> input, Span<byte> output) {

        (output.Length == ChunkSize).AssertTrue(InvalidChunkSize.Throw);

        // Compute the per encrypt nonce and key.
        return ChunkInternal(input, output);

        }


    /// <inheritdoc/>
    public int Finalize(ReadOnlySpan<byte> input, Span<byte> output) {

        if (output.Length == 0) {
            return 0;
            }
        return ChunkInternal(input, output);
        }


    int ChunkInternal(ReadOnlySpan<byte> data, Span<byte> ciphertext) {

        // Update the key schedule
        var count = Counter.NetworkOrder();
        Buffer.BlockCopy(count, 0, KdfInput, KeyBytes + SaltBytes, 8);
        Console.WriteLine($"Decode {Counter}: {KdfInput.ToStringBase16FormatHex()}");

        // encode the chunk
        DecodeChunk(KdfInput, data, ciphertext);

        return data.Length - TagBytes - SivBytes;
        }

    }