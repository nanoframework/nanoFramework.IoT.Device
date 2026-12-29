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
