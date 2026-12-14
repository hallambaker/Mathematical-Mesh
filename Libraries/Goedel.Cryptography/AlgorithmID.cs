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


using System;

using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Goedel.Cryptography;

/// <summary>
/// Extension class to manage OID and XML references.
/// </summary>
public static partial class AlgorithmID {

    /// <summary>
    /// Mapping of XML DigSig entries to CryptoAlgorithmID
    /// </summary>
    static readonly Dictionary<string, CryptoAlgorithmId> XMLToID =
        new() {
                { "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256", CryptoAlgorithmId.RSASign | CryptoAlgorithmId.SHA_2_256 },
                { "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512", CryptoAlgorithmId.RSASign | CryptoAlgorithmId.SHA_2_512 },
                { "http://www.w3.org/2001/04/xmlenc#aes128-cbc", CryptoAlgorithmId.AES128CBC },
                { "http://www.w3.org/2001/04/xmlenc#aes256-cbc", CryptoAlgorithmId.AES256CBC },
                { "http://www.w3.org/2001/04/xmlenc#kw-aes128", CryptoAlgorithmId.KW3394_AES128 },
                { "http://www.w3.org/2001/04/xmlenc#kw-aes256", CryptoAlgorithmId.KW3394_AES256 },
                { "http://www.w3.org/2009/xmlenc11#rsa-oaep", CryptoAlgorithmId.RSAExch },
                { "http://www.w3.org/2001/04/xmlenc#rsa-1_5", CryptoAlgorithmId.RSAExch_P15 },
                { "http://www.w3.org/2001/04/xmlenc#sha256", CryptoAlgorithmId.SHA_2_256 },
                { "http://www.w3.org/2001/04/xmlenc#sha512", CryptoAlgorithmId.SHA_2_512 },
                { "http://www.w3.org/2007/05/xmldsig-more#sha3-256", CryptoAlgorithmId.SHA_3_256 },
                { "http://www.w3.org/2007/05/xmldsig-more#sha3-512", CryptoAlgorithmId.SHA_3_512 },
                { "http://www.w3.org/2009/xmlenc11#aes128-gcm", CryptoAlgorithmId.AES128GCM },
                { "http://www.w3.org/2009/xmlenc11#aes256-gcm", CryptoAlgorithmId.AES256GCM },
                { "http://www.w3.org/2009/xmlenc11#dh-es", CryptoAlgorithmId.DH },
            };

    static readonly Dictionary<CryptoAlgorithmId, string> IDToXML =
        new();


    /// <summary>
    /// Mapping of OID entries to CryptoAlgorithmID. This is populated with values for 
    /// the common algorithms (SHA-2 / AES / RSA / HMAC. Additional values may be added
    /// by providers as they register additional algorithms.
    /// </summary>
    /// 
    static readonly Dictionary<string, CryptoAlgorithmId> OIDToID =
        new() {
                { PKIX.Constants.OIDS__sha256WithRSAEncryption, CryptoAlgorithmId.RSASign_SHA_2_256 },
                { PKIX.Constants.OIDS__sha512WithRSAEncryption, CryptoAlgorithmId.RSASign_SHA_2_512 },
                { PKIX.Constants.OIDS__rsaEncryption, CryptoAlgorithmId.RSAExch_P15 },
                { PKIX.Constants.OIDS__rsaOAEPEncryptionSET, CryptoAlgorithmId.RSAExch },
                { PKIX.Constants.OIDS__id_aes128_cbc, CryptoAlgorithmId.AES128CBC },
                { PKIX.Constants.OIDS__id_aes128_wrap, CryptoAlgorithmId.KW3394_AES128 },
                { PKIX.Constants.OIDS__id_aes128_gcm, CryptoAlgorithmId.AES128GCM },
                { PKIX.Constants.OIDS__id_aes256_cbc, CryptoAlgorithmId.KW3394_AES256 },
                { PKIX.Constants.OIDS__id_aes256_wrap, CryptoAlgorithmId.AES256CBC },
                { PKIX.Constants.OIDS__id_aes256_gcm, CryptoAlgorithmId.AES256GCM },
                { PKIX.Constants.OIDS__id_hmacWithSHA256, CryptoAlgorithmId.HMAC_SHA_2_256 },
                { PKIX.Constants.OIDS__id_hmacWithSHA512, CryptoAlgorithmId.HMAC_SHA_2_512 },
                { PKIX.Constants.OIDS__id_sha256, CryptoAlgorithmId.SHA_2_256 },
                { PKIX.Constants.OIDS__id_sha512, CryptoAlgorithmId.SHA_2_512 },
                { PKIX.Constants.OIDS__id_sha3_256, CryptoAlgorithmId.SHA_3_256 },
                { PKIX.Constants.OIDS__id_sha3_512, CryptoAlgorithmId.SHA_3_512 }
            };

