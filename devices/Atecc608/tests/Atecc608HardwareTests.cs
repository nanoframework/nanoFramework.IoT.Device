// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using nanoFramework.Hardware.Esp32;
using nanoFramework.TestFramework;

namespace Iot.Device.Atecc608.Tests
{
    [TestClass]
    public class Atecc608HardwareTests
    {
        [TestMethod]
        public void M5Core2AwsReadIdentityAndSelfTest()
        {
            Atecc608Device device = null;
            try
            {
                device = CreateHardwareDevice();
                device.Wake();
                byte[] serial = device.GetSerialNumber();
                byte[] revision = device.GetRevisionNumber();
                byte[] publicKey = device.GetPublicKey(0);
                byte[] random = device.GetRandomNumber();
                bool configLocked = device.IsConfigLocked;
                bool dataLocked = device.IsDataLocked;
                bool slot2Locked = device.IsSlotLocked(2);
                bool selfTestPassed = device.RunSelfTest();

                Assert.AreEqual(9, serial.Length);
                Assert.AreEqual(4, revision.Length);
                Assert.AreEqual(64, publicKey.Length);
                Assert.AreEqual(32, random.Length);
                Assert.IsFalse(IsAllZero(random));
                Assert.IsTrue(configLocked);
                Assert.IsTrue(dataLocked);
                Assert.AreEqual(slot2Locked, device.IsSlotLocked(2));
                Assert.IsTrue(selfTestPassed);
            }
            finally
            {
                TrySleepAndDispose(device);
            }
        }

        [TestMethod]
        public void M5Core2AwsSignsAndVerifiesDigest()
        {
            Atecc608Device device = null;
            try
            {
                device = CreateHardwareDevice();
                device.Wake();
                byte[] digest = device.ComputeSha256(new byte[] { 0x54, 0x65, 0x73, 0x74 });
                byte[] publicKey = device.GetPublicKey(0);
                byte[] signature = device.SignDigest(0, digest);

                Assert.AreEqual(64, signature.Length);
                Assert.IsTrue(device.VerifyDigest(publicKey, digest, signature));
            }
            finally
            {
                TrySleepAndDispose(device);
            }
        }

        [TestMethod]
        public void M5Core2AwsPreservesLongShaAcrossWatchdogResets()
        {
            Atecc608Device device = null;
            try
            {
                device = CreateHardwareDevice();
                byte[] input = new byte[2112];
                for (int i = 0; i < input.Length; i++)
                {
                    input[i] = (byte)(i % 251);
                }

                device.Wake();
                byte[] digest = device.ComputeSha256(input);

                Assert.AreEqual("4C8EFB7D4D290114D33F7CB328953231C7FC6B7E7B4346DD7D2A63D1B48D6F5B", ToHex(digest));
            }
            finally
            {
                TrySleepAndDispose(device);
            }
        }

