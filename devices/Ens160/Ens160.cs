// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using System.IO;
using System.Threading;
using UnitsNet;

namespace Iot.Device.Ens160
{
    /// <summary>
    /// ENS160 indoor air quality sensor, connected over I2C.
    /// </summary>
    public class Ens160 : IDisposable
    {
        /// <summary>
        /// I2C address when the address pin is low.
        /// </summary>
        public const int DefaultI2cAddress = 0x52;

        /// <summary>
        /// I2C address when the address pin is high.
        /// </summary>
        public const int SecondaryI2cAddress = 0x53;

        private I2cDevice _device;

        /// <summary>
        /// Initializes a new instance of the <see cref="Ens160"/> class and starts standard measurement mode.
        /// </summary>
        /// <param name="device">I2C device for the sensor.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The I2C device does not identify as an ENS160.</exception>
        /// <exception cref="IOException">An I2C transfer failed during initialization.</exception>
        public Ens160(I2cDevice device)
        {
            _device = device ?? throw new ArgumentNullException();
            byte[] id = new byte[2];
            if (_device.WriteRead(new byte[] { 0x00 }, id).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }

            if (id[0] != 0x60 || id[1] != 0x01)
            {
                throw new InvalidOperationException();
            }

            if (_device.Write(new byte[] { 0x10, 0x02 }).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }

            Thread.Sleep(20);
        }

        /// <summary>
        /// Sets the ambient temperature and humidity used for gas measurement compensation.
        /// </summary>
        /// <param name="temperature">Ambient temperature, from -40 to 85 degrees Celsius.</param>
        /// <param name="humidity">Relative humidity, from 0 to 100 percent.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Temperature or humidity is outside its permitted range or is not a number.
        /// </exception>
        /// <exception cref="IOException">An I2C transfer failed while setting environmental data.</exception>
        public void SetEnvironmentalData(Temperature temperature, RelativeHumidity humidity)
        {
            double celsius = temperature.DegreesCelsius;
            double percent = humidity.Percent;
            if (!(celsius >= -40 && celsius <= 85))
            {
                throw new ArgumentOutOfRangeException();
            }

            if (!(percent >= 0 && percent <= 100))
            {
                throw new ArgumentOutOfRangeException();
            }

            int rawTemperature = (int)(((celsius + 273.15) * 64) + 0.5);
            int rawHumidity = (int)((percent * 512) + 0.5);
            if (_device.Write(new byte[]
            {
                0x13,
                (byte)rawTemperature,
                (byte)(rawTemperature >> 8),
                (byte)rawHumidity,
                (byte)(rawHumidity >> 8)
            }).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }
        }

        /// <summary>
        /// Attempts to read a new set of air quality values.
        /// </summary>
        /// <param name="measurement">The new values, including their validity state.</param>
        /// <returns>True when new data is available; otherwise false.</returns>
        /// <exception cref="InvalidOperationException">The sensor reports an operating mode error.</exception>
        /// <exception cref="IOException">An I2C transfer failed while reading measurement data.</exception>
        public bool TryReadMeasurement(out AirQualityMeasurement measurement)
        {
            byte[] status = new byte[1];
            if (_device.WriteRead(new byte[] { 0x20 }, status).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }

            if ((status[0] & 0x40) != 0)
            {
                throw new InvalidOperationException();
            }

            if ((status[0] & 0x02) == 0)
            {
                measurement = default(AirQualityMeasurement);
                return false;
            }

            byte[] data = new byte[5];
            if (_device.WriteRead(new byte[] { 0x21 }, data).Status != I2cTransferStatus.FullTransfer)
            {
                throw new IOException();
            }

            measurement = new AirQualityMeasurement(
                (SensorValidity)((status[0] >> 2) & 0x03),
                (AirQualityIndex)(data[0] & 0x07),
                VolumeConcentration.FromPartsPerBillion(data[1] | (data[2] << 8)),
                VolumeConcentration.FromPartsPerMillion(data[3] | (data[4] << 8)));
            return true;
        }

        /// <inheritdoc cref="IDisposable" />
        public void Dispose()
        {
            if (_device != null)
            {
                _device.Dispose();
                _device = null;
            }
        }
    }
}
