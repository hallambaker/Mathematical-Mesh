#region // Copyright - MIT License
//  © 2021 by Phill Hallam-Baker
//  
//  Permission is hereby granted, free of charge, to any person obtaining a copy
//  of this software and associated documentation files (the "Software"), to deal
//  in the Software without restriction, including without limitation the rights
//  to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
//  copies of the Software, and to permit persons to whom the Software is
//  furnished to do so, subject to the following conditions:
//  
//  The above copyright notice and this permission notice shall be included in
//  all copies or substantial portions of the Software.
//  
//  THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
//  IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
//  FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
//  AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
//  LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
//  OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
//  THE SOFTWARE.
#endregion
using Goedel.Cryptography.Nist;

using Microsoft.Extensions.Options;

namespace Goedel.Cryptography.Dare;



/// <summary>Base class for DARE writers.</summary>
public class VDareWriter : Disposable {


    /// <summary>The set of signature keys.</summary>
    protected IEnumerable<CryptographicKey> Signers;
    //protected IEnumerable<CryptographicKey> Recipients;

    ///<summary>The parsed unprotected header.</summary> 
    public Unprotected? Unprotected { get; protected set; } = null;

    ///<summary>The parsed unprotected header.</summary> 
    public ContentMeta? ContentMeta { get; protected set; } = null;

    /// <summary>The metadata bytes.</summary>
    protected byte[]? MetadataBytes { get; set; }

    ///<summary>The parsed trailer.</summary>
    public Unprotected? Trailer { get; protected set; } = null;

    /// <summary>If true, the payload and sianged header are signed.</summary>
    protected bool Sign { get; set; } = false;

    /// <summary>The signature mode.</summary>
    protected SignMode SignMode { get; set; } = SignMode.Frame;

    /// <summary>The encryption mode.</summary>
    protected EncryptMode EncryptMode { get; set; } = EncryptMode.Frame;

    /// <summary>If true, the payload is encrypted.</summary>
    protected bool Encrypt { get; set; } = false;

    /// <summary>The digest algorithm.</summary>
    protected HashAlgorithm? Digest { get; set; } = null;

    /// <summary>The chunked encryption wrapper.</summary>
    protected IChunk GcmWrapperChunked { get; set; } = null;

    /// <summary>The digest identifier.</summary>
    protected CryptoAlgorithmId DigestId { get; set; }

    /// <summary>The encryption identifier.</summary>
    protected CryptoAlgorithmId EncryptionId { get; set; }

    ///<summary>The metadata digest.</summary>
    public byte[]? MetadataDigest { get; protected set; } = null;

    ///<summary>The payload digest.</summary>
    public byte[]? PayloadDigest { get; protected set; } = null;

    /// <summary>The salt.</summary>
    public byte[]? Salt { get; protected set; } = null;

    /// <summary>The malt derrived from the salt by passing it through the 
    /// digest function.</summary>
    public byte[]? Malt { get; protected set; } = null;

    /// <summary>The manifest value.</summary>
    public byte[]? Manifest { get; protected set; } = null;

    /// <summary>If true, write out the payload digest.</summary>
    public bool WritePayloadDigest { get; set; } = true;

    /// <summary>If true, write out the manifest.</summary>
    public bool WriteManifest { get; set; } = true;
    byte[]? CiphertextBuffer { get; set; }


    private byte[] Key { get; set; } = null;

    /// <summary>Position of the key exchange.</summary>
    public long? ExchangePosition { get; set; } = 0;