        [TestMethod]
        public void M5Core2AwsReconstructsTrustGoCertificateChain()
        {
            Atecc608Device device = null;
            try
            {
                device = CreateHardwareDevice();
                device.Wake();
                Atecc608TrustGoCertificateChain chain = device.ReadTrustGoCertificateChain();

                Assert.AreEqual((byte)3, chain.DeviceTemplateId);
                AssertDerCertificate(chain.DeviceCertificate);
                AssertDerCertificate(chain.SignerCertificate);
                AssertDerCertificate(chain.RootCertificate);

                byte[] certificatePublicKey = GetCertificatePublicKey(chain.DeviceCertificate);
                AssertByteArrayEqual(certificatePublicKey, chain.DevicePublicKey);
                byte[] deviceDigest = device.ComputeSha256(new byte[] { 0x54, 0x72, 0x75, 0x73, 0x74, 0x47, 0x6F });
                byte[] deviceSignature = device.SignDigest(0, deviceDigest);
                Assert.IsTrue(device.VerifyDigest(certificatePublicKey, deviceDigest, deviceSignature));

                device.Sleep();
                device.Wake();
                byte[] deviceCompressed = ReadDataSlot(device, 10, 72);
                byte[] signerPadded = ReadDataSlot(device, 11, 72);
                byte[] signerPublicKey = new byte[64];
                Array.Copy(signerPadded, 4, signerPublicKey, 0, 32);
                Array.Copy(signerPadded, 40, signerPublicKey, 32, 32);

                byte[] tbs = GetFirstDerElementContent(chain.DeviceCertificate);
                byte[] digest = device.ComputeSha256(tbs);
                byte[] signature = GetCertificateSignature(chain.DeviceCertificate);
                byte[] slotSignature = new byte[64];
                Array.Copy(deviceCompressed, slotSignature, slotSignature.Length);
                AssertByteArrayEqual(slotSignature, signature);
                Assert.IsTrue(device.VerifyDigest(signerPublicKey, digest, signature));

                device.Sleep();
                device.Wake();
                byte[] signerCompressed = ReadDataSlot(device, 12, 72);
                device.Sleep();
                device.Wake();
                byte[] signerTbs = GetFirstDerElementContent(chain.SignerCertificate);
                byte[] signerDigest = device.ComputeSha256(signerTbs);
                signature = GetCertificateSignature(chain.SignerCertificate);
                Array.Copy(signerCompressed, slotSignature, slotSignature.Length);
                AssertByteArrayEqual(slotSignature, signature);
                Assert.IsTrue(device.VerifyDigest(RootPublicKey(), signerDigest, signature));
            }
            finally
            {
                TrySleepAndDispose(device);
            }
        }

        private static Atecc608Device CreateHardwareDevice()
        {
            try
            {
                Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
                Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);

                I2cConnectionSettings settings =
                    new I2cConnectionSettings(1, Atecc608Device.M5StackI2cAddress, I2cBusSpeed.StandardMode);
                return new Atecc608Device(I2cDevice.Create(settings));
            }
            catch (NotSupportedException ex)
            {
                Assert.SkipTest($"M5Core2 for AWS hardware is unavailable: {ex.Message}");
                return null;
            }
        }

        private static string ToHex(byte[] data)
        {
            string value = string.Empty;
            for (int i = 0; i < data.Length; i++)
            {
                value += data[i].ToString("X2");
            }

            return value;
        }

        private static void AssertDerCertificate(byte[] certificate)
        {
            Assert.IsTrue(certificate.Length > 400);
            Assert.AreEqual((byte)0x30, certificate[0]);
            Assert.AreEqual((byte)0x82, certificate[1]);
        }

        private static byte[] GetFirstDerElementContent(byte[] certificate)
        {
            int elementLength = (certificate[2] << 8) | certificate[3];
            if (elementLength != certificate.Length - 4 || certificate[4] != 0x30)
            {
                throw new InvalidOperationException("Invalid reconstructed certificate.");
            }

            int lengthSize = (certificate[5] & 0x80) == 0 ? 1 : 1 + (certificate[5] & 0x7F);
            int contentLength;
            if (lengthSize == 1)
            {
                contentLength = certificate[5];
            }
            else
            {
                contentLength = (certificate[6] << 8) | certificate[7];
            }

            byte[] tbs = new byte[1 + lengthSize + contentLength];
            Array.Copy(certificate, 4, tbs, 0, tbs.Length);
            return tbs;
        }

        private static byte[] GetCertificatePublicKey(byte[] certificate)
        {
            for (int i = 0; i <= certificate.Length - 68; i++)
            {
                if (certificate[i] == 0x03 &&
                    certificate[i + 1] == 0x42 &&
                    certificate[i + 2] == 0x00 &&
                    certificate[i + 3] == 0x04)
                {
                    byte[] publicKey = new byte[64];
                    Array.Copy(certificate, i + 4, publicKey, 0, publicKey.Length);
                    return publicKey;
                }
            }

            throw new InvalidOperationException("The device certificate does not contain a P-256 public key.");
        }

