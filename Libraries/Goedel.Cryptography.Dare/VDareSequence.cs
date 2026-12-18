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
using System.IO;
using System.Net;
using System.Runtime.InteropServices;

namespace Goedel.Cryptography.Dare;




/// <summary>Sequence access support.</summary>
public  class VDareSequence : VDareWriter {

    long UnreadStart { get; set; } = 0;

    long UnreadEnd { get; set; } = long.MaxValue;



    /// <summary>Dictionary mapping the frame number to the 
    /// entry index of that frame.</summary>
    public Dictionary<long, VDareEntryIndex> FrameIndexToEntry { get; } = new();

    /// <summary>Dictionary mapping the frame start position to the 
    /// entry index of that frame.</summary>
    public Dictionary<long, VDareEntryIndex> StartToEntry { get; } = new();

    /// <summary>Dictionary mapping the frame end position (i.e.
    /// start of the next frame) to the entry index of that frame.</summary>
    public Dictionary<long, VDareEntryIndex> EndToEntry { get; } = new();
    /// <summary>Index record of the first entry in the sequence.</summary>
    public virtual VDareEntryIndex? IndexFirst { get; private set; }


    /// <summary>Index record of the last entry in the sequence.</summary>
    public virtual VDareEntryIndex? IndexLast{ get; private set; }

    /// <summary>The first frame in the sequence.</summary>
    public EarlEnvelope FrameFirst => IndexFirst.EarlEnvelope;

    /// <summary>The last frame in the sequence.</summary>
    public EarlEnvelope FrameLast => IndexLast.EarlEnvelope;


    /// <summary>The first byte of the sequence entries (after the first frame).</summary>
    public long StartEntries {get; private set; }



    /// <summary>The underlying stream.</summary>
    public VDareStream Stream { get; }

    /// <summary>The file name bound to the underlying stream.</summary>
    public string Filename => Stream.Filename;

    /// <summary>Position of the next frame.</summary>
    public long NextFrame { get; set; } = 0;

    /// <summary>The apex digest.</summary>
    public byte[]? ApexDigest { get; set; } = null;

    /// <summary>The digest of the frame manifest.</summary>
    public byte[]? FrameDigest { get; set; } = null;

    /// <summary>The data encoding for the frame mestadata.</summary>
    public DataEncoding DataEncoding { get; set; }

    /// <inheritdoc/>
    protected override void Disposing() {
        Stream.Dispose();
        base.Disposing();
        }

    /// <summary>Cryptographic parameters for the sequence as specified in 
    /// frame 0.</summary>
    public CryptoParameters CryptoParameters { get; set; }

    /// <summary>The key location delegate.</summary>
    public IKeyLocate KeyLocate { get; init; }


    

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="stream">The stream for reads and appends.</param>
    /// <param name="dataEncoding">The data encoding for control blocks.</param>
    protected VDareSequence(
                VDareStream stream,
            DataEncoding dataEncoding = DataEncoding.JSON) {
        Stream = stream;
        DataEncoding = dataEncoding;
        stream.InternDelegate = Intern;
        }


    #region -- Static factory methods Create or open sequence

    /// <summary>Create a new sequence with file name <paramref name="fileName"/> and of
    /// type <paramref name="typeIdentifier"/>.</summary>
    /// <param name="fileName">The file type.</param>
    /// <param name="typeIdentifier">The type identifier.</param>
    /// <param name="cryptoParameters">Cryptographic parameters to apply to the entire
    /// sequence.</param>
    /// <param name="contentMeta">Content metadata for the sequence entries.</param>
    /// <param name="signMode">The signature mode.</param>
    /// <param name="encryptMode">The encryption mode.</param>
    /// <returns>The <see cref="VDareSequence"/> instance.</returns>
    public static VDareSequence Create(
                string fileName,
                CryptoParameters cryptoParameters = null,
                ContentMeta contentMeta = null,
                EarlSequenceIndexType typeIdentifier = EarlSequenceIndexType.None,
                EncryptMode encryptMode = EncryptMode.None,
                SignMode signMode = SignMode.None) {


        var stream = VDareStream.Create(fileName, DareConstants.TypeIdentifierDareSequence) ;
        var result = new VDareSequence(stream);

        //stream.InternDelegate = result.Intern;

        result.CryptoParameters = cryptoParameters;
        result.WriteInitial(cryptoParameters, contentMeta, encryptMode, signMode);


        return result;
        }

