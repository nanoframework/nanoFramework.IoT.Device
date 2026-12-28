// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Iot.Device.Ens160
{
    /// <summary>
    /// ENS160 measurement validity state.
    /// </summary>
    public enum SensorValidity
    {
        /// <summary>Normal operation.</summary>
        Normal = 0,

        /// <summary>Warm-up after a mode change.</summary>
        WarmUp = 1,

        /// <summary>Initial start-up and sensor conditioning.</summary>
        InitialStartUp = 2,

        /// <summary>Output is invalid.</summary>
        Invalid = 3
    }
}
