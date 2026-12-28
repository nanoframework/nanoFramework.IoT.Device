// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.IO;

namespace Iot.Device.Sgp41
{
    internal static class Sgp41Protocol
    {
        internal static byte[] CreateCommand(Sgp41Command command)
        {
            byte[] buffer = new byte[2];
            WriteCommand(buffer, command);
            return buffer;
        }

        internal static byte[] CreateCommand(Sgp41Command command, double humidity, double temperature)
        {
            if (!(humidity >= 0 && humidity <= 100))
            {
                throw new ArgumentOutOfRangeException();
            }

            if (!(temperature >= -45 && temperature <= 130))
            {
                throw new ArgumentOutOfRangeException();
            }

            ushort humidityTicks = (ushort)((humidity * 65535 / 100) + 0.5);
            ushort temperatureTicks = (ushort)(((temperature + 45) * 65535 / 175) + 0.5);
            byte[] buffer = new byte[8];
            WriteCommand(buffer, command);
            WriteWord(buffer, 2, humidityTicks);
            WriteWord(buffer, 5, temperatureTicks);
            return buffer;
        }

        internal static void CreateConditioningCommands(double humidity, double temperature, out byte[] conditioning, out byte[] measurement)
        {
            measurement = CreateCommand(Sgp41Command.MeasureRaw, humidity, temperature);
            conditioning = CreateCommand(Sgp41Command.Condition, 50, 25);
        }

        internal static ushort ReadWord(byte[] buffer, int offset)
        {
            if (CalculateCrc(buffer[offset], buffer[offset + 1]) != buffer[offset + 2])
            {
                throw new IOException();
            }

            return (ushort)((buffer[offset] << 8) | buffer[offset + 1]);
        }

        private static void WriteCommand(byte[] buffer, Sgp41Command command)
        {
            buffer[0] = (byte)((ushort)command >> 8);
            buffer[1] = (byte)command;
        }

        private static void WriteWord(byte[] buffer, int offset, ushort value)
        {
            buffer[offset] = (byte)(value >> 8);
            buffer[offset + 1] = (byte)value;
            buffer[offset + 2] = CalculateCrc(buffer[offset], buffer[offset + 1]);
        }

        private static byte CalculateCrc(byte first, byte second)
        {
            byte crc = 0xFF;
            for (int index = 0; index < 2; index++)
            {
                crc ^= index == 0 ? first : second;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (byte)((crc & 0x80) != 0 ? (crc << 1) ^ 0x31 : crc << 1);
                }
            }

            return crc;
        }
    }
}