        private static byte[] GetCertificateSignature(byte[] certificate)
        {
            int offset = DerElementEnd(certificate, 4);
            offset = DerElementEnd(certificate, offset);

            if (certificate[offset] != 0x03 || certificate[offset + 2] != 0x00)
            {
                throw new InvalidOperationException("The certificate does not contain a valid signature bit string.");
            }

            int signatureStart = offset + DerHeaderLength(certificate, offset) + 1;
            int signatureLength = DerContentLength(certificate, offset) - 1;
            if (signatureStart + signatureLength > certificate.Length || certificate[signatureStart] != 0x30)
            {
                throw new InvalidOperationException("The certificate signature is not valid DER.");
            }

            int rOffset = signatureStart + DerHeaderLength(certificate, signatureStart);
            int sOffset = DerElementEnd(certificate, rOffset);
            byte[] r = DecodeDerInteger(certificate, rOffset);
            byte[] s = DecodeDerInteger(certificate, sOffset);
            byte[] signature = new byte[64];
            Array.Copy(r, 0, signature, 0, 32);
            Array.Copy(s, 0, signature, 32, 32);
            return signature;
        }

        private static int DerElementEnd(byte[] data, int offset)
        {
            return offset + DerHeaderLength(data, offset) + DerContentLength(data, offset);
        }

        private static int DerHeaderLength(byte[] data, int offset)
        {
            return (data[offset + 1] & 0x80) == 0 ? 2 : 2 + (data[offset + 1] & 0x7F);
        }

        private static int DerContentLength(byte[] data, int offset)
        {
            if ((data[offset + 1] & 0x80) == 0)
            {
                return data[offset + 1];
            }

            int lengthSize = data[offset + 1] & 0x7F;
            int length = 0;
            for (int i = 0; i < lengthSize; i++)
            {
                length = (length << 8) | data[offset + 2 + i];
            }

            return length;
        }

        private static byte[] DecodeDerInteger(byte[] data, int offset)
        {
            int start = offset + DerHeaderLength(data, offset);
            int length = DerContentLength(data, offset);
            while (length > 32 && data[start] == 0)
            {
                start++;
                length--;
            }

            if (length > 32)
            {
                throw new InvalidOperationException("ECDSA signature integer is too large.");
            }

            byte[] value = new byte[32];
            Array.Copy(data, start, value, 32 - length, length);
            return value;
        }

        private static void AssertByteArrayEqual(byte[] expected, byte[] actual)
        {
            Assert.AreEqual(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], actual[i]);
            }
        }

        private static byte[] ReadDataSlot(Atecc608Device device, ushort slot, int count)
        {
            byte[] data = new byte[count];
            byte[] block1 = device.ReadZone(Atecc608Zone.Data, slot, 0, true);
            byte[] block2 = device.ReadZone(Atecc608Zone.Data, slot, 8, true);
            byte[] last1 = device.ReadZone(Atecc608Zone.Data, slot, 16, false);
            byte[] last2 = device.ReadZone(Atecc608Zone.Data, slot, 17, false);
            Array.Copy(block1, 0, data, 0, block1.Length);
            Array.Copy(block2, 0, data, 32, block2.Length);
            Array.Copy(last1, 0, data, 64, last1.Length);
            Array.Copy(last2, 0, data, 68, last2.Length);
            return data;
        }

        private static byte[] RootPublicKey()
        {
            return new byte[]
            {
                0xBD, 0x54, 0xE6, 0x6D, 0xE3, 0x87, 0x54, 0x84, 0x00, 0x6B, 0x53, 0xAE, 0x15, 0x80, 0xD5, 0x0A,
                0xA0, 0x69, 0xE7, 0x8A, 0xDF, 0x55, 0x78, 0xD8, 0x5C, 0xE2, 0xD5, 0x4D, 0xD5, 0xB8, 0x30, 0x29,
                0x6B, 0xFF, 0xDD, 0x6E, 0x6F, 0x72, 0x56, 0xFB, 0xD9, 0x9E, 0xF1, 0xA1, 0x16, 0xB1, 0x1D, 0x33,
                0xAD, 0x49, 0x10, 0x3A, 0xA1, 0x85, 0x87, 0x39, 0xDC, 0xFA, 0xE4, 0x37, 0xE1, 0x9D, 0x63, 0x4E
            };
        }

        private static bool IsAllZero(byte[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i] != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static void TrySleepAndDispose(Atecc608Device device)
        {
            if (device == null)
            {
                return;
            }

            try
            {
                device.Sleep();
            }
            catch (Exception)
            {
            }

            device.Dispose();
        }
    }
}
