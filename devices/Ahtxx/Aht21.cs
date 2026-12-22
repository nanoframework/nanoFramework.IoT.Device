// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Device.I2c;

namespace Iot.Device.Ahtxx
{
    /// <summary>
    /// AHT21 temperature and humidity sensor binding.
    /// </summary>
    public class Aht21 : AhtBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Aht21"/> class.
        /// </summary>
        /// <param name="i2cDevice">I2C bus.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="i2cDevice"/> is null.</exception>
        /// <exception cref="System.InvalidOperationException">The sensor is not calibrated after initialization.</exception>
        public Aht21(I2cDevice i2cDevice)
            : base(i2cDevice, 0xBE)
        {
        }
    }
}