    /// <summary>Open an existing sequene in file <paramref name="fileName"/></summary>
    /// <param name="fileName">The file type.</param>
    /// <param name="keyLocate">Key location instance to be used to resolve key lookups.</param>
    /// <returns>The <see cref="VDareSequence"/> instance.</returns>
    public static VDareSequence Open(
            string fileName,
            IKeyLocate keyLocate) {


        var stream = VDareStream.Open(fileName, DareConstants.TypeIdentifierDareSequence);

        var sequence = new VDareSequence(stream) { 
            KeyLocate = keyLocate
            };
        //stream.InternDelegate = sequence.Intern;
        sequence.ReadInitial();

        return sequence;
        }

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
    public virtual VDareEntryIndex Intern(
                long start,
                long length,
                long payloadStart,
                long payloadLength,
                Unprotected unprotected,
                ContentMeta contentMeta,
                Unprotected trailer,
                byte[]? payload = null
                ) {

        var envelope = new EarlEnvelope(unprotected, contentMeta, trailer, payload);

        var entry = new VDareEntryIndex(unprotected.Frame ?? -1,
                    start, length, payloadStart, payloadLength) {
            EarlEnvelope = envelope,
            Id = contentMeta?.UniqueId
            };


        var previous = PreviousFrame(entry.Frame);
        //Console.WriteLine($"Entry {entry.Frame}  Start {entry.Start}   Previous {previous} Tree {entry.EarlEnvelope.UnsignedHeader.TreePosition}");

        FrameIndexToEntry.AddSafe(entry.Frame, entry);
        StartToEntry.AddSafe(entry.Start, entry);
        EndToEntry.AddSafe(entry.Start+entry.Length, entry);
        return entry;
        }

    /// <summary>Write the initial sequence record.</summary>
    protected virtual void WriteInitial(
                CryptoParameters cryptoParameters=null,
                ContentMeta contentMeta=null,
                EncryptMode encryptMode = EncryptMode.None,
                SignMode signMode = SignMode.None) {

        IndexFirst = Append(Array.Empty<byte>(), cryptoParameters, contentMeta, true,
            encryptMode:encryptMode, signMode:signMode);
        //IndexLast = IndexFirst;
        }

    /// <summary>Rotate the encryption keys</summary>
    public void RotateEncryption() {
        }


    /// <summary>Append the entry data <paramref name="entry"/> to the sequence
    /// with content metadata <paramref name="contentMeta"/>.</summary>
    /// <param name="entry">The payload to add.</param>
    /// <param name="contentMeta">Content metadata.</param>
    /// <param name="index">If true, index the entry.</param>
    /// <param name="signMode">The signature mode.</param>
    /// <param name="encryptMode">The encryption mode.</param>
    /// <param name="cryptoParameters">Cryptographic parameters to be used for the 
    /// frame. If not null, override the parameters for the sequence.</param>
    /// <returns>The entry index for the added envelope.</returns>
    public VDareEntryIndex Append(
                byte[] entry,
                CryptoParameters cryptoParameters = null,
                ContentMeta contentMeta = null,
                bool index = false,
                EncryptMode encryptMode = EncryptMode.None, 
                SignMode signMode=SignMode.Frame) {

        cryptoParameters ??= CryptoParameters;

        var frameIndex = NextFrame++;
        var unprotected = new Unprotected() {
            Frame = frameIndex,
            TreePosition = PreviousFramePosition(frameIndex)
            };

        Initialize(ContentMeta, unprotected, cryptoParameters?.EncryptionKeys, cryptoParameters?.SignerKeys,
            cryptoParameters?.DigestId ?? CryptoAlgorithmId.Default,
            cryptoParameters?.EncryptId ?? CryptoAlgorithmId.Default,
            encryptMode: encryptMode, signMode: signMode);

        var payload = GetPayload(entry);

        if (Digest is not null) {
            PayloadDigest = Digest?.ComputeHash(payload);
            Manifest = GetManifest(DigestId, MetadataDigest, PayloadDigest, Malt);
            }

 

        // Compute the trees here


        MakeTrailer();

        var frame = new EarlEnvelope(Unprotected, contentMeta, Trailer, payload);
        //DumpFrame(frame);


        IndexLast = Stream.Append(Unprotected, contentMeta, payload, Trailer);
        IndexLast.EarlEnvelope = frame;

        //// If a hints tree is being maintained AND
        //if (hintsTree != null && IsApex()) {
        //    hintsTree.Add(ApexDigest);
        //    }

        return IndexLast;
        }



