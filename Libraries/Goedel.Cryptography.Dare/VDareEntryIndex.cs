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

namespace Goedel.Cryptography.Dare;

/// <summary>Intern the specified frame parameters and return a new
/// <see cref="VDareEntryIndex"/>.</summary>
/// <param name="start">Firat byte of the frame (including the frame 
/// length specifier).</param>
/// <param name="length">Length of the frame in bytes (including the 
/// frame length specifiers).</param>
/// <param name="payloadStart">First byte of the payload (excluding the
/// length specifier)</param>
/// <param name="payloadLength">Length of the payload in bytes (excluding the
/// length specifier)</param>
/// <param name="unprotected">The parsed unprotected header.</param>
/// <param name="contentMeta">The parsed signed header.</param>
/// <param name="trailer">The parsed trailer.</param>
/// <param name="payload">The payload (optional).</param>
/// <returns>The entry index.</returns>
public delegate VDareEntryIndex InternDelegate(
        long start,
        long length,
        long payloadStart,
        long payloadLength,
        Unprotected unprotected,
        ContentMeta contentMeta,
        Unprotected trailer,
        byte[]? payload = null);



/// <summary>Index of entry in a DARE Sequence.</summary>
/// <param name="Frame">The frame number.</param>
/// <param name="Start">The first byte of the frame</param>
/// <param name="Length">The number of bytes in the frame.</param>
/// <param name="PayloadStart">The first byte of the payload.</param>
/// <param name="PayloadLength">The number of bytes in the payload</param>
public record VDareEntryIndex(
        long Frame,
        long Start,
        long Length,
        long PayloadStart,
        long PayloadLength) {

    /// <summary>Envelope constructed from the corresponding entry.</summary>
    public EarlEnvelope? EarlEnvelope { get; set; } = null;

    /// <summary>The primary key.</summary>
    public string Id { get; set; } = null;


    ///// <summary>The index of the previous entry.</summary>
    //public VDareEntryIndex? Previous { get; set; } = null;
    
    /// <summary>If true, the entry object has been deleted.</summary>
    public bool Deleted { get; set; } = false;



    //**************************************
    /// <summary>The payload value.</summary>
    public byte[] PayloadDigest { get; set; } = null;

    /// <summary>The payload value.</summary>
    public byte[] Manifest { get; set; } = null;

    /// <summary>The payload value.</summary>
    public byte[] ContentMetadataBytes { get; set; } = null;


    /// <summary>Verify the signature block on the frame.</summary>
    /// <param name="keyLocate">Key collection used to resolve the key
    /// identifier in the signature.</param>
    /// <param name="checkPayload">If true, check the envelope payload
    /// matches the payload digest specified.</param>
    /// <returns>True if and only if the signature verified.</returns>
    /// <exception cref="NoDigest">The signature could not be checked because
    /// <paramref name="checkPayload"/> was true and the payload digest 
    /// had not been computed.</exception>
    public bool VerifySignatureBlock(IKeyLocate keyLocate, bool checkPayload = true) {

        var signatures = EarlEnvelope.Trailer.Signatures ?? EarlEnvelope.UnsignedHeader.Signatures;
        var payloadDigest = EarlEnvelope.Trailer.PayloadDigest ?? EarlEnvelope.UnsignedHeader.PayloadDigest;

        // Throw an error if we don't have an envelope digest.
        if (checkPayload) {
            PayloadDigest.AssertNotNull(NoDigest.Throw);
            }

        if (PayloadDigest != null) {
            PayloadDigest.AssertEqual(payloadDigest, NoDigest.Throw);
            }

        if (signatures.IsEmpty()) {
            return true; // no signatures to check.
            }

        GetManifest();

        foreach (var signature in signatures) {
            if (signature?.Value is null) {
                return false;
                }
            if (!keyLocate.TryFindPublicKey(signature.KeyIdentifier, out var key)) {
                // unknown key.
                return false;
                }
            if (!key.VerifyManifest(Manifest, signature.Value)) {
                return false;
                }


            }


        return true;
        }





    private void GetManifest() {
        if (Manifest is not null) {
            return;
            }
        EarlEnvelope.UnsignedHeader.DigestAlgorithm.AssertNotNull(NYI.Throw);

        var digestId = EarlEnvelope.UnsignedHeader.DigestAlgorithm.ToCryptoAlgorithmID();

        var digest = digestId.CreateDigest();
        var metadataDigest = digest.ComputeHash(ContentMetadataBytes);
        ContentMetadataBytes = null; // no longer needed.

        Manifest = VDareEnvelopeWriter.GetManifest(digestId, metadataDigest, PayloadDigest);
        }






    }

/// <summary>Typed tndex of entry in a DARE Sequence.</summary>
/// <param name="Frame">The frame number.</param>
/// <param name="Start">The first byte of the frame</param>
/// <param name="Length">The number of bytes in the frame.</param>
/// <param name="PayloadStart">The first byte of the payload.</param>
/// <param name="PayloadLength">The number of bytes in the payload</param>
/// <typeparam name="T">The type of the corresponding entry payload.</typeparam>
public record VDareEntryIndex<T>(
        long Frame,
        long Start,
        long Length,
        long PayloadStart,
        long PayloadLength) : VDareEntryIndex (Frame, Start, Length, PayloadStart, PayloadLength) 
                where T : JsonObject {
    /// <summary>The payload as a JSonObject</summary>
    public JsonObject JsonObject { get; set; } = null;



    /// <summary>The payload as the underlying type.</summary>
    public T Object => JsonObject as T;

    /// <summary>If true, this is the default entry.</summary>
    public bool Default { get; set; }

    /// <summary>The primary key.</summary>
    public string PrimaryKey => Object?._PrimaryKey ?? EarlEnvelope?.SignedHeader?.UniqueId;

    /// <summary>The list of secondary keys.</summary>
    public List<string> SecondaryKeys => Object?._SecondaryKeys ?? EarlEnvelope?.SignedHeader?.Labels;

    }

