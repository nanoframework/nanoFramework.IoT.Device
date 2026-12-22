// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.IO;
using nanoFramework.TestFramework;

namespace Iot.Device.Sgp41.Tests
{
    [TestClass]
    public class Sgp41ProtocolTests
    {
        [TestMethod]
        public void DefaultCompensationProducesExpectedFrame()
        {
            byte[] frame = Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, 50, 25);
            byte[] expected = { 0x26, 0x19, 0x80, 0x00, 0xA2, 0x66, 0x66, 0x93 };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], frame[i]);
            }
        }

        [TestMethod]
        public void CompensationBoundsAndInvalidInputs()
        {
            byte[] low = Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, 0, -45);
            byte[] high = Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, 100, 130);
            Assert.AreEqual((byte)0x26, low[0]);
            Assert.AreEqual((byte)0x19, low[1]);
            Assert.AreEqual((byte)0, low[2]);
            Assert.AreEqual((byte)0, low[5]);
            Assert.AreEqual((byte)255, high[2]);
            Assert.AreEqual((byte)255, high[5]);
            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, -1, 25));
            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, 50, 131));
        }

        [TestMethod]
        public void ConditioningUsesDefaultsAndPreservesMeasurementCompensation()
        {
            Sgp41Protocol.CreateConditioningCommands(0, -45, out byte[] conditioning, out byte[] measurement);
            byte[] expectedConditioning = { 0x26, 0x12, 0x80, 0x00, 0xA2, 0x66, 0x66, 0x93 };
            byte[] expectedMeasurement = { 0x26, 0x19, 0x00, 0x00, 0x81, 0x00, 0x00, 0x81 };
            for (int i = 0; i < expectedConditioning.Length; i++)
            {
                Assert.AreEqual(expectedConditioning[i], conditioning[i]);
                Assert.AreEqual(expectedMeasurement[i], measurement[i]);
            }

            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () =>
                Sgp41Protocol.CreateConditioningCommands(double.NaN, 25, out _, out _));
            Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () =>
                Sgp41Protocol.CreateConditioningCommands(50, 131, out _, out _));
        }

        [TestMethod]
        public void ResponseWordsRequireValidCrc()
        {
            byte[] response = { 0x80, 0x00, 0xA2, 0x66, 0x66, 0x93 };
            Assert.AreEqual((ushort)0x8000, Sgp41Protocol.ReadWord(response, 0));
            Assert.AreEqual((ushort)0x6666, Sgp41Protocol.ReadWord(response, 3));
            response[5] ^= 1;
            Assert.ThrowsException(typeof(IOException), () => Sgp41Protocol.ReadWord(response, 3));
        }
    }
}