    /// <inheritdoc/>
    protected override void MakeTrailer() {
        Trailer = null;
        base.MakeTrailer();


        if (SignMode == SignMode.Partial | SignMode == SignMode.FramePartial) {
            MakePartial();
            if (IsApex()) {
                //Unprotected.HintTree = HintsTree;
                }
            }
        else if (SignMode == SignMode.Tree | SignMode == SignMode.FrameTree) {
            MakePartial();
            //Unprotected.HintTree = HintsTree;
            Trailer.ApexSignatures = [];
            foreach (var key in Signers.IfEnumerable()) {
                var signer = new EarlSignature(key, ApexDigest);
                Trailer.ApexSignatures.Add(signer);
                }
            }


        }



    static void DumpFrame(EarlEnvelope envelope) {
        Console.WriteLine($"Frame {envelope.UnsignedHeader.Frame}");
        DumpDigest("FrameDigest", envelope.Trailer.FrameDigest);
        var proof = envelope.Trailer.ProofTree;
        Console.Write("Proof");
        foreach (var entry in proof) {
            Console.Write($"{entry.ToStringBase16FormatHex(length: 16)}");
            //DumpDigest("  Proof", entry);

            }
        Console.WriteLine();
        if (envelope.Trailer.Hint is not null) {
            DumpDigest("Hint", envelope.Trailer.Hint);
            }
        DumpDigest("ApexDigest", envelope.Trailer.ApexDigest);

        Console.WriteLine();
        }

    static void DumpDigest(string tag, byte[] bytes) => Console.WriteLine($"{tag,-10} {bytes.ToStringBase16FormatHex(length:16)}");



    void MakePartial() {
        FrameDigest = Digest?.ComputeHash(Manifest);

        Trailer.FrameDigest = FrameDigest;




        if (NextFrame == 1) {
            ApexDigest = FrameDigest;
            Trailer.ApexDigest = ApexDigest;
            Trailer.ProofTree = [];
            Trailer.HintTree = [];
            return;
            }

        var proofTree = new List<byte[]>();
        var hintTree = new List<byte[]>();
        byte[] hint= null;

        var lastProof = FrameLast.Trailer.ProofTree;
        var lastApex = FrameLast.Trailer.ApexDigest;
        var left = FrameLast.Trailer.FrameDigest;


        ulong index = (ulong)NextFrame - 1;
        ulong mask = 1;

        // Process the first bit, this is against the prior frame digest.
        var apex = FrameDigest;
        var prior = 0;
        var bit = (index & mask) > 0;
        var uncarry = true;

        if (bit) {
            apex = AddProof(proofTree, left, FrameDigest, true);
            hint = FrameDigest;
            uncarry = false;
            }
        else {
            apex = FrameDigest;

            var xLeft = Prior(lastProof, lastApex, prior++);
            left = AddProof(proofTree, xLeft, left, false);


            uncarry = true;
            }
        index &= ~mask;
        mask <<= 1;

        // Process successive bits
        bool carry = bit;


        while (index > 0) {
            bit = (index & mask) > 0;
            //Console.WriteLine($"Index {index:B8} bit {bit}");
            if (bit) {
                //if (uncarry) {
                //    proofTree.Add(previous);
                //    uncarry = false;
                //    }
                if (uncarry) {
                    //DumpDigest("Left Tree", left);
                    apex = AddProof(proofTree, left, apex, true);
                    uncarry = false;
                    }
                else if (carry) {
                    //Console.WriteLine($"Carry {mask:B8}");
                    left = Prior(lastProof, lastApex, prior++);
                    hint = apex;
                    apex = AddProof(proofTree, left, apex, true);
                    }
                else {
                    //Console.WriteLine($"Set   {mask:B8}");
                    left = Prior(lastProof, lastApex, prior++);
                    apex = AddProof(proofTree, left, apex, true);

                    }
                }

            else {
                //Console.WriteLine($"Unset  {mask:B8}");

                if (uncarry) {
                    var xLeft = Prior(lastProof, lastApex, prior++);
                    left = AddProof(proofTree, xLeft, left, false);
                    }

                carry = false;
                }

            index &= ~mask;
            mask <<= 1;
            }

        //if (last) {
        //    proofTree.Add(previous);
        //    }

        //ApexDigest = [(byte)(NextFrame + 9)];
        ApexDigest = apex;
        Trailer.ApexDigest = ApexDigest;
        Trailer.ProofTree = proofTree;
        Trailer.Hint = hint;
        }