    /// <summary>Initialize the writer.</summary>
    /// <param name="contentMeta">The content metadata.</param>
    /// <param name="unprotected">The unprotected header.</param>
    /// <param name="recipients">The recipients (for an encrypted message)</param>
    /// <param name="signers">The signature keys.</param>
    /// <param name="digestId">The digest algorithm identifier.</param>
    /// <param name="encryptionId">The encryption algorithm identifier.</param>
    /// <param name="key">The primary encryption key.</param>
    /// <param name="salt">The encryption salt value.</param>
    /// <param name="chunkSize">The chunk size.</param>
    /// <param name="encryptMode">The encryption mode.</param>
    /// <param name="signMode">The signature mode.</param>
    protected void Initialize(
            ContentMeta contentMeta,
            Unprotected? unprotected = null,
            IEnumerable<CryptographicKey>? recipients = null,
            IEnumerable<CryptographicKey>? signers = null,
            CryptoAlgorithmId digestId = CryptoAlgorithmId.Default,
            CryptoAlgorithmId encryptionId = CryptoAlgorithmId.Default,
            byte[] key = null,
            byte[]? salt = null,
            int chunkSize = 4096, 
            EncryptMode encryptMode = EncryptMode.None,
            SignMode signMode = SignMode.Frame) {

        ContentMeta = contentMeta;
        Unprotected = unprotected;
        Salt = salt;

        Encrypt = recipients != null;
        Sign = signers != null;
        SignMode = signMode;

        Signers = signers;

        DigestId = digestId;

        MetadataBytes = ContentMeta?.GetBytes(false) ?? [];



        if (Sign) {
            // The unprotected header must be initialized if signing
            Unprotected ??= new();

            // set up the algorithm
            foreach (var pair in signers) {
                if (pair.CryptoAlgorithmId == CryptoAlgorithmId.Ed448) {
                    DigestId = digestId == CryptoAlgorithmId.Default ? CryptoAlgorithmId.SHA_3_512 : digestId;
                    }

                else if (digestId == CryptoAlgorithmId.Default) {
                    DigestId = CryptoAlgorithmId.SHA_3_256;
                    }
                }

            Unprotected.Signers = [];
            foreach (var signerKey in signers) {
                var signer = new EarlSignature(signerKey);
                Unprotected.Signers.Add(signer);
                }
            Trailer ??= new();

            }

        if((DigestId != CryptoAlgorithmId.Default) & (DigestId != CryptoAlgorithmId.NULL)) {
            Unprotected ??= new();
            Digest = DigestId.CreateDigest();
            MetadataDigest = Digest.ComputeHash(MetadataBytes);

            Salt ??= Platform.GetRandomBytes(32);

            Unprotected ??= new();
            Unprotected.DigestAlgorithm = DigestId.ToJoseID();

            Unprotected.Salt = Salt;
            //Unprotected.Malt = metaDigest.ComputeHash(GcmWrapperChunked.Salt);

            Trailer ??= new();
            }


        if (Encrypt) {
            Unprotected ??= new();
            // The unprotected header must be initialized if encrypting

            // set up the algorithm
            EncryptionId = encryptionId != CryptoAlgorithmId.Default ?
                EncryptionId : CryptoAlgorithmId.AES256GCM;

            // set up the encoder
            if (encryptMode == EncryptMode.Rotate |
                    (encryptMode == EncryptMode.Multiple & Key is null) |
                    (encryptMode == EncryptMode.Single & Unprotected.Frame == 0)) {

                // Do not have a batched key exchange, perform one and save context for later.
                GcmWrapperChunked = new GcmWrapperChunked(algorithm: EncryptionId, chunkSize: chunkSize);
                Key = GcmWrapperChunked.Key;

                if (Unprotected.Frame != 0) {
                    // add the exchange position unless this is the first frame.
                    ExchangePosition = Unprotected.Frame;
                    }
                }
            else if (encryptMode == EncryptMode.Multiple) {
                // use the existing batched key
                GcmWrapperChunked = new GcmWrapperChunked(key: Key, algorithm: EncryptionId, chunkSize: chunkSize);
                Unprotected.ExchangePosition = ExchangePosition;
                }
            else {
                GcmWrapperChunked = new GcmWrapperChunked(algorithm: EncryptionId, chunkSize: chunkSize);
                }

            //Console.WriteLine($"Key {GcmWrapperChunked.Key.ToStringBase16FormatHex()}");
            //Console.WriteLine($"Salt {GcmWrapperChunked.Salt.ToStringBase16FormatHex()}");


            Unprotected.EncryptionAlgorithm = EncryptionId.ToJoseID();
            Unprotected.Salt = GcmWrapperChunked.Salt;
            //if (Digest is not null) {
            //    Malt = Digest.ComputeHash(Unprotected.Salt);
            //    }

            if (chunkSize != 4096) {
                Unprotected.Chunk = chunkSize;
                }
            if (Unprotected.ExchangePosition is null) {
                // If we don't have a batched key exchange, do one here.
                Unprotected.Recipients = KeyExchange(GcmWrapperChunked.Key, recipients);

                }
            }

        }

