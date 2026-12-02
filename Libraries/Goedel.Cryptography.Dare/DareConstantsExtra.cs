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

public partial class DareConstants {

    /// <summary>Type identifier for envelopes.</summary>
    public static readonly byte[] TypeIdentifierDareEnvelope = [248];

    /// <summary>Type identifier for envelopes.</summary>
    public static readonly ulong TypeIdentifierDareEnvelopeL =
            MakeLong(TypeIdentifierDareEnvelope);

    /// <summary>Type identifier for sequences.</summary>
    public static readonly byte[] TypeIdentifierDareSequence = [249, 00];

    /// <summary>Type identifier for sequences.</summary>
    public static readonly ulong TypeIdentifierDareSequenceL = 
            MakeLong(TypeIdentifierDareSequence);


    /// <summary>Type identifier for sequences.</summary>
    public static readonly byte[] TypeIdentifierDareSequenceGuarded = [249, 02];


    static ulong MakeLong(byte[] identifier) {
        ulong result = 0;
        foreach (var item in identifier) {
            result = (result <<8) + item;
            }
        return result;
        }
    }