    byte[] AddProof(List<byte[]> proofTree, byte[] left, byte[] right, bool add) {

        if (add) {
            proofTree.Add(left);
            //Console.Write ("+++ ");
            }


        var result = CombineDigests(left, right);

        //Console.WriteLine($"Combine {left.ToStringBase16(length: 4)} {right.ToStringBase16(length: 4)} -> {result.ToStringBase16(length: 4)}");

        return result;
        }


    byte[] Prior(List<byte[]>proof, byte[]apex, int index) =>
        index < proof.Count ? proof[index] : apex;


    long Apex() {
        var count = NextFrame;
        var mask = 1;


        while (true) {
            if (count == mask) { 
                return count-1; 
                }
            count &= ~mask;
            mask <<= 1;
            }
        }


    bool IsApex() {
        var count = NextFrame;

        while (count > 1) {
            if ((count & 1) == 1) {
                return false;
                }

            count >>= 1;
            }

        return true;

        }



    byte[] CombineDigests(byte[] first, byte[] second) => Digest.CombineDigests(first, second);



    /// <summary>Compute the apex digest for the envelope <paramref name="envelope"/>
    /// and verify that it is correct.</summary>
    /// <param name="envelope">The envelope to verify.</param>
    /// <returns>True if the apex digest is correct, otherwise false.</returns>
    public bool CheckApexDigest(EarlEnvelope envelope) {
        var digest = envelope.Trailer.FrameDigest;
        var apex = envelope.Trailer.ApexDigest;
        var proof = envelope.Trailer.ProofTree;

        //if ((envelope.UnsignedHeader.Frame & 1) == 0) {
        //    digest = CombineDigests(step, digest);
        //    }

        foreach (var step in proof) {
            digest = CombineDigests(step, digest);
            }

        digest.AssertEqual(apex, NYI.Throw);

        return true;
        }


    EarlSignature GetSignature(EarlEnvelope envelope, string keyIdentifier = null) {
        var signatures = envelope.Trailer.ApexSignatures;
        signatures.AssertNotNull(NYI.Throw);

        foreach (var signature in signatures) {
            if (keyIdentifier == null | signature.KeyIdentifier == keyIdentifier) {
                return signature;
                }
            }

        return null;

        }


    /// <summary>Return a complete signature for the frame <paramref name="leafFrame"/></summary>
    /// <param name="leafFrame">The frame to return the signature for.</param>
    /// <param name="apexFrame">The frame containing the signed apex.</param>
    /// <param name="keyIdentifier">Identifier of the key to return the 
    /// signature for.</param>
    /// <returns></returns>
    /// <exception cref="NYI"></exception>
    public EarlSignature GetFrameSignature(VDareEntryIndex leafFrame, 
                VDareEntryIndex apexFrame,
                string keyIdentifier = null) {

        var treeSignature = GetSignature (apexFrame.EarlEnvelope, keyIdentifier);


        (apexFrame.Frame >= leafFrame.Frame).AssertTrue(CannotExtractSignature.Throw);

        List<byte[]> proof = [];



        long signatureIndex = apexFrame.Frame;
        long frameIndex = leafFrame.Frame;
        //Console.WriteLine($"Get frame signature for {frameIndex} from {signatureIndex}");

        long mask = 1;
        var leftBound = frameIndex;

        var right = apexFrame.EarlEnvelope.Trailer.FrameDigest;
        var left = leafFrame.EarlEnvelope.Trailer.FrameDigest;


        var rightProof = apexFrame.EarlEnvelope.Trailer.ProofTree;
        var leftProof = leafFrame.EarlEnvelope.Trailer.ProofTree;

        var rightPrior = 0;
        var leftPrior = 0;



        //var path = signatureIndex;

        while (signatureIndex > frameIndex) {
            var signatureSet = (signatureIndex & mask) > 0;
            var frameSet = (frameIndex & mask) > 0;
            leftBound |= mask;

            //Console.WriteLine($"  Mask {mask:b4} Bound {leftBound:b4} F{frameIndex:b4} S{signatureIndex:b4}  Frame {signatureSet} Tree {frameSet}");
            var rright = frameIndex | leftBound;

            if (rright >= signatureIndex) {
                proof.Add(right);
                rightPrior++;
                }
            else {
                //path |= mask;
                if (frameSet) {
                    var prior = leftProof[leftPrior++];
                    proof.Add(prior);
                    var combine = CombineDigests(prior, left);

                    //Console.WriteLine($"    Frame Combine {prior.ToStringBase16(length: 4)} {left.ToStringBase16(length: 4)} -> {combine.ToStringBase16(length: 4)}");

                    left = combine;
                    }
                else {

                    //Console.WriteLine($"    Get right {rright}");
                    var index = ReadAt(rright);
                    var trail = index.EarlEnvelope.Trailer;

                    //var fright = index.EarlEnvelope.Trailer.Hint;
                    var fright = ComputeSubTree(trail.FrameDigest, trail.ProofTree, index.Frame, mask);

                    proof.Add(fright);
                    var combine = CombineDigests(left, fright);
                    //Console.WriteLine($"    Frame Combine {left.ToStringBase16(length: 4)} {fright.ToStringBase16(length: 4)} -> {combine.ToStringBase16(length: 4)}");

                    left = combine;
                    }


                if (signatureSet) {
                    var prior = rightProof[rightPrior++];
                    var combine = CombineDigests(prior, right);

                    //Console.WriteLine($"    Tree Combine {prior.ToStringBase16(length: 4)} {right.ToStringBase16(length: 4)} -> {combine.ToStringBase16(length: 4)}");

                    right = combine;
                    }
                }
            


            // update the indices.
            signatureIndex &= ~mask;
            frameIndex &= ~mask;
            mask <<= 1;
            }

        // The trees have merged, just return the result.
        for (; rightPrior < rightProof.Count; rightPrior++) {
            proof.Add(rightProof[rightPrior]);
            }



        var result = new EarlSignature() {
            Alg = treeSignature.Alg,
            KeyIdentifier = treeSignature.KeyIdentifier,
            Value = treeSignature.Value,

            // only valid for a partial signature
            Frame = leafFrame.Frame,
            Signer = apexFrame.Frame,
            Proof = proof,
            DigestAlgorithm = DigestId.ToJoseID()
            };

        return result;
        }

