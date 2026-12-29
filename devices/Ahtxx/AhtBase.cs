// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using System.Device.Model;
using System.Threading;
using UnitsNet;

namespace Iot.Device.Ahtxx
{
    /// <summary>
    ///  Base class for common functions of the AHT10/15/20/21 sensors.
    /// </summary>
    [Interface("AHTxx temperature and humidity sensor")]
    public abstract class AhtBase : IDisposable
    {
        /// <summary>
        /// Address of AHT10/15/20/21 device (0x38). This address is fixed and cannot be changed.
        /// This implies that only one device can be attached to a single I2C bus at a time.
        /// </summary>
        public const int DefaultI2cAddress = 0x38;

        private readonly byte _initCommand;
        private I2cDevice _i2cDevice;
        private double _temperature;
        private double _humidity;

        /// <summary>
        /// Initializes a new instance of the <see cref="AhtBase" /> class for a sensor connected through I2C interface.
        /// </summary>
        /// <param name="i2cDevice">Reference to the initialized I2C interface device.</param>
        /// <param name="initCommand">Type specific command for device initialization.</param>
        /// <exception cref="ArgumentNullException"><paramref name="i2cDevice"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The sensor is not calibrated after initialization.</exception>
        public AhtBase(I2cDevice i2cDevice, byte initCommand)
        {
            _i2cDevice = i2cDevice ?? throw new ArgumentNullException();
            _initCommand = initCommand;

            // even if not clearly stated in datasheet, start with a software reset to assure clear start conditions
            SoftReset();

            // check whether the device indicates the need for a calibration cycle
            // and perform calibration if indicated ==> c.f. datasheet, version 1.1, ch. 5.4
            if (!IsCalibrated())
            {
                Initialize();
                if (!IsCalibrated())
                {
                    throw new InvalidOperationException();
                }
            }
        }

        /// <summary>
        /// Gets the current temperature reading from the sensor.
        /// Reading the temperature takes at least 80 ms.
        /// </summary>
        /// <returns>Temperature reading.</returns>
        /// <exception cref="TimeoutException">The sensor remained busy after a measurement.</exception>
        [Telemetry("Temperature")]
        public Temperature GetTemperature()
        {
            Measure();
            return Temperature.FromDegreesCelsius(_temperature);
        }

        /// <summary>
        /// Gets the current relative humidity reading from the sensor.
        /// Reading the humidity takes at least 80 ms.
        /// </summary>
        /// <returns>Relative humidity reading.</returns>
        /// <exception cref="TimeoutException">The sensor remained busy after a measurement.</exception>
        [Telemetry("Humidity")]
        public RelativeHumidity GetHumidity()
        {
            Measure();
            return RelativeHumidity.FromPercent(_humidity);
        }

        /// <summary>
        /// Gets temperature and relative humidity from the same measurement.
        /// </summary>
        /// <param name="temperature">Measured temperature.</param>
        /// <param name="humidity">Measured relative humidity.</param>
        /// <exception cref="TimeoutException">The sensor remained busy after a measurement.</exception>
        public void GetMeasurements(out Temperature temperature, out RelativeHumidity humidity)
        {
            Measure();
            temperature = Temperature.FromDegreesCelsius(_temperature);
            humidity = RelativeHumidity.FromPercent(_humidity);
        }

        /// <summary>
        /// Perform sequence to retrieve current readings from device.
        /// </summary>
        private void Measure()
        {
            Span<byte> buffer = new byte[3]
            {
                // command parameters c.f. datasheet, version 1.1, ch. 5.4
                (byte)CommonCommand.Measure,
                0x33,
                0x00
            };

            _i2cDevice.Write(buffer);

            // According to the datasheet the measurement takes 80 ms and completion is indicated by the status bit.
            Thread.Sleep(80);
            int attempts = 0;
            while (IsBusy())
            {
                if (++attempts >= 100)
                {
                    throw new TimeoutException();
                }

                Thread.Sleep(10);
            }

            Span<byte> buffer2 = new byte[6];
            _i2cDevice.Read(buffer2);

            // data format: 20 bit humidity, 20 bit temperature
            // 7               0 7              0 7             4           0 7          0 7         0
            // [humidity 19..12] [humidity 11..4] [humidity 3..0|temp 19..16] [temp 15..8] [temp 7..0]
            // c.f. datasheet ch. 5.4.5
            int rawHumidity = (buffer2[1] << 12) | (buffer2[2] << 4) | (buffer2[3] >> 4);
            int rawTemperature = ((buffer2[3] & 0xF) << 16) | (buffer2[4] << 8) | buffer2[5];

            // RH[%] = Hraw / 2^20 * 100%, c.f. datasheet ch. 6.1
            _humidity = (rawHumidity * 100.0) / 0x100000;

            // T[°C] = Traw / 2^20 * 200 - 50, c.f. datasheet ch. 6.1
            _temperature = ((rawTemperature * 200.0) / 0x100000) - 50;
        }

        /// <summary>
        /// Perform soft reset command sequence.
        /// </summary>
        private void SoftReset()
        {
            _i2cDevice.WriteByte((byte)CommonCommand.SoftReset);

            // reset requires 20ms at most, c.f. datasheet version 1.1, ch. 5.5
            Thread.Sleep(20);
        }

        /// <summary>
        /// Perform initialization (calibration) command sequence.
        /// </summary>
        private void Initialize()
        {
            Span<byte> buffer = new byte[3]
            {
                _initCommand,
                0x08, // command parameters c.f. datasheet, version 1.1, ch. 5.4
                0x00
            };

            _i2cDevice.Write(buffer);

            // wait 10ms c.f. datasheet, version 1.1, ch. 5.4
            Thread.Sleep(10);
        }

        private byte GetStatus()
        {
            _i2cDevice.WriteByte(0x71);

            // without this delay the reading the status fails often.
            Thread.Sleep(10);
            return _i2cDevice.ReadByte();
        }

        private bool IsBusy() => (GetStatus() & (byte)StatusBit.Busy) == (byte)StatusBit.Busy;

        private bool IsCalibrated() => (GetStatus() & (byte)StatusBit.Calibrated) == (byte)StatusBit.Calibrated;

        /// <inheritdoc cref="IDisposable" />
        public void Dispose()
        {
            if (_i2cDevice != null)
            {
                _i2cDevice?.Dispose();
                _i2cDevice = null;
            }
        }

        // datasheet version 1.1, table 10
        [Flags]
        private enum StatusBit : byte
        {
            Calibrated = 0b0000_1000,
            Busy = 0b1000_0000
        }

        private enum CommonCommand : byte
        {
            SoftReset = 0b1011_1010,
            Measure = 0b1010_1100
        }
    }
}
