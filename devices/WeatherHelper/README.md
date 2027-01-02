# Iot.Device.WeatherHelper

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Common.WeatherHelper.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Common.WeatherHelper/)

`Iot.Device.Common.WeatherHelper` calculates weather-related quantities from sensor readings: dew point, heat index, vapor pressure, altitude and sea-level pressure. It uses nanoFramework `UnitsNet` quantities so input and output units are explicit.

The helper performs calculations only; it does not read sensors or require wiring. See [Bmxx80](https://github.com/nanoframework/nanoFramework.IoT.Device/blob/main/devices/Bmxx80/README.md) for an example using temperature and pressure measurements from a sensor.

## Usage

Install `nanoFramework.Iot.Device.Common.WeatherHelper` in your .NET nanoFramework application. Its dependencies include the nanoFramework `UnitsNet` temperature, relative humidity, pressure and length packages. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using Iot.Device.Common;
using System.Diagnostics;
using UnitsNet;

Temperature temperature = Temperature.FromDegreesCelsius(25);
RelativeHumidity humidity = RelativeHumidity.FromPercent(60);
Pressure pressure = Pressure.FromHectopascals(1000);

Temperature dewPoint = WeatherHelper.CalculateDewPoint(temperature, humidity);
Length altitude = WeatherHelper.CalculateAltitude(
    pressure, WeatherHelper.MeanSeaLevel, temperature);

Debug.WriteLine($"Dew point: {dewPoint.DegreesCelsius} C");
Debug.WriteLine($"Estimated altitude: {altitude.Meters} m");
```

Replace the example inputs with your sensor readings.

## Notes

- Relative humidity is expressed as a percentage: use `60`, not `0.60`, for 60%. Dew-point calculations require positive humidity and pressure inputs must be positive.
- `MeanSeaLevel` is the standard reference pressure of 101325 Pa. For better altitude estimates, supply the local sea-level pressure instead; weather changes affect the result.
- These are estimates based on atmospheric formulas, not sensor calibration or a substitute for observing each formula's valid temperature/humidity range.
