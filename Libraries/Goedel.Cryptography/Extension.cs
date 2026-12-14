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
using Goedel.IO;

using System.Security.Cryptography.X509Certificates;


namespace Goedel.Cryptography;

/// <summary>Digest Modes</summary>
public enum SignMode {

    /// <summary>Do not compute any digest.</summary>
    None,

    /// <summary>Compute the frame digest and sign the frame.</summary>
    Frame,

    /// <summary>Compute the frame digest and a partial proof chain.</summary>
    Partial,

    /// <summary>Compute the complete proof chain.</summary>
    Tree,

    /// <summary>Compute the frame digest and a partial proof chain. 
    /// Sign only the frame.</summary>
    FramePartial,

    /// <summary>Compute the frame digest and the complete proof chain.
    /// Sign both.</summary>
    FrameTree


    }

/// <summary>Encryption mode</summary>
public enum EncryptMode {

    /// <summary>Do not encrypt.</summary>
    None,

    /// <summary>Encrypt frames under a primary key of all zeros with a random salt. This
    /// allows frames to be erased by overwriting the salt while allowing keyless access
    /// to other frames.</summary>
    Zero,

    /// <summary>Encrypt all frames under a primary key specificed by a key exchange
    /// in frame zero.</summary>
    Single,

    /// <summary>Encrypt every frame under a primary key specified in the current or 
    /// pervious frame. This allows for key rotation and for a party that has only the
    /// encryption key to append frames to a sequence.</summary>
    Multiple,

    /// <summary>Encrypt this frame under a fresh key exchange.</summary>
    Rotate,

    /// <summary>Encrypt each frame under a fresh key exchange</summary>
    Frame

    }


/// <summary>
/// A general parking ground for methods converting from platform to
/// portable structures.
/// </summary>
public static class ExtensionMethods {





    ///<summary>Buffer for copying chunks of data from one stream to another.</summary> 
    public static ulong CopyBufferSize { get; } = 4096;


    /// <summary>
    /// If <paramref name="buffer"/> is not null, present the entire contents to
    /// the digest function <paramref name="hashAlgorithm"/>.
    /// </summary>
    /// <param name="hashAlgorithm">The digest function to use.</param>
    /// <param name="buffer">The data to be digested.</param>
    public static void Digest(this HashAlgorithm hashAlgorithm, byte[] buffer) {
        if (buffer != null) {
            hashAlgorithm.TransformBlock(buffer, 0, buffer.Length, buffer, 0);
            }
        }

    /// <summary>
    /// If <paramref name="buffer"/> is not null, present the entire contents to
    /// the digest function <paramref name="hashAlgorithm"/>.
    /// </summary>
    /// <param name="hashAlgorithm">The digest function to use.</param>
    /// <param name="buffer">The data to be digested.</param>
    /// <param name="offset">Location of first byte to digest.</param>
    /// <param name="length">Number of bytes to digest.</param>
    public static void Digest(
                this HashAlgorithm hashAlgorithm, 
                byte[] buffer, 
                int offset,
                int length) {
        if (buffer != null) {
            hashAlgorithm.TransformBlock(buffer, offset, length, buffer, 0);
            }
        }

    static readonly byte[] Last = [];

    /// <summary>
    /// Return the digest value.
    /// </summary>
    /// <param name="hashAlgorithm">The digest algorithm.</param>
    /// <returns>The digest value.</returns>
    public static byte[] GetValue(
                this HashAlgorithm hashAlgorithm) {
        hashAlgorithm.TransformFinalBlock(Last, 0, 0);
        return hashAlgorithm.Hash;

        }

    /// <summary>
    /// Compute the SHA3-512 hash of the file <paramref name="file"/>
    /// and return the result.
    /// </summary>
    /// <param name="file">The file to digest.</param>
    /// <returns>The SHA3-512 digest of the contents of the file.</returns>
    public static byte[] Sha3_512(this string file) {
        using var provider = SHA3_512.Create();
        using var stream = file.OpenFileReadShared();
        return provider.ComputeHash(stream);
        }

