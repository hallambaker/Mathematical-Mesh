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
namespace Goedel.Cryptography.Dare;

/// <summary>A DARE envelope with varint framing.</summary>
/// <param name="UnsignedHeader">The unsigned header.</param>
/// <param name="SignedHeader">The signed header</param>
/// <param name="Trailer">The trailer</param>
/// <param name="Payload">The payload data.</param>
public record EarlEnvelope (
            Unprotected UnsignedHeader,
            ContentMeta SignedHeader,
            Unprotected Trailer,
            byte[]? Payload = null
        ) {

    /// <summary>The payload value.</summary>
    public byte[] Payload { get; set; } = Payload;


    public Unprotected Trailer { get; set; } = Trailer;

    ///// <summary>First byte of the payload in the stream.</summary>
    //public long Start { get; set; }

    ///// <summary>Length of the payload.</summary>
    //public ulong Length {get; set; }

    ///// <summary>The payload value.</summary>
    //public byte[] PayloadDigest { get; set; } = null;

    ///// <summary>The payload value.</summary>
    //public byte[] Manifest { get; set; } = null;

    ///// <summary>The payload value.</summary>
    //public byte[] ContentMetadataBytes { get; set; } = null;

    public byte[] Erase() {

        return UnsignedHeader?.Erase();

        }


    //public bool VerifySignatureBlock(IKeyLocate keyLocate, bool checkPayload=true) {

    //    var signatures = Trailer.Signatures ?? UnsignedHeader.Signatures;
    //    var payloadDigest = Trailer.PayloadDigest ?? UnsignedHeader.PayloadDigest;

    //    // Throw an error if we don't have an envelope digest.
    //    if (checkPayload) {
    //        PayloadDigest.AssertNotNull(NoDigest.Throw);
    //        }

    //    if (PayloadDigest != null) {
    //        PayloadDigest.AssertEqual(payloadDigest, NoDigest.Throw);
    //        }

    //    if (signatures.IsEmpty()) {
    //        return true; // no signatures to check.
    //        }

    //    GetManifest();

    //    foreach (var signature in signatures) {
    //        if (signature?.Value is null) {
    //            return false;
    //            }
    //        if (!keyLocate.TryFindPublicKey(signature.KeyIdentifier, out var key)) {
    //            // unknown key.
    //            return false;
    //            }
    //        if (!key.VerifyManifest(Manifest, signature.Value)) {
    //            return false;
    //            }


    //        }


    //    return true;
    //    }



    //private void GetManifest() {
    //    if (Manifest is not null) {
    //        return;
    //        }
    //    UnsignedHeader.DigestAlgorithm.AssertNotNull(NYI.Throw);

    //    var digestId = UnsignedHeader.DigestAlgorithm.ToCryptoAlgorithmID();
        
    //    var digest = digestId.CreateDigest();
    //    var metadataDigest = digest.ComputeHash(ContentMetadataBytes);
    //    ContentMetadataBytes = null; // no longer needed.

    //    Manifest = VDareEnvelopeWriter.GetManifest(digestId, metadataDigest, PayloadDigest);
    //    }

    }


public partial class Unprotected {

    /// <summary>Return a shallow copy of the header</summary>
    /// <returns></returns>
    public Unprotected ShallowCopy() => (Unprotected)this.MemberwiseClone();




    public IChunk? GetUnwrapper(IKeyLocate keyLocate) {
        if (EncryptionAlgorithm is null) {
            return null;
            }

        Salt.AssertNotNull(ItemErased.Throw);

        var encryptId = EncryptionAlgorithm.ToCryptoAlgorithmID();
        var key = keyLocate.Decrypt(Recipients, encryptId);
        int chunk = Chunk ?? 4096;


        Console.WriteLine($"Key {key.ToStringBase16FormatHex()}");
        Console.WriteLine($"Salt {Salt.ToStringBase16FormatHex()}");

        return new GcmUnwrapperChunked(key, Salt, encryptId, chunk);

        }



    /// <summary></summary>
    public byte[] Erase() {
        // Hack: Consider using the Malt value inside ContentType and verify that on read.

        if (DigestAlgorithm is not null) {
            var digestId = DigestAlgorithm.ToCryptoAlgorithmID();

            var digest = digestId.CreateDigest();
            Malt = digest.ComputeHash(Salt);
            }
        Salt = null;

        return Malt;
        }

    }