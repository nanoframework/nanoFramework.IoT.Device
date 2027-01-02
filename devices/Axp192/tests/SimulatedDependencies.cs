// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace System.Device.Gpio
{
    public enum PinValue { Low, High }
}

namespace System.Device.I2c
{
    public class I2cDevice
    {
        private byte _register;

        public byte[] Registers { get; } = new byte[256];

        public void WriteByte(byte value) => _register = value;

        public byte ReadByte() => Registers[_register];

        public void Read(Span<byte> buffer) => Registers.AsSpan(_register, buffer.Length).CopyTo(buffer);

        public void Write(Span<byte> buffer)
        {
            _register = buffer[0];
            buffer.Slice(1).CopyTo(Registers.AsSpan(_register));
        }
    }
}

namespace UnitsNet.Units
{
    public enum ElectricPotentialUnit { Millivolt }
    public enum ElectricCurrentUnit { Milliampere }
    public enum TemperatureUnit { DegreeCelsius }
    public enum PowerUnit { Milliwatt }
}

namespace UnitsNet
{
    using UnitsNet.Units;

    public struct ElectricPotential
    {
        public ElectricPotential(double value, ElectricPotentialUnit unit) => Volts = value / 1000;

        public double Volts { get; private set; }

        public static ElectricPotential FromVolts(double value) => new ElectricPotential { Volts = value };
    }

    public struct ElectricCurrent
    {
        public ElectricCurrent(double value, ElectricCurrentUnit unit) { }
    }

    public struct Temperature
    {
        public Temperature(double value, TemperatureUnit unit) { }
    }

    public struct Power
    {
        public Power(double value, PowerUnit unit) => Milliwatts = value;

        public double Milliwatts { get; }
    }
}
