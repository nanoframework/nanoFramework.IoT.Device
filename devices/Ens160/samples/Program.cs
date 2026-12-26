// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using Iot.Device.Ahtxx;
using Iot.Device.Ens160;
using nanoFramework.Hardware.Esp32;
using UnitsNet;

const int I2cBus = 1;

Configuration.SetPinFunction(8, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(9, DeviceFunction.I2C1_CLOCK);

using Aht21 aht = new Aht21(I2cDevice.Create(new I2cConnectionSettings(I2cBus, Aht21.DefaultI2cAddress)));
using Ens160 ens = new Ens160(I2cDevice.Create(new I2cConnectionSettings(I2cBus, Ens160.SecondaryI2cAddress)));

while (true)
{
    aht.GetMeasurements(out Temperature temperature, out RelativeHumidity humidity);
    ens.SetEnvironmentalData(temperature, humidity);

    if (ens.TryReadMeasurement(out AirQualityMeasurement measurement))
    {
        Debug.WriteLine($"Temperature: {temperature.DegreesCelsius:F1} C, humidity: {humidity.Percent:F1} %");
        Debug.WriteLine($"ENS160: {GetNiceValidity(measurement.Validity)}, AQI: {GetNiceAqi(measurement.AirQualityIndex)}, TVOC: {measurement.TotalVolatileOrganicCompounds.PartsPerBillion:F0} ppb, eCO2: {measurement.EquivalentCarbonDioxide.PartsPerMillion:F0} ppm");
    }

    Thread.Sleep(2000);
}

static string GetNiceAqi(AirQualityIndex airQualityIndex)
{
    switch (airQualityIndex)
    {
        case AirQualityIndex.Excellent:
            return "Excellent";
        case AirQualityIndex.Good:
            return "Good";
        case AirQualityIndex.Moderate:
            return "Moderate";
        case AirQualityIndex.Poor:
            return "Poor";
        case AirQualityIndex.Unhealthy:
            return "Unhealthy";
        default:
            return "Undefined";
    }
}

static string GetNiceValidity(SensorValidity validity)
{
    switch (validity)
    {
        case SensorValidity.InitialStartUp:
            return "InitialStartup";
        case SensorValidity.Invalid:
            return "Invalid";
        case SensorValidity.Normal:
            return "Normal";
        case SensorValidity.WarmUp:
            return "WarmUp";
        default:
            return "Undefined";
    }
}