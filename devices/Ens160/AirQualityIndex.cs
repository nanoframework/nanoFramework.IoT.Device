// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Iot.Device.Ens160
{
    /// <summary>
    /// ENS160 air quality index based on the German UBA scale.
    /// </summary>
    public enum AirQualityIndex
    {
        /// <summary>Excellent air quality.</summary>
        Excellent = 1,

        /// <summary>Good air quality.</summary>
        Good = 2,

        /// <summary>Moderate air quality.</summary>
        Moderate = 3,

        /// <summary>Poor air quality.</summary>
        Poor = 4,

        /// <summary>Unhealthy air quality.</summary>
        Unhealthy = 5
    }
}
