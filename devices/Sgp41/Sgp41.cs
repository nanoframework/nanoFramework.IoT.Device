// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using System.IO;
using System.Threading;
using UnitsNet;

namespace Iot.Device.Sgp41
{
    /// <summary>
    /// Sensirion SGP41 raw VOC and NOx sensor.
    /// </summary>
    public sealed class Sgp41 : IDisposable
    {
        /// <summary>
        /// The fixed I2C address.
        /// </summary>
        public const byte DefaultI2cAddress = 0x59;

        private I2cDevice _device;

        /// <summary>
        /// Initializes a new instance of the <see cref="Sgp41"/> class.
        /// </summary>
        /// <param name="device">The I2C device owned by this instance.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is null.</exception>
        public Sgp41(I2cDevice device)
        {
            _device = device ?? throw new ArgumentNullException();
        }

        /// <summary>
        /// Conditions the sensor for approximately ten seconds using the default compensation values.
        /// Call after power-up or turning the heater off, before measuring.
        /// </summary>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public void Condition()
        {
            Condition(RelativeHumidity.FromPercent(50), Temperature.FromDegreesCelsius(25));
        }

        /// <summary>
        /// Conditions the sensor for approximately ten seconds and starts measurement mode.
        /// </summary>
        /// <remarks>
        /// Conditioning uses the default 50% relative humidity and 25 degrees Celsius.
        /// The supplied values are used for the measurement that follows conditioning.
        /// </remarks>
        /// <param name="relativeHumidity">Measurement relative humidity from 0 to 100 percent.</param>
        /// <param name="temperature">Measurement temperature from -45 to 130 degrees Celsius.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The relative humidity or temperature is non-finite or outside its documented range.
        /// </exception>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public void Condition(RelativeHumidity relativeHumidity, Temperature temperature)
        {
            Sgp41Protocol.CreateConditioningCommands(relativeHumidity.Percent, temperature.DegreesCelsius, out byte[] command, out byte[] measurementCommand);
            byte[] response = new byte[3];
            bool completed = false;
            try
            {
                for (int i = 0; i < 10; i++)
                {
                    Write(command);
                    Thread.Sleep(50);
                    Read(response);
                    Sgp41Protocol.ReadWord(response, 0);
                    Thread.Sleep(i == 9 ? 750 : 950);
                }

                MeasureRaw(measurementCommand, out _, out _);
                completed = true;
            }
            finally
            {
                if (!completed)
                {
                    TurnHeaterOff();
                }
            }
        }

        /// <summary>
        /// Reads raw sensor ticks using the default compensation values.
        /// </summary>
        /// <param name="voc">Raw VOC signal in ticks.</param>
        /// <param name="nox">Raw NOx signal in ticks.</param>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public void MeasureRaw(out ushort voc, out ushort nox)
        {
            MeasureRaw(RelativeHumidity.FromPercent(50), Temperature.FromDegreesCelsius(25), out voc, out nox);
        }

        /// <summary>
        /// Reads raw sensor ticks using temperature and humidity compensation.
        /// </summary>
        /// <param name="relativeHumidity">Relative humidity from 0 to 100 percent.</param>
        /// <param name="temperature">Temperature from -45 to 130 degrees Celsius.</param>
        /// <param name="voc">Raw VOC signal in ticks.</param>
        /// <param name="nox">Raw NOx signal in ticks.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The relative humidity or temperature is non-finite or outside its documented range.
        /// </exception>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public void MeasureRaw(RelativeHumidity relativeHumidity, Temperature temperature, out ushort voc, out ushort nox)
        {
            byte[] command = Sgp41Protocol.CreateCommand(Sgp41Command.MeasureRaw, relativeHumidity.Percent, temperature.DegreesCelsius);
            MeasureRaw(command, out voc, out nox);
        }

        /// <summary>
        /// Runs the sensor's built-in hotplate and sensing-material self-test.
        /// </summary>
        /// <remarks>
        /// The test may run in idle or measurement mode; it is not recommended during conditioning.
        /// The heater remains on if the sensor was measuring.
        /// </remarks>
        /// <param name="vocPassed">Whether the VOC pixel passed.</param>
        /// <param name="noxPassed">Whether the NOx pixel passed.</param>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public void RunSelfTest(out bool vocPassed, out bool noxPassed)
        {
            byte[] response = new byte[3];
            Write(Sgp41Protocol.CreateCommand(Sgp41Command.SelfTest));
            Thread.Sleep(320);
            Read(response);
            ushort result = Sgp41Protocol.ReadWord(response, 0);
            vocPassed = (result & 0x01) == 0;
            noxPassed = (result & 0x02) == 0;
        }

        /// <summary>
        /// Reads the sensor's unique 48-bit serial number.
        /// </summary>
        /// <remarks>
        /// The sensor must be in idle mode. Read before conditioning, or turn the heater off first.
        /// Condition the sensor again before measuring after turning the heater off.
        /// </remarks>
        /// <returns>The serial number, with the most significant sensor word in bits 47 to 32.</returns>
        /// <exception cref="IOException">An I2C write or read failed, or a response CRC did not match.</exception>
        public ulong GetSerialNumber()
        {
            byte[] response = new byte[9];
            Write(Sgp41Protocol.CreateCommand(Sgp41Command.ReadSerialNumber));
            Thread.Sleep(1);
            Read(response);
            return ((ulong)Sgp41Protocol.ReadWord(response, 0) << 32)
                | ((ulong)Sgp41Protocol.ReadWord(response, 3) << 16)
                | Sgp41Protocol.ReadWord(response, 6);
        }

        /// <summary>
        /// Turns the heater off. Condition the sensor again before the next measurement.
        /// </summary>
        /// <exception cref="IOException">The I2C write failed.</exception>
        public void TurnHeaterOff()
        {
            Write(Sgp41Protocol.CreateCommand(Sgp41Command.TurnHeaterOff));
            Thread.Sleep(1);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_device != null)
            {
                _device.Dispose();
                _device = null;
            }
        }

        private void MeasureRaw(byte[] command, out ushort voc, out ushort nox)
        {
            byte[] response = new byte[6];
            Write(command);
            Thread.Sleep(50);
            Read(response);
            ushort measuredVoc = Sgp41Protocol.ReadWord(response, 0);
            ushort measuredNox = Sgp41Protocol.ReadWord(response, 3);
            voc = measuredVoc;
            nox = measuredNox;
        }

        private void Write(byte[] data)
        {
            if (_device.Write(data).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }
        }

        private void Read(byte[] data)
        {
            if (_device.Read(data).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }
        }
    }
}
