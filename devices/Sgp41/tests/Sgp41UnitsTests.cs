// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using nanoFramework.TestFramework;

namespace Iot.Device.Sgp41.Tests
{
    [TestClass]
    public class Sgp41UnitsTests
    {
        [TestMethod]
        public void GasIndexAlgorithmBlackoutReturnsZero()
        {
            GasIndexAlgorithm algorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);

            for (int i = 0; i < 46; i++)
            {
                Assert.AreEqual(0, algorithm.Process(25000));
            }
        }

        [TestMethod]
        public void GasIndexAlgorithmRestoresAndGetsState()
        {
            GasIndexAlgorithm algorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);
            algorithm.SetStates(1234.5, 75.25);
            algorithm.GetStates(out double mean, out double std);

            Assert.AreEqual(1234.5, mean);
            Assert.AreEqual(75.25, std);
        }

        [TestMethod]
        public void GasIndexAlgorithmRejectsNonFiniteSamplingIntervals()
        {
            double[] invalid = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
            foreach (double value in invalid)
            {
                Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => new GasIndexAlgorithm(GasIndexAlgorithmType.Voc, value));
            }

            Assert.AreEqual(0.5, new GasIndexAlgorithm(GasIndexAlgorithmType.Voc, 0.5).SamplingInterval);
        }

        [TestMethod]
        public void GasIndexAlgorithmRejectsNonFiniteStatesWithoutChangingState()
        {
            GasIndexAlgorithm algorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);
            algorithm.SetStates(1234.5, 75.25);
            double[] invalid = { double.NaN, double.PositiveInfinity, double.NegativeInfinity };
            foreach (double value in invalid)
            {
                Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => algorithm.SetStates(value, 75.25));
                Assert.ThrowsException(typeof(ArgumentOutOfRangeException), () => algorithm.SetStates(1234.5, value));
                algorithm.GetStates(out double mean, out double std);
                Assert.AreEqual(1234.5, mean);
                Assert.AreEqual(75.25, std);
            }
        }

        [TestMethod]
        public void GasIndexValidationExceptionsHaveNoParameterNames()
        {
            GasIndexAlgorithm algorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);
            AssertNoParameterName(() => new GasIndexAlgorithm((GasIndexAlgorithmType)2));
            AssertNoParameterName(() => new GasIndexAlgorithm(GasIndexAlgorithmType.Voc, 0));
            AssertNoParameterName(() => algorithm.SetStates(double.NaN, 1));
            AssertNoParameterName(() => algorithm.SetStates(1, 0));
            AssertNoParameterName(() => algorithm.SetTuningParameters(0, 12, 12, 180, 50, 230));
            AssertNoParameterName(() => algorithm.SetTuningParameters(100, 0, 12, 180, 50, 230));
            AssertNoParameterName(() => algorithm.SetTuningParameters(100, 12, 0, 180, 50, 230));
            AssertNoParameterName(() => algorithm.SetTuningParameters(100, 12, 12, -1, 50, 230));
            AssertNoParameterName(() => algorithm.SetTuningParameters(100, 12, 12, 180, 0, 230));
            AssertNoParameterName(() => algorithm.SetTuningParameters(100, 12, 12, 180, 50, 0));
        }

        [TestMethod]
        public void VocZeroGatingDurationMatchesReference()
        {
            VerifyZeroGatingDuration(GasIndexAlgorithmType.Voc, 26000, new int[] { 490, 376, 330 }, 9735.48633, 2529.33521);
        }

        [TestMethod]
        public void NoxZeroGatingDurationMatchesReference()
        {
            VerifyZeroGatingDuration(GasIndexAlgorithmType.Nox, 34000, new int[] { 68, 9, 2 }, 23668.2422, 461.911407);
        }

        private static void AssertNoParameterName(Action action)
        {
            bool thrown = false;
            try
            {
                action();
            }
            catch (ArgumentOutOfRangeException exception)
            {
                thrown = true;
                Assert.IsNull(exception.ParamName);
            }

            Assert.IsTrue(thrown);
        }

        private static void VerifyZeroGatingDuration(GasIndexAlgorithmType type, int eventRaw, int[] expected, double expectedMean, double expectedStd)
        {
            GasIndexAlgorithm algorithm = new GasIndexAlgorithm(type, 10.0);
            algorithm.SetTuningParameters(type == GasIndexAlgorithmType.Voc ? 100 : 1, 12, 12, 0, 50, 230);

            // Checkpoints from Sensirion's floating-point reference version 3.2.2.
            int checkpoint = 0;
            for (int i = 0; i < 700; i++)
            {
                int index = algorithm.Process(i < 400 ? 30000 : eventRaw);
                if (i == 409 || i == 499 || i == 699)
                {
                    Assert.IsTrue(index >= expected[checkpoint] - 1 && index <= expected[checkpoint] + 1);
                    checkpoint++;
                }
            }

            algorithm.GetStates(out double mean, out double std);
            Assert.IsTrue(mean > expectedMean - 2 && mean < expectedMean + 2);
            Assert.IsTrue(std > expectedStd - 2 && std < expectedStd + 2);
        }
    }
}