    /// <summary>Compute a sub tree for the frame <paramref name="frame"/> up to the 
    /// enclosure node <paramref name="maskMax"/>.</summary>
    /// <param name="frameDigest">Frame digest of the frame.</param>
    /// <param name="proof">The proof tree for the frame.</param>
    /// <param name="frame">The frame number.</param>
    /// <param name="maskMax">Maximum mask value to compute the tree up to.</param>
    /// <returns>The computed apex.</returns>
    public  byte[] ComputeSubTree(byte[] frameDigest, List<byte[]> proof, long frame, long maskMax) {

        var result = frameDigest;

        long mask = 1;
        var prior = 0;

        //Console.WriteLine($"    Sub Tree {result.ToStringBase16(length: 4)} ");
        while (maskMax > mask) {
            var bit = (frame & mask) > 0;

            if (bit) {
                //Console.Write($"      Proof{proof[prior].ToStringBase16(length: 4)} ");
                result = Digest.CombineDigests(proof[prior++], result);
                //Console.WriteLine($"    -> {result.ToStringBase16(length: 4)} ");
                }

            mask <<= 1;
            }

        return result;
        }


    /// <summary>
    /// Get the frame position.
    /// </summary>
    /// <param name="frame">The frame index</param>
    /// <returns>The frame position.</returns>
    public long GetFramePosition(long frame) {

        var Found = FrameIndexToEntry.TryGetValue(frame, out var entry);


        if (!Found) {

            }

        return entry?.Start ?? 0;

        }

    /// <summary>
    /// Returns the start position of the prior frame in the tree.
    /// </summary>
    /// <param name="frameIndex">The First Index</param>
    /// <returns>The position of the frame.</returns>
    public long PreviousFramePosition(long frameIndex) {
        var previous = PreviousFrame(frameIndex);

        //Console.WriteLine($"  previous {FrameIndex} = {previous}");

        return GetFramePosition(previous);
        }


    /// <summary>
    /// Returns the index of the prior frame in the tree.
    /// </summary>
    /// <param name="frame">The frame index</param>
    /// <returns>The preceding frame index.</returns>
    public static long PreviousFrame(long frame) {
        long x2 = frame + 1;
        long d = 1;

        while (x2 > 0) {
            if ((x2 & 1) == 1) {
                return x2 == 1 ? (d / 2) - 1 : frame - d;
                }
            d *= 2;
            x2 /= 2;
            }
        return 0;
        }



