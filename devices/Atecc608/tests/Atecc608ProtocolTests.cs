// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using nanoFramework.TestFramework;

namespace Iot.Device.Atecc608.Tests
{
    [TestClass]
    public class Atecc608ProtocolTests
    {
        [TestMethod]
        public void WakeResponseCrcIsCorrect()
        {
            Assert.AreEqual((ushort)0x4333, Atecc608Device.ComputeCrc(new byte[] { 0x04, 0x11 }, 0, 2));
        }

        [TestMethod]
        public void DataAddressPreservesBlockSlotAndOffset()
        {
            Assert.AreEqual((ushort)0x0011, Atecc608Device.EncodeDataZoneAddress(2, 1));
            Assert.AreEqual((ushort)0x0110, Atecc608Device.EncodeDataZoneAddress(2, 8));
            Assert.AreEqual((ushort)0x0149, Atecc608Device.EncodeDataZoneAddress(9, 9));
            Assert.AreEqual((ushort)0x014F, Atecc608Device.EncodeDataZoneAddress(9, 15));
            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => Atecc608Device.EncodeDataZoneAddress(16, 0));
            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => Atecc608Device.EncodeDataZoneAddress(8, 2048));
        }

        [TestMethod]
        public void SlotLockBitsUseConfigBytesAcrossTwoBytes()
        {
            byte[] unlocked = new byte[] { 0xFF, 0xFF };
            byte[] mixed = new byte[] { 0xFB, 0xFD };

            Assert.IsFalse(Atecc608Device.IsSlotLocked(unlocked, 2));
            Assert.IsTrue(Atecc608Device.IsSlotLocked(mixed, 2));
            Assert.IsFalse(Atecc608Device.IsSlotLocked(mixed, 8));
            Assert.IsTrue(Atecc608Device.IsSlotLocked(mixed, 9));
        }

        [TestMethod]
        public void SlotConfigurationParsesExpectedOffsets()
        {
            byte[] configuration = new byte[128];
            configuration[22] = 0x80;
            configuration[23] = 0xA5;
            configuration[98] = 0x31;
            configuration[99] = 0x00;

            Atecc608SlotConfig slot = Atecc608SlotConfig.Parse(1, configuration);

            Assert.AreEqual((ushort)0xA580, slot.SlotConfigValue);
            Assert.AreEqual((ushort)0x0031, slot.KeyConfigValue);
            Assert.IsTrue(slot.IsPrivate);
            Assert.AreEqual(4, slot.KeyType);
            Assert.IsTrue(slot.IsSecret);
        }

        [TestMethod]
        public void TrustGoDeviceCertificatesEncodeExpectedTemplateFields()
        {
            byte[] publicKey = new byte[64];
            byte[] serial = new byte[16];
            byte[] signerKeyId = new byte[20];
            for (int i = 0; i < publicKey.Length; i++)
            {
                publicKey[i] = (byte)(i + 1);
            }

            serial[0] = 0x40;
            byte[] compressed = CreateCompressedCertificate(3);

            byte[] template3 = Atecc608TrustGoCertificates.BuildDeviceCertificate(
                3,
                publicKey,
                compressed,
                serial,
                "ABCD",
                signerKeyId,
                "0123010203040506",
                ToAscii("682719000000"));

            Assert.IsTrue(Contains(template3, publicKey));
            Assert.IsTrue(Contains(template3, ToAscii("sn0123010203040506")));
            Assert.IsTrue(Contains(template3, ToAscii("eui48_682719000000")));
            Assert.IsTrue(Contains(template3, ToAscii("Crypto Authentication Signer ABCD")));

            byte[] template2 = Atecc608TrustGoCertificates.BuildDeviceCertificate(
                2,
                publicKey,
                compressed,
                serial,
                "ABCD",
                signerKeyId,
                "0123010203040506",
                null);

            Assert.IsTrue(Contains(template2, ToAscii("0123010203040506 ATECC")));
        }

        [TestMethod]
        public void TrustGoSignerCertificateEncodesRootAndSignerFields()
        {
            byte[] publicKey = new byte[64];
            byte[] serial = new byte[16];
            for (int i = 0; i < publicKey.Length; i++)
            {
                publicKey[i] = (byte)(i + 1);
            }

            serial[0] = 0x40;
            byte[] certificate = Atecc608TrustGoCertificates.BuildSignerCertificate(
                publicKey,
                CreateCompressedCertificate(1),
                serial,
                "ABCD");

            Assert.IsTrue(Contains(certificate, publicKey));
            Assert.IsTrue(Contains(certificate, ToAscii("Crypto Authentication Root CA 002")));
            Assert.IsTrue(Contains(certificate, ToAscii("Crypto Authentication Signer ABCD")));
        }

        [TestMethod]
        public void TrustGoCertificateUsesMaximumDateForUnlimitedValidity()
        {
            byte[] publicKey = new byte[64];
            byte[] serial = new byte[16];
            byte[] compressed = CreateCompressedCertificate(1);
            compressed[66] &= 0xE0;
            compressed[71] &= 0xCF;

            byte[] certificate = Atecc608TrustGoCertificates.BuildSignerCertificate(
                publicKey,
                compressed,
                serial,
                "ABCD");

            Assert.IsTrue(Contains(certificate, ToAscii("99991231235959Z")));
        }

        [TestMethod]
        public void SelfTestOnlyTreatsSelfTestStatusesAsFailures()
        {
            Assert.IsTrue(Atecc608Device.IsSelfTestFailureStatus(0x01));
            Assert.IsTrue(Atecc608Device.IsSelfTestFailureStatus(0x20));
            Assert.IsTrue(Atecc608Device.IsSelfTestFailureStatus(0x3D));
            Assert.IsFalse(Atecc608Device.IsSelfTestFailureStatus((byte)Atecc608Status.WatchdogExpiring));
            Assert.IsFalse(Atecc608Device.IsSelfTestFailureStatus((byte)Atecc608Status.CommunicationError));
        }

        private static byte[] CreateCompressedCertificate(byte templateId)
        {
            byte[] compressed = new byte[72];
            for (int i = 0; i < 64; i++)
            {
                compressed[i] = (byte)(i + 1);
            }

            compressed[64] = 0xC5;
            compressed[65] = 0xD0;
            compressed[66] = 0xBC;
            compressed[67] = 0xAB;
            compressed[68] = 0xCD;
            compressed[69] = (byte)(templateId << 4);
            compressed[70] = 0xA2;
            return compressed;
        }

        private static bool Contains(byte[] data, byte[] value)
        {
            for (int i = 0; i <= data.Length - value.Length; i++)
            {
                bool found = true;
                for (int j = 0; j < value.Length; j++)
                {
                    if (data[i + j] != value[j])
                    {
                        found = false;
                        break;
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        private static byte[] ToAscii(string value)
        {
            byte[] result = new byte[value.Length];
            for (int i = 0; i < value.Length; i++)
            {
                result[i] = (byte)value[i];
            }

            return result;
        }
    }
}