    static readonly Dictionary<CryptoAlgorithmId, HashAlgorithmName> IDtoHashAlgorithmName =
        new() {
                { CryptoAlgorithmId.SHA_1_DEPRECATED, HashAlgorithmName.SHA1 },
                { CryptoAlgorithmId.SHA_2_256, HashAlgorithmName.SHA256 },
                { CryptoAlgorithmId.SHA_2_512, HashAlgorithmName.SHA512 }
            };

    /// <summary>
    /// Calculate the digest of <paramref name="Input"/> using digest <paramref name="CryptoAlgorithmID"/>.
    /// </summary>
    /// <param name="CryptoAlgorithmID">The digest algorithm to use.</param>
    /// <param name="Input">The data to be digested.</param>
    /// <returns>The digest value.</returns>
    static public byte[] GetDigest(this CryptoAlgorithmId CryptoAlgorithmID, byte[] Input) {
        var Provider = CryptoCatalog.Default.GetDigest(CryptoAlgorithmID);
        return Provider.ProcessData(Input);

        }


    static readonly Dictionary<CryptoAlgorithmId, string> IDToOID =
        new();

    //public static Dictionary<CryptoAlgorithmId, HashAlgorithmName> IDtoHashAlgorithmName1 => IDtoHashAlgorithmName;

    static AlgorithmID() {

        foreach (var Entry in XMLToID) {
            IDToXML.Add(Entry.Value, Entry.Key);
            }
        foreach (var Entry in OIDToID) {
            IDToOID.Add(Entry.Value, Entry.Key);
            }
        }


    /// <summary>
    /// Add an algorithm entry. Note this is not thread safe and is only intended to be 
    /// called during class library initialization.
    /// </summary>
    /// <param name="ID">CryptoAlgorithmID Identifier</param>
    /// <param name="OID">OID</param>
    /// <param name="XML">XML Signature and Encryption algorithm identifier</param>
    public static void Add(CryptoAlgorithmId ID, string OID = null, string XML = null) {
        if (OID != null) {
            IDToOID.Add(ID, OID);
            OIDToID.Add(OID, ID);
            }
        if (XML != null) {
            IDToXML.Add(ID, XML);
            XMLToID.Add(XML, ID);
            }
        }


    /// <summary>
    /// Get the CryptoAlgorithmID corresponding to an XML DigSig URL
    /// </summary>
    /// <param name="id">XML Signature and Encryption algorithm identifier</param>
    /// <returns>Algorithm Identifier</returns>
    public static CryptoAlgorithmId FromXMLID(this string id) {
        var Found = XMLToID.TryGetValue(id, out var Result);
        return Found ? Result : CryptoAlgorithmId.NULL;
        }


    /// <summary>
    /// Get the XML DigSig URL corresponding to a CryptoAlgorithmID
    /// </summary>
    /// <param name="id">Algorithm Identifier</param>
    /// <returns>XML Signature and Encryption algorithm identifier</returns>
    public static string ToXMLID(this CryptoAlgorithmId id) {
        var Found = IDToXML.TryGetValue(id, out var Result);
        return Found ? Result : null;
        }

    /// <summary>
    /// Get the CryptoAlgorithmID corresponding to an XML DigSig URL
    /// </summary>
    /// <param name="id">XML Signature and Encryption algorithm identifier</param>
    /// <returns>Algorithm Identifier</returns>
    public static CryptoAlgorithmId FromOID(this string id) {
        var Found = OIDToID.TryGetValue(id, out var Result);
        return Found ? Result : CryptoAlgorithmId.NULL;
        }

    /// <summary>
    /// Get the XML DigSig URL corresponding to a CryptoAlgorithmID
    /// </summary>
    /// <param name="id">Algorithm Identifier</param>
    /// <returns>XML Signature and Encryption algorithm identifier</returns>
    public static string ToOID(this CryptoAlgorithmId id) {
        var Found = IDToOID.TryGetValue(id, out var Result);
        return Found ? Result : null;
        }

