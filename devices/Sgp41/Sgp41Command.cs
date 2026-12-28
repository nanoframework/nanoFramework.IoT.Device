// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Iot.Device.Sgp41
{
    /// <summary>
    /// Commands from the SGP41 datasheet, version 1.0, section 4.7, table 8:
    /// <see href="https://sensirion.com/media/documents/5FE8673C/61E96F50/Sensirion_Gas_Sensors_Datasheet_SGP41.pdf"/>.
    /// </summary>
    internal enum Sgp41Command : ushort
    {
        Condition = 0x2612,
        MeasureRaw = 0x2619,
        SelfTest = 0x280E,
        TurnHeaterOff = 0x3615,
        ReadSerialNumber = 0x3682,
    }
}
