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

    /// <summary>The envelope trailer.</summary>
    public Unprotected Trailer { get; set; } = Trailer;

    /// <summary>Erase the envelope payload.</summary>
    /// <returns>The salt value to be used in place of the salt.</returns>
    public byte[] Erase() {

        return UnsignedHeader?.Erase();

        }






    }


public partial class Unprotected {

    /// <summary>Return a shallow copy of the header</summary>
    /// <returns></returns>
    public Unprotected ShallowCopy() => (Unprotected)this.MemberwiseClone();



    /// <summary>Return a payload decryption instance.</summary>
    /// <param name="keyLocate">Key collection to be used to decode the key identifier.</param>
    /// <param name="salt">Override for the salt value to allow decryption of incrementally
    /// encrypted frames.</param>
    /// <returns>The decryption instance.</returns>
    public IChunk? GetUnwrapper(IKeyLocate keyLocate, byte[]? salt = null) {
        if (EncryptionAlgorithm is null) {
            return null;
            }

        salt ??= Salt;
        salt.AssertNotNull(ItemErased.Throw);

        var encryptId = EncryptionAlgorithm.ToCryptoAlgorithmID();
              


        var key = keyLocate.Decrypt(Recipients, encryptId);
        int chunk = Chunk ?? 4096;


        //Console.WriteLine($"Key {key.ToStringBase16FormatHex()}");
        //Console.WriteLine($"Salt {salt.ToStringBase16FormatHex()}");

        return new GcmUnwrapperChunked(key, salt, encryptId, chunk);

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