    /// <summary>
    /// Pare the string representing the asn.1 OID <paramref name="oid"/>
    /// to reduce it to byt form.
    /// </summary>
    /// <param name="oid">The oid in string form.</param>
    /// <returns>The oid in byte form.</returns>
    public static byte[] ParseOid(this string oid) {
        string[] split = oid.Trim(' ', '.').Split('.');

        (split.Length >= 2).AssertTrue(CryptographicException.Throw);

        var v0 = int.Parse(split[0]);
        var v1 = int.Parse(split[1]);

        (v0 <= 6).AssertTrue(CryptographicException.Throw);
        (v1 <= 40).AssertTrue(CryptographicException.Throw);

        var first = v0 * 40 + v1;

        var length = 1;
        for (var i = 2; i < split.Length; i++) {
            var vn = int.Parse(split[i]);
            length += countLen(vn);
            }

        var bytes = new byte[length];

        var pos = addByte(bytes, (byte)first, 0);
        for (var i = 2; i < split.Length; i++) {
            var vn = int.Parse(split[i]);
            pos = addValue(vn, bytes, pos);
            }

        return bytes;


        int countLen(int value) {
            if (value < 0x80) {
                return 1;
                }
            if (value < 0x4000) {
                return 2;
                }
            if (value < 0x200000) {
                return 3;
                }
            if (value < 0x10000000) {
                return 4;
                }
            return 5;
            }

        int addValue(int data, byte[] bytes, int pos) {
            if (data < 0x80) {
                pos = addByte(bytes, data, pos);
                return pos;
                }
            if (data < 0x4000) {
                pos = addByte(bytes, data & 0x7f, pos);
                pos = addByte(bytes, (data >> 7) | 0x80, pos);
                return pos;
                }
            if (data < 0x200000) {
                pos = addByte(bytes, data & 0x7f, pos);
                pos = addByte(bytes, (data >> 7) | 0x80, pos);
                pos = addByte(bytes, (data >> 14) | 0x80, pos);
                return pos;
                }
            if (data < 0x10000000) {
                pos = addByte(bytes, data & 0x7f, pos);
                pos = addByte(bytes, (data >> 7) | 0x80, pos);
                pos = addByte(bytes, (data >> 14) | 0x80, pos);
                pos = addByte(bytes, (data >> 21) | 0x80, pos);
                return pos;
                }
            pos = addByte(bytes, data & 0x7f, pos);
            pos = addByte(bytes, (data >> 7) | 0x80, pos);
            pos = addByte(bytes, (data >> 14) | 0x80, pos);
            pos = addByte(bytes, (data >> 21) | 0x80, pos);
            pos = addByte(bytes, (data >> 28) | 0x80, pos);
            return pos;
            }

        int addByte(byte[] bytes, int value, int pos) {
            bytes[pos++] = (byte)value;
            return pos;
            }

        }



    /// <summary>
    /// Get the .Net Standard Hash algorithm name.
    /// </summary>
    /// <param name="id">The Goedel Algorithm identifier.</param>
    /// <returns>The corresponding .Net algorithm name.</returns>
    public static HashAlgorithmName ToHashAlgorithmName(this CryptoAlgorithmId id) {
        IDtoHashAlgorithmName.TryGetValue(id.Bulk(), out var Result);
        return Result;
        }

    /// <summary>Returns the key size for the specified algorithm</summary>
    /// <param name="id">The algorithm</param>
    /// <returns>The key size.</returns>
    /// <exception cref="InvalidAlgorithm">The operation is not supported
    /// for this algorithm</exception>
    public static int KeySize(this CryptoAlgorithmId id) => id switch {
        CryptoAlgorithmId.AES256GCM => 256,
        CryptoAlgorithmId.AES256OCB => 256,

        CryptoAlgorithmId.AES192GCM => 192,
        CryptoAlgorithmId.AES192OCB => 192,
        
        CryptoAlgorithmId.AES128GCM => 128,
        CryptoAlgorithmId.AES128OCB => 128,

        _ => throw new InvalidAlgorithm()
        };

    /// <summary>Returns the key size for the specified algorithm</summary>
    /// <param name="id">The algorithm</param>
    /// <returns>The key size.</returns>
    /// <exception cref="InvalidAlgorithm">The operation is not supported
    /// for this algorithm</exception>
    public static int TagSize(this CryptoAlgorithmId id) => id switch {
        CryptoAlgorithmId.AES256GCM => 128,
        CryptoAlgorithmId.AES256OCB => 128,

        CryptoAlgorithmId.AES192GCM => 128,
        CryptoAlgorithmId.AES192OCB => 128,

        CryptoAlgorithmId.AES128GCM => 128,
        CryptoAlgorithmId.AES128OCB => 128,

        _ => throw new InvalidAlgorithm()
        };

    /// <summary>Returns the key size for the specified algorithm</summary>
    /// <param name="id">The algorithm</param>
    /// <returns>The key size.</returns>
    /// <exception cref="InvalidAlgorithm">The operation is not supported
    /// for this algorithm</exception>
    public static int IVSize(this CryptoAlgorithmId id) => id switch {
        CryptoAlgorithmId.AES256GCM => 96,
        CryptoAlgorithmId.AES256OCB => 96,

        CryptoAlgorithmId.AES192GCM => 96,
        CryptoAlgorithmId.AES192OCB => 96,

        CryptoAlgorithmId.AES128GCM => 96,
        CryptoAlgorithmId.AES128OCB => 96,

        _ => throw new InvalidAlgorithm()
        };
    }
