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



using Goedel.Cryptography;
using Goedel.Cryptography.Algorithms;
using Goedel.Cryptography.Dare;

//using Test.Cryptography.Oauth;

//using Goedel.Cryptography.Nist;
//using Goedel.Debug;
//using Goedel.Cryptography.PQC;
//using Goedel.Mesh;
//using Goedel.Mesh.Test;
//using Goedel.Test;
//using Goedel.Test.Core;
using Goedel.Utilities;
using Goedel.XUnit;

using Microsoft.Extensions.Logging;

using System;
using System.Diagnostics;


namespace Scratchpad;


partial class Program {

    static public AssemblyLogger Logger { get; } = new AssemblyLogger();


    static void Main() {
        //Trace.Listeners.Add(new GoedelTraceListener());
        Console.Clear();
        Logger.LogInformation("Start test {time}", System.DateTime.Now);


        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.None, SignMode.Tree, 100, 10, false, 1);

        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.Multiple, SignMode.Tree, 100, 10, false, 1);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.Multiple, SignMode.Tree, 5000, 10, false, 1);




        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.None, SignMode.Tree,5000, 10, false, 1);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.Frame, SignMode.Tree, 100, 10, false, 1);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.Frame, SignMode.Tree, 5000, 10, false, 1);

        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(
            EncryptMode.None, SignMode.Tree, 100, 10, false, 1);



        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 10, false, 10);



        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 10, false);





        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 10, false);


        // Encrypt, no signature 
        //Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(false, true, 100);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);


        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);

        //Goedel.XUnit.TestDare.Test().EnvelopeEncrypted();

        Goedel.XUnit.TestVarintSerialization.Test().TestCoreEncodeDecode(40);
        Goedel.XUnit.TestVarintSerialization.Test().TestGcmSingle(40);

        Goedel.XUnit.TestVarintSerialization.Test().TestGcmChunked(40);
        Goedel.XUnit.TestVarintSerialization.Test().TestGcmChunked(5000);
        Goedel.XUnit.TestVarintSerialization.Test().TestGcmChunked(4096);


        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(false, false, 100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(false, true, 100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(true, false, 100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(true, true, 100);

        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(false, false, 5100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(false, true, 5100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(true, false, 5100);
        Goedel.XUnit.TestVarintSerialization.Test().TestEnvelope(true, true, 5100);



        // Single shot
        // Plaintext, no signature
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);

        // Encrypt, no signature 
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);

        // Plaintext sign
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);

        // Encrypt, sign
        Goedel.XUnit.TestVarintSerialization.Test().TestSequence(EncryptMode.None, SignMode.None, 100, 1, false);






        //Goedel.XUnit.MakeSiteDocs.Test().CreateMail();


        //ShellTests.Test().NewFileTestOnce(true, false, false);


        //TestVarintSerialization.Test().TestEnvelope();
        //TestVarintSerialization.Test().TestArchive();


        //TestVarintSerialization.Test().TestLog();
        //TestVarintSerialization.Test().TestSpool();
        //TestVarintSerialization.Test().TestCatalog();


        // ---------- Problematic still
        //TestContact.Test().ContactHandle();
        //TestService.Test().MeshServiceFull();
        // -----------

        //Goedel.XUnit.MakeSiteDocs.Test().DeleteDevice();
        //Goedel.XUnit.MakeSiteDocs.Test().GroupTests();
        //Goedel.XUnit.MakeSiteDocs.Test().FullTest();

        //ShellTestsAdmin.Test().TestCreateSuper();
        // This depends on fixing the 'onboard device' thing

        //ShellTests.Test().TestHandleContactAliceBob();

        // These depend on fixing the 'connect from contact URI' scheme

        //ShellTests.Test().NewArchiveTestOnce(true, false, false, false);
        //ShellTests.Test().NewArchiveTestOnce(true, true, false, false);
        //ShellTests.Test().NewFileTestAll();
        //ShellTests.Test().NewFileTestOnce(true, false, false);



        //ShellTests.Test().TestHandleContactAliceBob();

        //ShellTests.Test().TestMessageConfirmationAccept();
        //ShellTests.Test().TestMessageConfirmationReject();




        //ShellTests.Test().TestLog();
        //ShellTests.Test().NewArchiveTestOnce(true, false, false, false);
        //ShellTests.Test().NewArchiveTestOnce(true, true, false, false);
        //ShellTests.Test().NewFileTestAll();
        //ShellTests.Test().NewFileTestOnce(true, false, false);


        //ShellTests.Test().TestMessageGroup();



        //ShellTests.Test().TestMessageConfirmationAccept();
        //ShellTests.Test().TestMessageConfirmationReject();
        //ShellTests.Test().TestMessageContactInPerson();
        //ShellTests.Test().TestMessageContactRemote();

        //// Need some new code - QR code from contact
        //ShellTests.Test().TestMessageContactBusinessCardFetch();
        //ShellTests.Test().TestMessageContactBusinessCardExchange();


        // Need some new code - implement handles in Web service



        // Need some new code - stuff with devices


        //ShellTests.Test().TestProfileConnectStaticQR();
        //ShellTestsAdmin.Test().TestLog();

        //ServiceDiscovery.Test().TestDNSMultiple(100);
        //ShellTestsAdmin.Test().TestAccount();

        //TestService.Test().MeshServiceEncryptCredential();






        //ShellTestsAdmin.Test().TestAccount();


        /*
         *  Skipping tests here
        TestService.Test().MeshDeviceConnectStaticQR();

        */



        //Goedel.Protocol.JsonReader.Trace = true;

        //GoedelProtocol.Test().TestEncodeDecode4();
        //TestDare.Test().EnvelopeSignAtomic();
        //TestDare.Test().EnvelopePlaintext();
        //TestDare.Test().EnvelopePlaintextFixed();
        //TestDare.Test().EnvelopePlaintextVariable();

        //TestCryptographyJose.Test().Test_Jose_Encrypt();
        //TestCryptographyJose.Test().Test_Jose_Sign();
        //TestCryptographyJose.Test().Test_Jose_Sign_Encrypt();

        //TestDare.Test().EnvelopeDigestAtomic();
        //TestDareArchive.Test().ArchiveRelativeDirectory();

        //Jmap.Test().TestContactAlice();
        //Jmap.Test().TestDeviceFridge();
        //TestService.Test().ProtocolSerialization();



        //TestService.Test().ProtocolHello();
        //TestOauth.Test().TestPAR();

        //StoreTests.Test().TestCatalog();
        //StoreTests.Test().TestSpoolSingle();


        //TestService.Test().MeshDeviceConnectPIN();



        //ShellTests.Test().TestHandleThing();





        //Acme.Test().TestEnroll().Sync();
        //Acme.Test().TestJsDevice().Sync();



        //TestDareArchive.Test().ArchiveRelativeDirectory();
        //TestService.Test().TestCredentialAccount();



        //var examples = new CreateExamples();
        //var earl = new EarlResults(examples);
        //var jscontact = new JsContactResults(examples);

        //Acme.Test().TestJsDevice().Sync();
        //TestService.Test().TestCredentialAccountApps();
        //TestService.Test().TestCredentialFromHandle();

        //Jmap.Test().TestContactAlice();
        //ShellTests.Test().TestHandleThing();
        //ShellTests.Test().TestHandleCallsign();
        //ServiceAnything.Test().TestOnboadDevice();



        //MakeUdf.GenerateTests();

        //TestUdf.Test().TestUdfKeygenECC();
        //TestUdf.Test().TestUdfKeygenML();
        //TestUdf.Test().TestUdfKeygenRSA();
        //TestUdf.Test().TestUdfKeygenECCP();


        //RegistrationTests.Test().CallsignBind();
        //TestPresence.Test().PresenceHeartbeat();

        //TestOauth.Test().TestDidResolve();
        //MakeSiteDocs.Test().GroupTests();



        //TestSequences.Test().TestSign(SequenceType.Tree);


        //TestSequences.Test().TestSparse(ModeEnhance.Sequence, ModeEnhance.Sequence);

        //TestGoedelCryptography.Test().TestECDHP();
        //TestGoedelCryptography.Test().TestECDHPThreshold();

        //for (var i = 0; i < 100; i++) {
        //    TestGoedelCryptography.Test().TestECDSA();
        //    }

        //TCallsign.Test().TestIssue();
        //TestGoedelCryptography.Test().UDFKeyGen(UDFKeyGen.TEST1);
        //TestGoedelCryptography.Test().UDFKeyGen(UDFKeyGen.TEST_KG_Device);
        //TestGoedelCryptography.Test().UDFKeyGen(UDFKeyGen.TEST_KG_User);
        //TestGoedelCryptography.Test().UDFKeyGen(UDFKeyGen.TEST_KG_Service);
        //TestService.Test().MeshCreateAdmin();
        //TestNist.Test().TestKemEncapDecap();
        //CallsignDirect.Test().RegisterAlice();

        //ShellTests.Test().NewArchiveTestOnce(true, false, true, false);


        //UDFKeyGen.TEST1.Test();


        //MakeUdf.GenerateTests();
        //TestUdf.Test().TestUdfKeygenML();


        //TestSequences.Test().TestSign(SequenceType.Merkle);


        //TestService.Test().TestProfileFails(DataValidity.CorruptSigner);
        //TestService.Test().TestProfileFails(DataValidity.CorruptSignature);
        //TestService.Test().TestProfileFails(DataValidity.CorruptDigest);
        //TestService.Test().TestProfileFails(DataValidity.CorruptPayload);
        //TestService.Test().TestProfileFails(DataValidity.CorruptMissing);

        //TestService.Test().TestCredentialAccountFails(DataValidity.CorruptPayload);
        //TestService.Test().TestCredentialAccountFails(DataValidity.CorruptDigest);
        //TestService.Test().TestCredentialAccountFails(DataValidity.CorruptSignature);

        //var TestGoedelCryptography = new TestGoedelCryptography();

        //ShellTests.Test().TestUDF();

        //TestUdf.Test().TestUdfKeygenML();



        //TestUdf.Test().TestUdfKeygenRSA();
        //TestGoedelCryptography.Test().UDFKeyGen(UDFKeyGen.TEST1);

        //UDFKeyGen.TEST1.Test();
        //RFC8032.TEST1.Test();
        //RFC8032.TEST2.Test();
        //RFC8032.TESTfoo3.Test();
        //RFC8032.TEST256Octets.Test();
        //RFC8032.TESTabc44.Test();


        //UDFKeyGen.TEST_KG_Device.Test();

        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST1);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST2);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST3);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST4);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST_KG_Device);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST_KG_User);
        //TestGoedelCryptography.UDFKeyGen(UDFKeyGen.TEST_KG_Service);
        //TestUdf.Test().TestUdfKeygenML();
        //TestUdf.Test().TestUdfKeygenRSA();
        //TestUdf.Test().TestUdfKeygenECC();
        //TestUdf.Test().TestUdfKeygenECCP();



        //TestNist.Test().TestKemKeyGen();
        //TestNist.Test().TestKemEncapDecap();
        //TestNist.Test().TestDsaKeyGen();
        //TestNist.Test().TestDsaSign();
        //TestNist.Test().TestDsaVerify();




        //TestService.Test().MeshCreateAdmin();
        //TestService.Test().MeshCatalogGroup();
        //TestService.Test().MeshDeviceDirectKey();
        //CallsignDirect.Test().RegisterAlice();

        //RegistrationTests.Test().CallsignBind();
        //Trace.WriteLine($"Trace enabled");
        //GoedelProtocol.Test().TestStruct();
        //TestService.Test().MeshDeviceDirectKey();
        //TestService.Test().MeshDeviceThresholdKey();

        //TestPresence.Test().PresenceHeartbeat();

        //RegistrationTests.Test().CallsignPresencePresent();
        //RegistrationTests.Test().CallsignPresenceAbsent();

        /* The presence stuff */

        //TestService.Test().MeshPresence();



        /* Callsigns But likely redundant */
        //TCallsign.Test().TestIssue();
        //TCallsign.Test().TestResolve();
        //TCallsign.Test().TestCallSignBadSignatureIssuer();
        //TCallsign.Test().TestCallSignBadSignatureRegistration();
        //TCallsign.Test().TestCallSignBadSignatureProfile();






        /* Save for later */


        //ShellTests.Test().NewFileTestOnce();




        /* Skipped tests */

        /* Notary functionality */
        //TestSequences.Test().TestProof();
        //TClaimProof.Test().TestProof();
        //TClaimProof.Test().TestNotaryToken();
        //TClaimProof.Test().TestEnrolledNotaryToken();
        //TClaimProof.Test().TestNotarizedSignature();
        //TClaimProof.Test().TestServiceNotarizedSignature();
        //TClaimProof.Test().TestMultiNotarizedSignature();
        //TClaimProof.Test().TestWebNotarizedSignature();

        /* Catalog etc read permissions */
        //TestService.Test().MalletCatalogReadFail();


        /* Carnet */
        //TestService.Test().MeshCarnet(); 
        //TestService.Test().MeshRepository();
        //TCallsign.Test().TestPurchase();
        //TCallsign.Test().TestPurchaseIndirect();
        //RegistrationTests.Test().CallsignRegistrationPaid();
        //RegistrationTests.Test().CallsignRegistrationInsufficient();

        /* Signatures */
        //TSignatures.Test().TestSignatureProfile();

        /* Documentation */
        //Goedel.XUnit.MakeSiteDocs.Test().FullTest();

        //Logger.LogInformation("End test {time}, Fail={Softfail}", System.DateTime.Now, TestCLI.CountSoftFail);
        //Screen.WriteLine($"Total Soft fail {TestCLI.CountSoftFail}");
        }





    //public static void Debug() {
    //    var meshTestSet = new MeshTestSet();
    //    var testEnvironmentCommon = new TestEnvironmentCommon(meshTestSet);
    //    var meshMachine = new MeshMachineTest(testEnvironmentCommon);
    //    var keyCollection = new KeyCollectionTest(meshMachine);

    //    var keyEncrypt = KeyPair.Factory(CryptoAlgorithmId.X448, KeySecurity.Exportable, keyCollection) as KeyPairX448;
    //    var keyService = KeyPair.Factory(CryptoAlgorithmId.X448, KeySecurity.Device);
    //    keyCollection.Add(keyService);


    //    var (keyData, capability) = CatalogAccess.MakeShare(keyEncrypt, "example", keyService, null, null);


    //    var deviceShare = keyData.GetKeyPair() as KeyPairServiced;

    //    var ephemeral = KeyPair.Factory(CryptoAlgorithmId.X448, KeySecurity.Ephemeral) as KeyPairX448;

    //    var agreement1 = ephemeral.Agreement(keyEncrypt);
    //    var agreement2 = keyEncrypt.Agreement(ephemeral);


    //    var remoteShare = capability.DecryptShare(keyCollection) as KeyPairServiced;
    //    var partial1 = remoteShare.Agreement(ephemeral) as CurveX448Result;
    //    var partial2 = deviceShare.Agreement(ephemeral) as CurveX448Result;


    //    //Screen.WriteLine($"Remote {remoteShare.Share.KeyIdentifier} Device {deviceShare.Share.KeyIdentifier}");


    //    partial2.AgreementX448.Accumulate(partial1.AgreementX448);
    //    var aggre3 = new CurveX448Result() { AgreementX448 = partial2.AgreementX448 };

    //    agreement1.IKM.TestEqual(agreement2.IKM);
    //    agreement1.IKM.TestEqual(aggre3.IKM);


    //    var agreement3 = (deviceShare.Share as KeyPairX448).Agreement(ephemeral, partial1 as CurveX448Result);

    //    agreement1.IKM.TestEqual(agreement3.IKM);
    //    }



    public static void Find(
                CryptoAlgorithmId cryptoAlgorithmID = CryptoAlgorithmId.SHA_3_512) {
        //  Magic number for SHA2 is 4187123
        //  Magic number for SHA3 is  774665
        var output = Console.Out;

        for (var i = 0; true; i++) {
            if ((i % 1000) == 0) {
                output.WriteLine(i);
                }

            var document = $"UDF Compressed Document {i}";
            var contentType = "text/plain";
            var utf8 = document.ToUTF8();
            var digest = Platform.SHA3_512.Process(utf8);

            var buffer = Udf.UDFBuffer(digest, contentType);
            var UDFData = buffer.GetDigest(cryptoAlgorithmID);

            if (Udf.GetCompression(UDFData) > 0) {
                output.WriteLine($"!!!!!!!!!!!!!!!!  {i}");
                return;
                }

            }
        }

    }
