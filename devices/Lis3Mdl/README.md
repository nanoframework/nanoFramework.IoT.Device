# LIS3MDL - three-axis digital magnetometer

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Lis3Mdl.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Lis3Mdl/)

The LIS3MDL is a low-power, high-performance magnetic sensor with selectable full-scale ranges from plus or minus 4 gauss to plus or minus 16 gauss. It is included on boards such as the ST B-L475E-IOT01A Discovery kit.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- [LIS3MDL datasheet](https://www.st.com/resource/en/datasheet/lis3mdl.pdf)
- [B-L475E-IOT01A Discovery kit](https://www.st.com/en/evaluation-tools/b-l475e-iot01a.html)

## Wiring

Example for a 3.3 V-compatible external LIS3MDL breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Breakout connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply/VDDIO | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (physical pin 6) | PB9 |
| SCL | GPIO22 | GP5 (physical pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Hold CS high for I2C, use 3.3 V pull-ups and strap SDO/SA1 for the address selected in code (`0x1C` or `0x1E`). The on-board B-L475E-IOT01A sensor uses its internal sensor bus instead. On Pico and STM32, omit ESP32-specific imports and pin configuration; use the firmware's associated I2C pins and bus.

## Usage

The on-board LIS3MDL on the B-L475E-IOT01A uses address `0x1E`, exposed as `SecondaryI2cAddress`. It is connected to the board's sensor I2C bus. The sample uses bus 2; adjust the bus number if your firmware maps that peripheral differently.

External LIS3MDL modules commonly use address `0x1C`, exposed as `DefaultI2cAddress`. For ESP32 targets, configure the selected I2C pins before creating the device.

```csharp
using Iot.Device.Lis3Mdl;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;

I2cConnectionSettings settings = new(2, Lis3Mdl.SecondaryI2cAddress);
using Lis3Mdl sensor = new(I2cDevice.Create(settings));

sensor.MagneticInductionScale = MagneticInductionScale.Scale04G;
sensor.DataRate = DataRate.Rate10Hz;

while (true)
{
    var field = sensor.MagneticField;
    Debug.WriteLine($"X: {field.X:F2} mG, Y: {field.Y:F2} mG, Z: {field.Z:F2} mG");
    Debug.WriteLine($"Temperature: {sensor.Temperature.DegreesCelsius:F1} C");
    Thread.Sleep(1000);
}
```

`MagneticField` returns a `Vector3` whose components are measured in milligauss. `MagneticFieldX`, `MagneticFieldY`, and `MagneticFieldZ` return UnitsNet values. The driver also exposes continuous, single-shot, and power-down operation modes, four performance modes, and output rates from 0.625 Hz to 1000 Hz.