    /// <summary>Read the initial sequence record.</summary>
    protected virtual void ReadInitial() {
        BeginReadInitial();

        if (!Stream.EOF) {
            Stream.SeekEnd();
            IndexLast = Stream.ReadIndexPrevious();
            }
        else {
            IndexLast = IndexFirst;
            }

        NextFrame = IndexLast.Frame + 1;

        Stream.Position = StartEntries;
        Stream.NextFrame = StartEntries;

        if (FrameFirst?.UnsignedHeader?.DigestAlgorithm is not null) {
            DigestId = FrameFirst.UnsignedHeader.DigestAlgorithm.ToCryptoAlgorithmID();
            Digest = DigestId.CreateDigest();
            }
        }




    /// <summary>Read type identifier and first frame.</summary>
    protected void BeginReadInitial() {
        // read the type identifier
        //var version = Stream.ReadTypeIdentifier();
        //(version == DareConstants.TypeIdentifierDareSequenceL).AssertTrue(NYI.Throw);

        // read the first record
        IndexFirst = Stream.ReadFrameNext();
        StartEntries = Stream.Position;


        // Set the crypto policy from first frame.


        }


    /// <summary>Fill the index immediately after opening the file.</summary>
    protected virtual void FillIndex() {


        


        }





    #endregion

    #region -- File handling method


    /// <summary>Close the underlying file stream, is used to save file stream 
    /// handles.</summary>
    public void CloseStream() {

        Stream.CloseStream();
        }

    #endregion

    #region -- Append entry methods

    /// <summary>Append the envelope <paramref name="entry"/> to the sequence.</summary>
    /// <param name="entry">The entry to append.</param>
    /// <returns>Index of the entry that was added.</returns>
    public VDareEntryIndex Append(
                EarlEnvelope entry) => Stream.Append(entry, NextFrame++);

    /// <summary>Serialize the object <paramref name="obj"/> as an object of type 
    /// <typeparamref name="T"/> using encoding <paramref name="dataEncoding"/>
    /// and append it to the sequece with content metadata <paramref name="contentMeta"/>.</summary>
    /// <typeparam name="T">The type of the data to add the object as.</typeparam>
    /// <param name="obj">The object to add.</param>
    /// <param name="contentMeta">Content metadata.</param>
    /// <param name="index">If true, index the entry.</param>
    /// <param name="dataEncoding">The data encoding for the object.</param>
    /// <returns>The entry index for the added envelope.</returns>
    public VDareEntryIndex<T> Append<T>(
                T? obj,
                ContentMeta contentMeta = null,
                bool index = false,
                DataEncoding dataEncoding = DataEncoding.Default) where T : JsonObject {

        dataEncoding.Default(DataEncoding);
        var bytes = obj == null ? [] : obj.GetBytes(dataEncoding: dataEncoding);

        var append = AppendInner(bytes, contentMeta, index);
        return new VDareEntryIndex<T>(append.Item1, append.Item2, append.Item3,
                append.Item4, bytes.LongLength) { 
            JsonObject = obj
            };
        }


    private (long, long, long, long) AppendInner(
            byte[] entry,
            ContentMeta contentMeta = null,
            bool index = false) {

        var result = AppendStart(entry.LongLength, contentMeta, index);
        AppendPayload(entry, 0, entry.Length);
        AppendEnd();

        return result;
        }

    /// <summary>Begin appending an envelope.</summary>
    /// <param name="payloadLength">The length of the payload section.</param>
    /// <param name="contentMeta">The content metadata.</param>
    /// <param name="index">If true, index the entry.</param>
    /// <returns>The frame number, position of first byte of the frame, total length, position of 
    /// the first byte of the content.</returns>
    public virtual (long, long, long, long) AppendStart(
            long payloadLength,
            ContentMeta contentMeta = null,
            bool index = false) {

        var unprotected = new Unprotected() {
            Frame = NextFrame++
            };

        return Stream.AppendEntryStartInner(payloadLength, unprotected, contentMeta, 0);

        //return new EarlEntryIndex<T> (frame, start, length, payloadStart, payloadLength);
        }

    /// <summary>Append the payload after beginning a frame with <see cref="AppendStart"/>.</summary>
    /// <param name="payload">The data to append.</param>
    /// <param name="offset">Offset within the data.</param>
    /// <param name="length">Number of bytes to append.</param>
    public virtual void AppendPayload(
                byte[] payload, int offset, int length) => Stream.AppendEntryPayload(payload, offset, length);

    /// <summary>Close an entry.</summary>
    public virtual void AppendEnd() => Stream.AppendEntryEnd([]);

    #endregion
    #region -- Read Methods

