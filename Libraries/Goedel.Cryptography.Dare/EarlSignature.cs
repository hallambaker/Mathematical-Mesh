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

/// <summary>
/// EARL Signature property.
/// </summary>
public partial class EarlSignature {

    /// <summary>
    /// Constructor used for deserialization.
    /// </summary>
    public EarlSignature() {
        }

    /// <summary>
    /// Constructor returning a signature entry for use in an unprotected header before
    /// the manifest has been computed.
    /// </summary>
    /// <param name="key">The key to sign under.</param>
    public EarlSignature(
                CryptographicKey key) {
        Alg = key.CryptoAlgorithmId.ToJoseID();
        KeyIdentifier = key.KeyIdentifier;

        }

    /// <summary>
    /// Constructor returning a signature entry specifying the signature value..
    /// </summary>
    /// <param name="key">The key to sign under.</param>
    /// <param name="manifest">The manfest to be signed.</param>
    public EarlSignature(
                CryptographicKey key,
                byte[] manifest) {

        KeyIdentifier = key.KeyIdentifier;
        (Value, _) = key.SignManifest(manifest);
        }



    

    /// <summary>Verify this signature against the manifest <paramref name="manifest"/>
    /// using <paramref name="keyLocate"/> to obtain the public key.</summary>
    /// <param name="keyLocate">Key location function.</param>
    /// <param name="manifest">Frame manifest.</param>
    /// <returns>True if and only if the signature is valid.</returns>

    public bool Verify(IKeyLocate keyLocate, byte[] manifest) {
        if (!keyLocate.TryFindPublicKey(KeyIdentifier, out var key)) {
            // unknown key.
            return false;
            }

        // Handle the frame signature case
        if (Proof is null) {
            return key.VerifyManifest(manifest, Value);
            }

        // Handle the tree digest case.
        byte[] apex = ExtractApex(manifest);
        return key.VerifyManifest(apex, Value);

        }

    /// <summary>Construct the apex digest value for a tree signature using
    /// <paramref name="manifest"/> for the frame manifest.</summary>
    /// <param name="manifest">Frame manifest.</param>
    /// <returns>The computed apex digest.</returns>
    public byte[] ExtractApex(byte[] manifest) {
        var digestId = DigestAlgorithm.ToCryptoAlgorithmID();
        var digest = digestId.CreateDigest();

        var apex = digest.ComputeHash(manifest);

        long mask = 1;
        long frame = Frame ?? 0;
        long signer = Signer ?? 0;
        foreach (var proof in Proof) {
            var bit = ((frame & mask) > 0);

            if (bit | (frame > signer)) {
                //Console.WriteLine($"Proof  {proof.ToStringBase16(length: 4)} Apex  {apex.ToStringBase16(length: 4)}");
                apex = digest.CombineDigests(proof, apex);
                }
            else {
                //Console.WriteLine($"Apex  {apex.ToStringBase16(length: 4)} Proof  {proof.ToStringBase16(length: 4)}");
                apex = digest.CombineDigests(apex, proof);
                }

            frame |= mask;
            mask <<= 1;
            }

        //Console.WriteLine($"Final Apex {apex.ToStringBase16(length: 4)}");
        return apex;
        }

    static void DumpDigest(string tag, byte[] bytes) => Console.WriteLine($"{tag,-10} {bytes.ToStringBase16FormatHex(length: 16)}");



    }