    /// <summary>
    /// Compute the SHA3-256 hash of the file <paramref name="file"/>
    /// and return the result.
    /// </summary>
    /// <param name="file">The file to digest.</param>
    /// <returns>The SHA3-256 digest of the contents of the file.</returns>
    public static byte[] Sha3_256(this string file) {
        using var provider = SHA3_256.Create();
        using var stream = file.OpenFileReadShared();
        return provider.ComputeHash(stream);
        }

    /// <summary>
    /// Create PKIX RSAPrivateKey from RSAParameters structure.
    /// </summary>
    /// <param name="parameters">The RSA Parameters in .NET format.</param>
    /// <returns>The private key in Goedel format.</returns> 
    public static PkixPrivateKeyRsa GetPkixPrivateKeyRSA(this RSAParameters parameters) => new() {

        Modulus = parameters.Modulus,
        PublicExponent = parameters.Exponent,
        PrivateExponent = parameters.D,
        Prime1 = parameters.P,
        Prime2 = parameters.Q,
        Exponent1 = parameters.DP,
        Exponent2 = parameters.DQ,
        Coefficient = parameters.InverseQ
        };

    /// <summary>
    /// Convert PKIX RSAPrivateKey to RSAParameters structure.
    /// </summary>
    /// <param name="privateKey">RSA key  in System.Security.Cryptography form</param>
    /// <returns>The RSA parameters in PKIX format.</returns>
    public static RSAParameters GetRsaParameters(this PkixPrivateKeyRsa privateKey) => new() {
        Modulus = privateKey.Modulus,
        Exponent = privateKey.PublicExponent,
        D = privateKey.PrivateExponent,
        P = privateKey.Prime1,
        Q = privateKey.Prime2,
        DP = privateKey.Exponent1,
        DQ = privateKey.Exponent2,
        InverseQ = privateKey.Coefficient,
        };

    /// <summary>
    /// Create PKIX RSAPublicKey from RSAParameters structure.
    /// </summary>
    /// <param name="parameters">Input parameters  in System.Security.Cryptography form</param>
    /// <returns>The public key in Goedel format.</returns>
    public static PkixPublicKeyRsa GetPkixPublicKeyRsa(this RSAParameters parameters) => new() {

        Modulus = parameters.Modulus,
        PublicExponent = parameters.Exponent
        };

    /// <summary>
    /// Convert PKIX RSAPublicKey to RSAParameters structure.
    /// </summary>
    /// <param name="publicKey">The RSA public key</param>
    /// <returns>The RSA parameters in System.Security.Cryotography. format.</returns>
    public static RSAParameters GetRsaParameters(this PkixPublicKeyRsa publicKey) => new() {
        Modulus = publicKey.Modulus,
        Exponent = publicKey.PublicExponent,
        };


    /// <summary>
    /// Convert binary data to portable certificate.
    /// </summary>
    /// <param name="data">Input data</param>
    /// <returns>The certificate</returns>
    public static Certificate Certificate(this byte[] data) {
        var X509Cert = X509CertificateLoader.LoadCertificate(data);
        var TBSCertificate = X509Cert.TBSCertificate();
        return new Certificate(data, TBSCertificate);
        }

    /// <summary>
    /// Create a TBSCertificate item from a X509Certificate2 object.
    /// </summary>
    /// <param name="x509Cert">The X509 certificate to form TBS certificate from</param>
    /// <returns>The TBS certificate structure</returns>
    public static TBSCertificate TBSCertificate(this X509Certificate2 x509Cert) {

        var TBSCertificate = new TBSCertificate() {
            Version = x509Cert.Version,
            SerialNumber = BaseConvert.FromBase16(x509Cert.SerialNumber),
            Signature = x509Cert.SignatureAlgorithm.AlgorithmIdentifier(),
            //Issuer = Parse(X509Cert.IssuerName),
            Validity = new Validity(x509Cert.NotBefore, x509Cert.NotAfter),
            //Subject = Parse(X509Cert.SubjectName),
            Extensions = new List<Goedel.Cryptography.PKIX.Extension>(),
            };
        //foreach (var Extension in x509Cert.Extensions) {
        //    //TBSCertificate.Extensions.Add(Parse(Extension));
        //    }
        return TBSCertificate;
        }

