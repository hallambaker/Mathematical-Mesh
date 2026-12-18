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

using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;

using Goedel.Cryptography;

using Goedel.Cryptography.Core;
using Goedel.Cryptography.Dare;

using Goedel.Protocol;
using Goedel.Test;

using Xunit;

using static System.Runtime.InteropServices.JavaScript.JSType;


#pragma warning disable xUnit1026
#pragma warning disable IDE0060
#pragma warning disable IDE0130


namespace Goedel.XUnit;







public class TestVarintSerialization : UnitTestSet {

    //public TestEnvironmentBase TestEnvironment => testEnvironment ??
    //        GetTestEnvironment().CacheValue(out testEnvironment);
    //TestEnvironmentBase testEnvironment;

    //public virtual TestEnvironmentBase GetTestEnvironment() =>
    //        new TestEnvironmentCommon(this);



    /// <summary>Constructor method</summary>
    /// <returns>Returns a new instance of the class.</returns>
    public static TestVarintSerialization Test() => new();

    static TestVarintSerialization() {
        TestSchema._Initialized.TestTrue();
        }



    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(1024)]
    [InlineData(8096)]
    [InlineData(4000)]
    public void TestCoreEncodeDecode(int size) {
        SeedSuffix = $"{size}";

        var plaintext = Seed.GetTestBytes(size, "This is a test");

        var salt = Seed.GetTestBytes(16, "salt");


        var handler = new GcmHandlerBase();

        var ciphertext = new byte[handler.CiphertextLength(size)];
        var recovered = new byte[size];

        var kdf = Seed.GetTestBytes(32, "kdf");

        handler.EncodeChunk(kdf, plaintext, ciphertext);
        handler.DecodeChunk(kdf, ciphertext, recovered);

        recovered.TestEqual(plaintext);
        }





    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4096)]
    [InlineData(4097)]
    [InlineData(8192)]
    [InlineData(8193)]
    public void TestGcmSingle(int size, bool siv=false) {
        SeedSuffix = $"{size}_{siv}";

        var plaintext = Seed.GetTestBytes(size, "This is a test");
        var salt = Seed.GetTestBytes(16, "This is another");


        using var encoder = new GcmWrapper();
        var ciphertext = encoder.Encode (plaintext);

        using var decoder = new GcmUnwrapper(encoder.Key, encoder.Salt);
        var recovered = decoder.Decode (ciphertext);

        recovered.TestEqual(plaintext);

        }






    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4096)]
    [InlineData(4097)]
    [InlineData(8192)]
    [InlineData(8193)]
    public void TestGcmChunked(int size, bool siv = false) {
        SeedSuffix = $"{size}_{siv}";


        var plaintext = Seed.GetTestBytes(size, "This is a test");
        var salt = Seed.GetTestBytes(16, "This is another");

        using var encoder = new GcmWrapperChunked();
        var ciphertext = ((IChunk)encoder).Transform(plaintext);

        // check the length prediction is correct
        (ciphertext.Length == encoder.CiphertextLengthChunked(plaintext.Length)).TestTrue();


        using var decoder = new GcmUnwrapperChunked(encoder.Key, encoder.Salt);
        var recovered = ((IChunk)decoder).Transform(ciphertext);

        // check the length prediction is correct
        (recovered.Length == decoder.PlaintextLengthChunked(ciphertext.Length)).TestTrue();

        // check for equality.
        recovered.TestEqual(plaintext);

        }







    #region -- Envelope Testing

    [Theory]
    [InlineData(false, false, 100)]
    public void TestEnvelope(
            bool sign = false,
            bool encrypt = false,
            int size = 100) {

        Seed = DeterministicSeed.Auto();

        var cryptoParameters = new CryptoParametersTest(sign, encrypt);

        var filename = Seed.GetFilename("JBCD.dare");
        var data = Seed.GetTestBytes(size, "This is a test");


        // Write file 
        VDareEnvelopeWriter.Write(filename, data, cryptoParameters);

        // Read file back
        var envelope = VDareEnvelopeReader.Read(filename, cryptoParameters);

        // check for equality.
        data.TestEqual(envelope.Payload);
        }

    #endregion
    #region -- Sequence

    [Theory]
    [InlineData(EncryptMode.None, SignMode.None, 100, 1, false, 1)]
    public void TestSequence(
            EncryptMode encryptMode = EncryptMode.None,
            SignMode signMode= SignMode.None,
            int size = 100,
            int count = 1,
            bool variable = false,
            int batch = 1) {

        Seed = DeterministicSeed.Auto();
        var filename = Seed.GetFilename("TestSequence.darl");
        List<byte[]> dataList = [];

        var cryptoParameters = new CryptoParametersTest(
            signMode != SignMode.None, encryptMode != EncryptMode.None);


        // create the sequence
        using var sequence = VDareSequence.Create(filename, cryptoParameters,
            encryptMode: encryptMode, signMode: signMode);

        for (var ii = 0; ii < batch; ii++) {
            for (var i = 0; i < count; i++) {
                var frameSign = signMode switch {
                    SignMode.Tree => i == count -1 ? SignMode.Tree : SignMode.Partial,
                    SignMode.FrameTree => i == count - 1 ? SignMode.FrameTree : SignMode.FramePartial,
                    _ => signMode
                    };
                var frameEncrypt = encryptMode switch {
                    EncryptMode.Multiple => i == 0 ? EncryptMode.Rotate : EncryptMode.Multiple,
                    _ => encryptMode
                    };
                Append(sequence, dataList, size, variable, frameEncrypt, frameSign);
                }
            }

        //VerifyRandom(sequence, dataList, cryptoParameters.RecipientKeys, Seed.GetInt32(Int32.MaxValue)).TestTrue();
        //Verify(sequence, dataList, cryptoParameters.RecipientKeys).TestTrue();




        //if (encrypt) {
        //    VerifyEncrypted(sequence, dataList, cryptoParameters.RecipientKeys).TestTrue();
        //    }

        if (signMode != SignMode.None) {
            VerifySigned(sequence, dataList, cryptoParameters.RecipientKeys).TestTrue();
            }

        }

    static bool Verify(VDareSequence sequence1, List<byte[]> dataList, IKeyLocate keyLocate) {
        var filename = sequence1.Filename;
        sequence1.CloseStream(); // close the stream so we can reopen for read.

        using var sequence = VDareSequence.Open(filename, keyLocate);
        foreach (var data in dataList) {
            var index = sequence.ReadNext();


            var payload = sequence.ReadPayload(index, true);


            data.TestEqual(payload);
            }

        return true;
        }


    static bool VerifyRandom(VDareSequence sequence1, List<byte[]> dataList, IKeyLocate keyLocate,
                    int seed) {
        var filename = sequence1.Filename;
        sequence1.CloseStream(); // close the stream so we can reopen for read.

        var dataArray = dataList.ToArray();

        // Generate the random permutation.
        var random = new Random(seed);
        var permute = new int[dataArray.Length-1];
        for (var i = 1; i < dataArray.Length; i++) {
            permute[i-1] = i;
            }
        random.Shuffle(permute);

        for (var i = 0; i < permute.Length; i++) {
            var p = permute[i];

            using var sequence = VDareSequence.Open(filename, keyLocate);
            Console.WriteLine($"Randomly check {p}");


            var frame = sequence.ReadAt(p);

            sequence1.FrameIndexToEntry.TryGetValue(p, out var comp);

            comp.Frame.TestEqual(frame.Frame);
            comp.Length.TestEqual(frame.Length);
            comp.Start.TestEqual(frame.Start);
            comp.PayloadLength.TestEqual(frame.PayloadLength);
            comp.PayloadStart.TestEqual(frame.PayloadStart);

            //var 

            //var index = sequence.ReadNext();


            //var payload = sequence.ReadPayload(index, true);


            //data.TestEqual(payload);
            }

        return true;
        }


    static bool VerifyEncrypted(VDareSequence sequence1, List<byte[]> dataList, IKeyLocate keyLocate) {
        var filename = sequence1.Filename;
        sequence1.CloseStream(); // close the stream so we can reopen for read.

        Console.WriteLine($"***** Encrypted");
        var empty = new KeyCollectionCore();

        using var sequence = VDareSequence.Open(filename, keyLocate);
        foreach (var data in dataList) {
            var x = sequence.Stream.Position;


            var index = sequence.ReadNext();
            var payload = sequence.ReadPayload(index, true);

            var exception1 = Xunit.Assert.Throws<NoAvailableDecryptionKey> (
                () =>sequence.ReadPayload(index, keyLocate:empty));

            sequence.Erase(index);
            var exception2 = Xunit.Assert.Throws<ItemErased>(
                () => sequence.ReadPayload(index, keyLocate: keyLocate));
            }

        return true;
        }


    static bool VerifySigned(VDareSequence sequence1, List<byte[]> dataList, IKeyLocate keyLocate) {
        var filename = sequence1.Filename;
        sequence1.CloseStream(); // close the stream so we can reopen for read.


        //var empty = new KeyCollectionCore();

        using var sequence = VDareSequence.Open(filename, keyLocate);
        foreach (var data in dataList) {
            var envelope = sequence.ReadNext();
            var payload = sequence.ReadPayload(envelope, true);

            data.TestEqual(payload);

            sequence1.CheckApexDigest(envelope.EarlEnvelope);

            if (envelope.EarlEnvelope.Trailer.ApexSignatures is not null) {
                CheckProofs(keyLocate, envelope, sequence);
                }



            if (envelope.EarlEnvelope.Trailer.Signatures is not null) {
                envelope.VerifySignatureBlock(keyLocate);
                }
            }

        return true;
        }


    //bool CheckLoadedSequence(VDareSequence sequence1) {
        
        
        
    //    }

    static bool CheckProofs(IKeyLocate keyLocate, VDareEntryIndex treeSignature, VDareSequence sequence) {

        for (var i = 0; i < treeSignature.Frame; i++) {
            var signed = sequence.ReadAt(i);

            var payload = sequence.ReadPayload(signed, true);

            var partialSignature = sequence.GetFrameSignature(signed, treeSignature);

            var apex = partialSignature.ExtractApex(signed.EarlEnvelope.Trailer.Manifest);

            var test = treeSignature.EarlEnvelope.Trailer.ApexDigest;
            //Console.WriteLine($"Tree  {test.ToStringBase16(length: 4)} Leaf  {apex.ToStringBase16(length: 4)}");

            apex.TestEqual(test);

            partialSignature.Verify(keyLocate, signed.EarlEnvelope.Trailer.Manifest);

            // here corrupt the path of the partial signature.
            }



        return true;

        }

    bool Append(VDareSequence sequence, List<byte[]> dataList, int size, bool variable,
            EncryptMode encryptMode = EncryptMode.None,
            SignMode signMode = SignMode.None) {

        var data = Seed.GetTestBytes(size, $"This is a test{sequence.NextFrame}");
        dataList.Add(data);
        sequence.Append(data, encryptMode: encryptMode, signMode: signMode);


        return true;
        }





    #endregion
    #region -- Archive

    [Theory]
    [InlineData(false, false, 100,0, false, SequenceIndexMode.None)]
    public void TestArchive(
            bool sign = false,
            bool encrypt = false,
            int size = 0,
            int count = 0,
            bool variable = false,
            SequenceIndexMode index = SequenceIndexMode.None) {

        Seed = DeterministicSeed.Auto();
        var filename = Seed.GetFilename("TestArchive.dara");

        var testDirectory = "..\\..\\CommonData\\Archive1";
        var targetArchive = "Unpacked";

        var directoryIndex = DirectoryIndex.ReadDirectory(testDirectory);
        directoryIndex.IsEqual(directoryIndex).TestTrue();

        // Create Archive
        using (var archive = VDareArchive.Create(filename)) {

            // Append directory
            archive.AppendDirectory(testDirectory);
            archive.AppendIndex();

            directoryIndex.IsEqual(archive.DirectoryIndex);

            }

        // Read back the index
        using (var archive = VDareArchive.OpenRead(filename)) {
            archive.ReadIndex();
            directoryIndex.IsEqual(archive.DirectoryIndex);
            }

        // Extract and verify files
        using (var archive = VDareArchive.OpenRead(filename)) {
            archive.Extract(targetArchive);
            var unpackedDirectoryIndex = DirectoryIndex.ReadDirectory(testDirectory);

            directoryIndex.IsEqual(archive.DirectoryIndex);
            directoryIndex.IsEqual(unpackedDirectoryIndex);

            }
        }

    #endregion
    #region -- Log

    [Theory]
    [InlineData(false, false, 100, 0, false, SequenceIndexMode.None)]
    public void TestLog(
        bool sign = false,
        bool encrypt = false,
        int size = 100,
        int count = 0,
        bool variable = false,
        SequenceIndexMode index = SequenceIndexMode.None) {

        Seed = DeterministicSeed.Auto();
        var filename = Seed.GetFilename("TestLog.darl");
        List<TestItem> dataList = [];

        // create the sequence
        using var sequence = VDareLog.Create<TestItem>(filename);
        Append(sequence, dataList, size, variable);
        Verify(sequence, dataList);

        Append(sequence, dataList, size, variable);
        Verify(sequence, dataList);

        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Verify(sequence, dataList);

        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Append(sequence, dataList, size, variable);
        Verify(sequence, dataList);
        }


    bool Append(VDareLog<TestItem> log, List<TestItem> dataList, int size, bool variable) {

        var data = Seed.GetTestBytes(size, "This is a test");
        var entry = new TestItem() {
            Created = DateTime.Now,
            Data = data
            };
        dataList.Add(entry);
        log.Add(entry);

        return true;
        }



    static bool Verify(VDareLog<TestItem> logIn, List<TestItem> dataList) {
        //Console.WriteLine();
        //Console.WriteLine();

        var filename = logIn.Filename;
        logIn.CloseStream(); // close the stream so we can reopen for read.

        using var log = VDareLog.Open<TestItem>(filename);
        foreach (var data in dataList) {
            var obj = log.ReadNextObject();

            data.Data.TestEqual(obj.Data);

            //data.TestEqual(envelope.Payload);
            }


        // check that we have read all the elements.

        return true;
        }


    #endregion
    #region -- Spool

    [Theory]
    [InlineData(false, false, 100, 0, false, SequenceIndexMode.None)]
    public void TestSpool(
            bool sign = false,
            bool encrypt = false,
            int size = 100,
            int count = 0,
            bool variable = false,
            SequenceIndexMode index = SequenceIndexMode.None) {

        Seed = DeterministicSeed.Auto();
        var filename = Seed.GetFilename("TestSpool.dars");
        Dictionary<string, MessageTest> dataDictionary = [];

        // create the sequence
        using var spool = VDareSpool.Create<MessageTest>(filename);

        var id1 = Append(spool, dataDictionary, size, variable);
        Verify(spool, dataDictionary);

        Update(spool, dataDictionary, [new(id1, SequenceEvent.Read)]);

        Verify(spool, dataDictionary);

        }



    string Append(VDareSpool<MessageTest> spool, Dictionary<string, MessageTest> dataDictionary,
                    int size, bool variable) {


        var data = Seed.GetTestBytes(size, "This is a test");
        var entry = new MessageTest() {
            UniqueId = Udf.Nonce(),
            Data = data,
            };
        dataDictionary.Add(entry.UniqueId, entry);
        spool.Add(entry);

        return entry.UniqueId;
        }

    static void Update(VDareSpool<MessageTest> spool,
                Dictionary<string, MessageTest> dataDictionary,
                List<EntryUpdate> updates) {

        foreach (var update in updates) {
            dataDictionary.TryGetValue(update.Id, out var entry).TestTrue();
            entry._State = update.Event.ToSequenceEvent();
            }
        spool.Update(updates);
        }

    static bool Verify(VDareSpool<MessageTest> spoolIn, Dictionary<string, MessageTest> dataDictionary) {
        //Console.WriteLine();
        //Console.WriteLine();

        var filename = spoolIn.Filename;
        spoolIn.CloseStream(); // close the stream so we can reopen for read.


        var matched = new Dictionary<string, MessageTest>();
        using var spool = VDareSpool.Open<MessageTest>(filename);

        var count = 0;
        foreach (var index in spool.EntriesReverse()) {
            var entry = spool.GetValue(index);
            if (entry != null) {
                if (!matched.TryGetValue(entry.UniqueId, out var match)) {
                    dataDictionary.TryGetValue(entry.UniqueId, out match).TestTrue();
                    (match._State == entry._State).TestTrue();
                    entry.Data.TestEqual(match.Data);
                    count++;
                    // check values are same
                    }
                }
            }

        // check we have the same number of elements
        dataDictionary.Count.TestEqual(count);

        return true;
        }



    #endregion
    #region -- Catalog

    [Theory]
    [InlineData(false, false, 100, 0, false, SequenceIndexMode.None)]
    public void TestCatalog(
            bool sign = false,
            bool encrypt = false,
            int size = 100,
            int count = 0,
            bool variable = false,
            SequenceIndexMode index = SequenceIndexMode.None) {

        Seed = DeterministicSeed.Auto();
        var filename = Seed.GetFilename("TestCatalog.dara");
        Dictionary<string, CatalogEntryTest> dataDictionary = [];

        // create the sequence
        using var catalog = VDareCatalog<CatalogEntryTest>.Create(filename);

        var id1 = Add(catalog, dataDictionary, size, variable);

        // This is failing on enumerating the catalog in reverse.
        Verify(catalog, dataDictionary);

        Update(catalog, dataDictionary, size, variable, id1);
        Verify(catalog, dataDictionary);

        CheckById(catalog, dataDictionary, id1).TestTrue() ;

        Delete(catalog, dataDictionary, id1);
        CheckById(catalog, dataDictionary, id1, false).TestFalse();

        Verify(catalog, dataDictionary);

        // Retrieve by ID


        // Retrieve by secondary ID

        var id2 = Add(catalog, dataDictionary, size, variable);
        var id3 = Add(catalog, dataDictionary, size, variable);
        var id4 = Add(catalog, dataDictionary, size, variable);
        var id5 = Add(catalog, dataDictionary, size, variable);

        CheckById(catalog, dataDictionary, id2).TestTrue();
        Verify(catalog, dataDictionary);

        Update(catalog, dataDictionary, size, variable, id2);
        Update(catalog, dataDictionary, size, variable, id3);
        Update(catalog, dataDictionary, size, variable, id4);
        Update(catalog, dataDictionary, size, variable, id5);
        Verify(catalog, dataDictionary);

        Delete(catalog, dataDictionary, id2);
        Verify(catalog, dataDictionary);


        Delete(catalog, dataDictionary, id4);
        Verify(catalog, dataDictionary);

        }


    string Add(VDareCatalog<CatalogEntryTest> catalog, Dictionary<string, CatalogEntryTest> dataDictionary,
        int size, bool variable, string id=null) {
        id ??= Udf.Nonce();
        var data = Seed.GetTestBytes(size, "This is a test");
        var entry = new CatalogEntryTest() {
            UniqueId = id,
            SecondaryIds = [Udf.Nonce()],
            Data = data
            };
        dataDictionary.Add(entry.UniqueId, entry);
        catalog.Add(entry);

        return entry.UniqueId;
        }

    string Update(VDareCatalog<CatalogEntryTest> catalog, Dictionary<string, CatalogEntryTest> dataDictionary,
            int size, bool variable, string id) {

        var data = Seed.GetTestBytes(size, "This is a test");
        // get value
        dataDictionary.TryGetValue(id, out var old).TestTrue();

        var entry = new CatalogEntryTest() {
            UniqueId = id,
            SecondaryIds = old.SecondaryIds,
            Data = data
            };
        dataDictionary.AddSafe(entry.UniqueId, entry);
        catalog.Update(entry);

        return entry.UniqueId;
        }


    static bool CheckById(
                VDareCatalog<CatalogEntryTest> catalog, 
                Dictionary<string, CatalogEntryTest> dataDictionary, 
                string id,
                bool present=true) {

        var inDictionary = dataDictionary.TryGetValue(id, out var dictionaryValue);

        // Check the appearances.
        (catalog.TryGetById(id, out var catalogValue) == inDictionary).TestTrue();
        //catalogValue.
        if (inDictionary) {
            dictionaryValue.ToBytes().TestEqual(catalogValue.ToBytes());

            // verify that we retrieve correctly 
            if (catalogValue.SecondaryIds != null) {
                foreach (var sid in catalogValue.SecondaryIds) {
                    catalog.TryGetBySecondaryId(sid, out catalogValue).TestTrue();
                    dictionaryValue.ToBytes().TestEqual(catalogValue.ToBytes());

                    }
                }
            }
        return inDictionary;
        }





    static bool Delete(VDareCatalog<CatalogEntryTest> catalog, Dictionary<string, CatalogEntryTest> dataDictionary, string id) {
        
        dataDictionary.Remove(id);
        catalog.Delete(id);

        return true;
        }

    static bool Verify(VDareCatalog<CatalogEntryTest> catalogIn, Dictionary<string, CatalogEntryTest> dataDictionary) {
        //Console.WriteLine();
        //Console.WriteLine();

        var filename = catalogIn.Filename;
        catalogIn.CloseStream(); // close the stream so we can reopen for read.


        var matched = new Dictionary<string, CatalogEntryTest>();
        using var catalog = VDareCatalog<CatalogEntryTest>.Open(filename);

        var count = 0;
        foreach (var index in catalog) {
            var entry = catalog.GetValue(index);
            if (entry != null) {
                if (!matched.TryGetValue(entry.UniqueId, out var match)) {
                    dataDictionary.TryGetValue(entry.UniqueId, out match).TestTrue();
                    entry.Data.TestEqual(match.Data);

                    count++;
                    // check values are same
                    }
                }
            }

        // check we have the same number of elements
        dataDictionary.Count.TestEqual(count);

        return true;
        }


    #endregion

    }
