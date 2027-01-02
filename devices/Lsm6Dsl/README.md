# LSM6DSL - three-axis accelerometer and gyroscope

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Lsm6Dsl.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Lsm6Dsl/)

The LSM6DSL is a low-power six-axis inertial measurement unit combining a three-axis accelerometer and a three-axis gyroscope. It is included on boards such as the ST B-L475E-IOT01A Discovery kit.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- [LSM6DSL datasheet](https://www.st.com/resource/en/datasheet/lsm6dsl.pdf)
- [B-L475E-IOT01A Discovery kit](https://www.st.com/en/evaluation-tools/b-l475e-iot01a.html)

## Wiring

Example for a 3.3 V-compatible external LSM6DSL breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Breakout connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply/VDDIO | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (physical pin 6) | PB9 |
| SCL | GPIO22 | GP5 (physical pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Hold CS high for I2C, use 3.3 V pull-ups and strap SDO/SA0 for the configured address (`0x6A` or `0x6B`). The B-L475E-IOT01A's integrated sensor uses its internal bus instead. On Pico and STM32, omit ESP32-specific imports and pin configuration; use the firmware's associated I2C pins and bus.

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

The on-board LSM6DSL on the B-L475E-IOT01A uses address `0x6A` and the board's sensor I2C bus. The sample uses bus 2; adjust the bus number if your firmware maps that peripheral differently.

```csharp
using Iot.Device.Lsm6Dsl;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;

I2cConnectionSettings settings = new(2, Lsm6Dsl.DefaultI2cAddress);
using Lsm6Dsl sensor = new(I2cDevice.Create(settings));

sensor.AccelerationScale = AccelerationScale.Scale02G;
sensor.AngularRateScale = AngularRateScale.Scale0250Dps;

while (true)
{
    var acceleration = sensor.Acceleration;
    var angularRate = sensor.AngularRate;
    Debug.WriteLine($"Acceleration: X={acceleration.X:F3} g, Y={acceleration.Y:F3} g, Z={acceleration.Z:F3} g");
    Debug.WriteLine($"Angular rate: X={angularRate.X:F2} dps, Y={angularRate.Y:F2} dps, Z={angularRate.Z:F2} dps");
    Debug.WriteLine($"Temperature: {sensor.Temperature.DegreesCelsius:F1} C");
    Thread.Sleep(1000);
}
```

The driver supports accelerometer ranges from plus or minus 2 g to plus or minus 16 g, gyroscope ranges from plus or minus 125 dps to plus or minus 2000 dps, independent output data rates, data-ready status, and internal temperature.
