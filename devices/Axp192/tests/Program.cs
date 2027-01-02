// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using Iot.Device.Axp192;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length > 1 || (args.Length == 1 && args[0] != "power" && args[0] != "counter" && args[0] != "frequency"))
        {
            throw new ArgumentException("Expected power, counter, frequency, or no arguments.");
        }

        if (args.Length == 0 || args[0] == "power")
        {
            TestPower();
        }

        if (args.Length == 0 || args[0] == "counter")
        {
            TestCounter();
        }

        if (args.Length == 0 || args[0] == "frequency")
        {
            TestFrequency();
        }

        Console.WriteLine("AXP192 host regression checks passed.");
    }

    private static void TestPower()
    {
        CheckPower(0x000000, 0);
        CheckPower(0x000001, 0.00055);
        CheckPower(0x00FFFF, 36.04425);
        CheckPower(0x010000, 36.0448);
        CheckPower(0x163140, 799.92);
        CheckPower(0xFFFFFF, 9227.46825);
    }

    private static void TestCounter()
    {
        CheckCoulomb(0, 0, 0xC0, 200);
        CheckCoulomb(1, 0, 0xC0, 200);
        CheckCoulomb(0x100, 0, 0xC0, 200);
        CheckCoulomb(0x12345678, 0, 0xC0, 200);
        CheckCoulomb(0, 0xFFFFFFFF, 0xC0, 200);
    }

    private static void TestFrequency()
    {
        CheckCoulomb(0x100, 0, 0x3F, 25);
        CheckCoulomb(0x100, 0, 0x40, 50);
        CheckCoulomb(0, 0x100, 0x80, 100);
        CheckCoulomb(0x100, 0, 0xC0, 200);
    }

    private static void CheckPower(uint raw, double expected)
    {
        I2cDevice i2c = new I2cDevice();
        i2c.Registers[0x70] = (byte)(raw >> 16);
        i2c.Registers[0x71] = (byte)(raw >> 8);
        i2c.Registers[0x72] = (byte)raw;
        Axp192 device = new Axp192(i2c);

        AssertNear(expected, device.GetBatteryInstantaneousPower().Milliwatts, "power");
    }

    private static void CheckCoulomb(uint charge, uint discharge, byte adcRegister, int adcRate)
    {
        I2cDevice i2c = new I2cDevice();
        SetCounter(i2c, 0xB0, charge);
        SetCounter(i2c, 0xB4, discharge);
        i2c.Registers[0x84] = adcRegister;
        Axp192 device = new Axp192(i2c);
        double expected = 65536.0 * 0.5 * ((double)charge - discharge) / 3600.0 / adcRate;

        AssertNear(expected, device.GetCoulomb(), "coulomb");
    }

    private static void SetCounter(I2cDevice i2c, int register, uint value)
    {
        i2c.Registers[register] = (byte)(value >> 24);
        i2c.Registers[register + 1] = (byte)(value >> 16);
        i2c.Registers[register + 2] = (byte)(value >> 8);
        i2c.Registers[register + 3] = (byte)value;
    }

    private static void AssertNear(double expected, double actual, string name)
    {
        double tolerance = Math.Max(0.000000001, Math.Abs(expected) * 0.000000001);
        if (double.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
        {
            throw new InvalidOperationException($"{name}: expected {expected}, got {actual}");
        }
    }
}
