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
using System.Runtime.InteropServices;

namespace Goedel.Cryptography.Dare;




/// <summary>Sequence access support.</summary>
public  class VDareSequence : VDareWriter {

    long UnreadStart { get; set; } = 0;

    long UnreadEnd { get; set; } = long.MaxValue;




    public Dictionary<long, VDareEntryIndex> FrameIndexToEntry { get; } = new();
    public Dictionary<long, VDareEntryIndex> StartToEntry { get; } = new();

    public Dictionary<long, VDareEntryIndex> EndToEntry { get; } = new();
    /// <summary>Index record of the first entry in the sequence.</summary>
    public virtual VDareEntryIndex? IndexFirst { get; private set; }


    /// <summary>Index record of the last entry in the sequence.</summary>
    public virtual VDareEntryIndex? IndexLast{ get; private set; }

    /// <summary>The first frame in the sequence.</summary>
    public EarlEnvelope FrameFirst { get; private set; }

    /// <summary>The first byte of the sequence entries (after the first frame).</summary>
    public long StartEntries {get; private set; }

    /// <summary>The last frame in the sequence.</summary>
    public EarlEnvelope FrameLast => IndexLast.EarlEnvelope;

    /// <summary>The underlying stream.</summary>
    public VDareStream Stream { get; }

    /// <summary>The file name bound to the underlying stream.</summary>
    public string Filename => Stream.Filename;

    /// <summary>Position of the next frame.</summary>
    public long NextFrame { get; set; } = 0;

    /// <summary>The data encoding for the frame mestadata.</summary>
    public DataEncoding DataEncoding { get; set; }

    /// <inheritdoc/>
    protected override void Disposing() {
        Stream.Dispose();
        base.Disposing();
        }


    public CryptoParameters CryptoParameters { get; set; }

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
    /// <returns>The <see cref="VDareSequence"/> instance.</returns>
    public static VDareSequence Create(
                string fileName,
                CryptoParameters cryptoParameters = null,
                ContentMeta contentMeta = null,
                EarlSequenceIndexType typeIdentifier = EarlSequenceIndexType.None) {


        var stream = VDareStream.Create(fileName, DareConstants.TypeIdentifierDareSequence) ;
        var result = new VDareSequence(stream);

        //stream.InternDelegate = result.Intern;

        result.CryptoParameters = cryptoParameters;
        result.WriteInitial(cryptoParameters, contentMeta);


        return result;
        }

    /// <summary>Open an existing sequene in file <paramref name="fileName"/></summary>
    /// <param name="fileName">The file type.</param>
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


    public VDareEntryIndex Intern(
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

    //protected void Intern(VDareEntryIndex entry) {

    //    var previous = PreviousFrame(entry.Frame);
    //    Console.WriteLine($"Entry {entry.Frame}  Start {entry.Start}   Previous {previous} Tree {entry.EarlEnvelope.UnsignedHeader.TreePosition}");


    //    FrameIndexToEntry.AddSafe(entry.Frame, entry);
    //    StartToEntry.AddSafe(entry.Start, entry);
    //    }


    /// <summary>Write the initial sequence record.</summary>
    protected virtual void WriteInitial(
                CryptoParameters cryptoParameters=null,
                ContentMeta contentMeta=null) {

        IndexFirst = Append(Array.Empty<byte>(), cryptoParameters, contentMeta, true);
        FrameFirst = IndexFirst.EarlEnvelope;

        }

    /// <summary>Rotate the encryption keys</summary>
    public void RotateEncryption() {
        }


    /// <summary>Append the entry data <paramref name="entry"/> to the sequence
    /// with content metadata <paramref name="contentMeta"/>.</summary>
    /// <param name="entry">The payload to add.</param>
    /// <param name="contentMeta">Content metadata.</param>
    /// <param name="index">If true, index the entry.</param>
    /// <returns>The entry index for the added envelope.</returns>
    public VDareEntryIndex Append(
                byte[] entry,
                CryptoParameters cryptoParameters = null,
                ContentMeta contentMeta = null,
                bool index = false,
                bool batchEncrypt = true, 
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
            batchEncrypt: batchEncrypt, signMode: signMode);

        var payload = GetPayload(entry);

        if (Digest is not null) {
            PayloadDigest = Digest?.ComputeHash(payload);
            Manifest = GetManifest(DigestId, MetadataDigest, PayloadDigest, Malt);
            }

        Console.WriteLine ($"Frames {NextFrame} Apex {Apex()}");    

        // Compute the trees here
        if (SignMode == SignMode.Partial | SignMode == SignMode.FramePartial) {
            MakePartial();
            if (IsApex()) {
                MakeHints();
                }
            }
        else if (SignMode == SignMode.Tree | SignMode == SignMode.FrameTree) {
            MakePartial();
            MakeHints();
            Trailer.ApexSignatures = [];
            foreach (var key in Signers.IfEnumerable()) {
                var signer = new EarlSignature(key, Manifest);
                Trailer.ApexSignatures.Add(signer);
                }
            }

        MakeTrailer();

        var frame = new EarlEnvelope(Unprotected, contentMeta, Trailer, payload);

        IndexLast = Stream.Append(Unprotected, contentMeta, payload, Trailer);
        IndexLast.EarlEnvelope = frame;

        return IndexLast;
        }

    void MakePartial() {
        var digest = Digest?.ComputeHash(Manifest);




        Unprotected.PartialTree = [];
        if (NextFrame == 0) {
            
            
            }


        }

    long Apex() {
        var count = NextFrame;
        var mask = 1;


        while (true) {
            if (count == mask) { 
                return count; 
                }
            count &= ~mask;
            mask <<= 1;
            }
        }


    bool IsApex() {
        var count = NextFrame;
        while (count > 0) {
            if ((count & 1) == 1) {
                return false;
                }

            count >>= 1;
            }

        return true;

        }
    void MakeHints() {

        Unprotected.HintTree = [];
        }


    byte[] CombineDigests(byte[] first, byte[] second) {
        Digest.CanReuseTransform.AssertTrue(NYI.Throw);

        Digest.Initialize();
        Digest.TransformBlock(first, 0, first.Length, first, 0);
        Digest.TransformFinalBlock(second, 0, second.Length);
        return Digest.Hash;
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


    public void Erase(VDareEntryIndex index) {

        index.EarlEnvelope.Erase();
        }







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



    public VDareEntryIndex? ReadAt(long index) {
        //Console.WriteLine($"Read at {index}");

        if (FrameIndexToEntry.TryGetValue(index, out var entry)) {
            //Console.WriteLine($"  cached");
            return entry;
            }
        if (index >= NextFrame) {
            return null;
            }



        // need to work entry.EarlEnvelope.UnsignedHeader.TreePosition.
        entry = IndexLast;
        while (entry.Frame > index) {
            var prev = PreviousFrame(entry.Frame);
            //Console.WriteLine($"  prev {prev}");


            if (index > prev) {
                entry = ReadPrevious(entry);
                }
            else {
                entry = ReadPosition(entry.EarlEnvelope.UnsignedHeader.TreePosition ?? 0);
                }
            //Console.WriteLine($"  entry {entry.Frame}");

            }

        return entry;


        }



    //public EarlEnvelope? ReadPrevious() {

    //    return null;
    //    }

    //public EarlEnvelope Read(EarlEntryIndex index) {

    //    return null;
    //    }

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


    public VDareEntryIndex Intern(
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