    /// <summary>Erase the entry<paramref name="index"/> rendering the contents 
    /// irretrievable.</summary>
    /// <param name="index">The entry to erase.</param>
    public void Erase(VDareEntryIndex index) {
        index.EarlEnvelope.Erase();
        }

    /// <summary>Read the payload of the frame <paramref name="index"/> and return as
    /// a byte array.</summary>
    /// <param name="index">The frame to read.</param>
    /// <param name="checkDigest">If true, check the digest of the payload as it is read.</param>
    /// <param name="keyLocate">Key location instance to be used to obtain
    /// decryption keys.</param>
    /// <returns>The plaintext payload bytes.</returns>
    public byte[] ReadPayload(
                VDareEntryIndex index,
                bool checkDigest = false, IKeyLocate keyLocate = null) {

        var envelope = index.EarlEnvelope;

        HashAlgorithm? digest = null;
        if (checkDigest && envelope.UnsignedHeader?.DigestAlgorithm is not null) {
            var digestId = envelope.UnsignedHeader.DigestAlgorithm.ToCryptoAlgorithmID();
            digest = digestId.CreateDigest();
            }

        if (envelope.Payload is not null) {
            return envelope.Payload;
            }


        var position = Stream.Position;

        Stream.Position = index.PayloadStart;

        using var streamOut = new MemoryStream();


        if (envelope.UnsignedHeader?.EncryptionAlgorithm is not null) {
            var unsigned = envelope.UnsignedHeader;
            if (envelope.UnsignedHeader.ExchangePosition is not null) {
                var exchange = ReadAt(envelope.UnsignedHeader.ExchangePosition??0);
                unsigned = exchange.EarlEnvelope.UnsignedHeader;
                }


            var unwrapper = unsigned.GetUnwrapper(keyLocate ?? KeyLocate, envelope.UnsignedHeader.Salt);

            Stream.ReadBlock(streamOut, unwrapper, (int)index.PayloadLength, digest);
            }
        else {
            Stream.ReadBlock(streamOut, null, (int)index.PayloadLength, digest);
            }

        if (checkDigest) {
            index.PayloadDigest = digest?.Hash;
            var assertedHash = envelope.Trailer?.PayloadDigest ?? envelope.UnsignedHeader.PayloadDigest;

            if (assertedHash is not null) {
                Assert.AssertEqual(assertedHash, index.PayloadDigest, NYI.Throw);
                }
            }

        Stream.Position = position;
        return streamOut.ToArray();
        }






    /// <summary>Read the next entry in the sequence.</summary>
    /// <returns></returns>
    public VDareEntryIndex? ReadNext() {

        if (!EndToEntry.TryGetValue(Stream.NextFrame, out _)) {
            }

        if (StartToEntry.TryGetValue(Stream.NextFrame, out var entry)) {
            //Console.WriteLine($"  cached");
            Stream.NextFrame = entry.Start + entry.Length;
            return entry;
            }
        return Stream.ReadFrameNext();
        }

    /// <summary>Read the next entry in the sequence.</summary>
    /// <returns></returns>
    public VDareEntryIndex? ReadPrevious(VDareEntryIndex entry) {
        return ReadPositionPrevious(entry.Start);
        }


    /// <summary>Read the next entry in the sequence.</summary>
    /// <returns></returns>
    public VDareEntryIndex? ReadPosition(long position) {
        //Stream.Position = position;

        Stream.NextFrame = position;
        return ReadNext();
        }

    /// <summary>Read the next entry in the sequence.</summary>
    /// <returns></returns>
    public VDareEntryIndex? ReadPositionPrevious(long position) {
        if (EndToEntry.TryGetValue(position, out var entry)) {
            //Console.WriteLine($"  cached");
            return entry;
            }

        Stream.NextFrame = position;
        return Stream.ReadFramePrev();
        }


    /// <summary>Read the frame at frame number <paramref name="frame"/>.</summary>
    /// <param name="frame">Number of the frame to be read.</param>
    /// <returns>The frame index.</returns>
    public VDareEntryIndex? ReadAt(long frame) {
        //Console.WriteLine($"Read at {index}");

        if (FrameIndexToEntry.TryGetValue(frame, out var entry)) {
            //Console.WriteLine($"  cached");
            return entry;
            }
        if (frame >= NextFrame) {
            return null;
            }



        // need to work entry.EarlEnvelope.UnsignedHeader.TreePosition.
        entry = IndexLast;
        while (entry.Frame > frame) {
            var prev = PreviousFrame(entry.Frame);
            //Console.WriteLine($"  prev {prev}");


            if (frame > prev) {
                entry = ReadPrevious(entry);
                }
            else {
                entry = ReadPosition(entry.EarlEnvelope.UnsignedHeader.TreePosition ?? 0);
                }
            //Console.WriteLine($"  entry {entry.Frame}");
            }

        return entry;


        }

