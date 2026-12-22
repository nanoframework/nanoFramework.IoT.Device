// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using Iot.Device.Sgp41;
using nanoFramework.Hardware.Esp32;

const int I2cBus = 1;
const int SdaPin = 8;
const int SclPin = 9;

Configuration.SetPinFunction(SdaPin, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(SclPin, DeviceFunction.I2C1_CLOCK);

using Sgp41 sensor = new Sgp41(I2cDevice.Create(new I2cConnectionSettings(I2cBus, Sgp41.DefaultI2cAddress)));
GasIndexAlgorithm vocAlgorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);
GasIndexAlgorithm noxAlgorithm = new GasIndexAlgorithm(GasIndexAlgorithmType.Nox);

Debug.WriteLine("Conditioning SGP41 for approximately 10 seconds...");
sensor.Condition();

Debug.WriteLine("Waiting 45 seconds for the gas index algorithm blackout period...");

int sampleCount = 0;
while (true)
{
    Thread.Sleep(950);
    sensor.MeasureRaw(out ushort voc, out ushort nox);
    int vocIndex = vocAlgorithm.Process(voc);
    int noxIndex = noxAlgorithm.Process(nox);
    sampleCount++;

    if (sampleCount > 46)
    {
        Debug.WriteLine($"SGP41 VOC index: {vocIndex}, NOx index: {noxIndex}");
    }
}
