// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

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
            Assert.AreEqual((ushort)0x0111, Atecc608Device.EncodeDataZoneAddress(2, 9));
            Assert.AreEqual((ushort)0x012F, Atecc608Device.EncodeDataZoneAddress(5, 15));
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
    }
}