    /// <summary>Return the payload data for the entry described by <paramref name="index"/>
    /// parsing it as data of type <typeparamref name="T"/></summary>
    /// <typeparam name="T">The type to parse the data as.</typeparam>
    /// <param name="index">The index describing the entry position.</param>
    /// <returns>The parse result.</returns>
    public T GetValue<T>(VDareEntryIndex index) where T : JsonObject{
        // check content meta is this a 

        var bytes = Stream.GetPayload(index);

        //var asChar = bytes.ToUTF8();

        var result = JsonObject.StreamParseTag<T>(bytes, true);
        return result;
        }




    #endregion


    #region -- Indexed retrieval



    //public EarlEntryIndex? IndexNext(
    //                EarlEntryIndex index,
    //                bool forward=true) {

    //    return null;
    //    }

    //public EarlEntryIndex? IndexPrevious() {

    //    return null;
    //    }

    #endregion




    #region -- Enumerators

    /// <summary>Return an enumerator over the sequence in the forward direction.</summary>
    /// <returns>The enumerator.</returns>
    public virtual IEnumerable<VDareEntryIndex> EntriesForward() => new VEntryEnumerator(this);

    /// <summary>Return an enumerator over the sequence in the reverse direction.</summary>
    /// <returns>The enumerator.</returns>
    public virtual IEnumerable<VDareEntryIndex> EntriesReverse() => new VEntryEnumerator(this, false);

    #endregion
    }


/// <summary>Typed sequence.</summary>
/// <typeparam name="T"></typeparam>
public class VDareSequence<T> : VDareSequence where T : JsonObject {


    /// <summary>Index record of the first entry in the sequence.</summary>
    public override VDareEntryIndex? IndexFirst => IndexFirstT;

    /// <summary>Index record of the first entry in the sequence.</summary>
    public VDareEntryIndex<T>? IndexFirstT { get; protected set; }


    /// <summary>Index record of the last entry in the sequence.</summary>
    public override VDareEntryIndex? IndexLast => IndexLastT;


    /// <summary>Index record of the first entry in the sequence.</summary>
    public VDareEntryIndex<T>? IndexLastT { get; protected set; }


    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="stream">The stream for reads and appends.</param>
    /// <param name="dataEncoding">The data encoding for control blocks.</param>
    protected VDareSequence(
                VDareStream stream,
            DataEncoding dataEncoding = DataEncoding.JSON) : base (stream, dataEncoding) {

        }

    /// <inheritdoc/>
    public override VDareEntryIndex Intern(
                long start,
                long length,
                long payloadStart,
                long payloadLength,
                Unprotected unprotected,
                ContentMeta contentMeta,
                Unprotected trailer,
                byte[]? payload = null
                ) {

        var envelope = new EarlEnvelope(unprotected, contentMeta, trailer, payload);

        var entry = new VDareEntryIndex<T>(unprotected.Frame ?? -1,
                    start, length, payloadStart, payloadLength) {
            EarlEnvelope = envelope,
            Id = contentMeta?.UniqueId
            };


        var previous = PreviousFrame(entry.Frame);
        Console.WriteLine($"Entry {entry.Frame}  Start {entry.Start}   Previous {previous} Tree {entry.EarlEnvelope.UnsignedHeader.TreePosition}");

        FrameIndexToEntry.AddSafe(entry.Frame, entry);
        StartToEntry.AddSafe(entry.Start, entry);
        EndToEntry.AddSafe(entry.Start + entry.Length, entry);

        return entry;
        }


    /// <summary>Read the initial sequence record.</summary>
    protected override void ReadInitial() {
        BeginReadInitial();

        if (!Stream.EOF) {
            IndexFirstT = Stream.ReadIndexNext<T>();
            }
        if (!Stream.EOF) {
            Stream.SeekEnd();
            IndexLastT = Stream.ReadIndexPrevious<T>();
            }
        else {
            IndexLastT = IndexFirstT;
            }

        Stream.Position = StartEntries;
        }


    //protected void FillIndex() {
    //    BeginReadInitial();


    //    }


    }