    /// <summary>
    /// Perform a new key exchange and 
    /// </summary>
    /// <returns></returns>
    protected virtual List<DareRecipient> KeyExchange(
                byte[] key,
                IEnumerable<CryptographicKey> recipients) {

        // perform a key exchange for each recipient.
        var result = new List<DareRecipient>();
        foreach (var encryptionKey in recipients) {
            result.Add(new DareRecipient(key, encryptionKey));
            }

        return result;
        }

    /// <summary>Get the payload plai8ntext.</summary>
    /// <param name="data">The payload data.</param>
    /// <param name="chunkSize">The chunk size.</param>
    /// <returns>The plaintext.</returns>
    protected byte[] GetPayload(byte[] data, int chunkSize = 0) =>
        Encrypt ? GcmWrapperChunked.Transform(data) : data;



    /// <inheritdoc/>
    public ReadOnlySpan<byte> Chunk(ReadOnlySpan<byte> plaintext) {
        if (!Encrypt) {
            return plaintext;
            
            }
        CiphertextBuffer ??= new byte[GcmWrapperChunked.OutputChunk];
        var span = new Span<byte>(CiphertextBuffer);
        GcmWrapperChunked.Chunk(plaintext, span);

        return span;
        }


    /// <inheritdoc/>
    public ReadOnlySpan<byte> Finalize(ReadOnlySpan<byte> plaintext) {
        if (!Encrypt) {
            return plaintext;

            }
        CiphertextBuffer ??= new byte[GcmWrapperChunked.OutputChunk];
        var span = new Span<byte>(CiphertextBuffer);
        var bytes = GcmWrapperChunked.Finalize(plaintext, span);

        return span[..bytes];
        }


    /// <summary>Compute the size of the trailer.</summary>
    /// <returns>The number of trailer bytes.</returns>
    protected int MeasureTrailer() {
        MakeTrailer();
        var trailerBytes = Trailer.GetBytes();
        return trailerBytes.Length;
        }

    /// <summary>Construct the trailer.</summary>
    protected virtual void MakeTrailer() {
        if (PayloadDigest is not null) {
            Trailer ??= new();
            Manifest ??= GetManifest(DigestId, MetadataDigest, PayloadDigest, Malt);

            if (WriteManifest) {
                Trailer.Manifest = Manifest;
                }
            if (WritePayloadDigest) {
                Trailer.PayloadDigest = PayloadDigest;
                }

            if (Sign) {
                Trailer ??= new();
                if (SignMode == SignMode.Frame | SignMode == SignMode.FramePartial |
                        SignMode == SignMode.FrameTree) {
                    Trailer.Signatures = [];
                    foreach (var key in Signers.IfEnumerable()) {
                        var signer = new EarlSignature(key, Manifest);
                        Trailer.Signatures.Add(signer);
                        }
                    }
                }
            }

        }


    /// <summary>
    /// Compute the manifest of  <paramref name="contentMetadataDigest"/>, 
    /// <paramref name="payloadDigest"/> and optional <paramref name="protectedData"/> using
    /// the digest algorithm <paramref name="digest"/>
    /// </summary>
    /// <param name="digest">The digest algorithm.</param>
    /// <param name="contentMetadataDigest">Digest of the Content Metadata.</param>
    /// <param name="payloadDigest">Digest of the payload.</param>
    /// <param name="protectedData">Optional additional protected data.</param>
    /// <returns>The manifest bytes.</returns>
    public static byte[] GetManifest(
                CryptoAlgorithmId digest,
                byte[] contentMetadataDigest,
                byte[] payloadDigest,
                byte[]? protectedData = null) {
        var oid = digest.ToOID().ParseOid();
        var stream = new MemoryStream();

        stream.Write(oid);
        stream.Write(contentMetadataDigest);
        stream.Write(payloadDigest);
        if (protectedData != null) {
            stream.Write(protectedData);
            }

        return stream.ToArray();
        }
    }