    /// <summary>
    /// Convert .NET OID to portable OID
    /// </summary>
    /// <param name="Oid">OID structure in System.Security.Cryptography form</param>
    /// <returns>Portable OID structure</returns>
    public static AlgorithmIdentifier AlgorithmIdentifier(this Oid Oid) => new(Oid.ToString());

    /// <summary>
    /// Convert .NET Distinguished Name to portable list of names.
    /// </summary>
    /// <remarks>NOT IMPLEMENTED STUB</remarks>
    /// <param name="DN">Distinguished Name in System.Security.Cryptography form</param>
    /// <returns>Portable list of Names.</returns>
    public static List<Name> Names(this X500DistinguishedName DN) => throw new NYI();

    /// <summary>
    /// Convert .NET extension to portable extensions 
    /// </summary>
    /// <remarks>NOT IMPLEMENTED STUB</remarks>
    /// <param name="X509Extension">The X509 extension in System.Security.Cryptography form</param>
    /// <returns>Portable extension representation.</returns>
    public static PKIX.Extension Extension(this X509Extension X509Extension) => throw new NYI();

    /// <summary>
    /// Convert CryptoAlgorithmID <paramref name="cryptoAlgorithmID"/> to the 
    /// corresponding UDF identifier.
    /// </summary>
    /// <param name="cryptoAlgorithmID">The identifier to convert</param>
    /// <param name="keysize">Key size (if needed)</param>
    /// <returns>The UDF identifier.</returns>
    public static UdfAlgorithmIdentifier ToUDFID(
            this CryptoAlgorithmId cryptoAlgorithmID, int keysize = 0) => cryptoAlgorithmID switch {
                CryptoAlgorithmId.X25519 => UdfAlgorithmIdentifier.X25519,
                CryptoAlgorithmId.X448 => UdfAlgorithmIdentifier.X448,
                CryptoAlgorithmId.Ed25519 => UdfAlgorithmIdentifier.Ed25519,
                CryptoAlgorithmId.Ed448 => UdfAlgorithmIdentifier.Ed448,
                _ => UdfAlgorithmIdentifier.Any,
                };



    /// <summary>
    /// Copy <paramref name="length"/> bytes from <paramref name="input"/> to
    /// <paramref name="output"/>. This is functionally identical to the base stream
    /// copy method except that it uses a 64 bit length specifier.
    /// </summary>
    /// <param name="input">The input stream.</param>
    /// <param name="output">The output stream.</param>
    /// <param name="length">Number of bytres to copy.</param>
    public static void CopyTo(this Stream input, Stream output, ulong length) {
        var chunk = (int)CopyBufferSize;
        var buffer = new byte[length < CopyBufferSize ? length : CopyBufferSize];

        while (length >= CopyBufferSize) {
            input.ReadExactly(buffer, 0, chunk);
            output.Write(buffer, 0, chunk);
            length -= CopyBufferSize;
            }
        if (length > 0) {
            input.ReadExactly(buffer, 0, (int)length);
            output.Write(buffer, 0, (int)length);
            }
        }

    /// <summary>
    /// Copy <paramref name="length"/> bytes from <paramref name="input"/> to
    /// <paramref name="output"/>, presenting each block of data to the digest
    /// instance <paramref name="digest"/>.
    /// </summary>
    /// <param name="input">The input stream.</param>
    /// <param name="output">The output stream.</param>
    /// <param name="length">Number of bytres to copy.</param>
    /// <param name="digest">The digest algorithm to apply during the copy.</param>
    public static void HashCopyTo(
                this Stream input, 
                Stream output, 
                ulong length,
                HashAlgorithm digest) {
        var chunk = (int)CopyBufferSize;
        var buffer = new byte[length < CopyBufferSize ? length : CopyBufferSize];

        while (length >= CopyBufferSize) {
            input.ReadExactly(buffer, 0, chunk);
            output.Write(buffer, 0, chunk);
            length -= CopyBufferSize;
            digest.Digest(buffer, 0 , chunk);
            }
        if (length > 0) {
            input.ReadExactly(buffer, 0, (int)length);
            output.Write(buffer, 0, (int)length);
            digest.Digest(buffer, 0, (int)length);
            }
        }


    }
