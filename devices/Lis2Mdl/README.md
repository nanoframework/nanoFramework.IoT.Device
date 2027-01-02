# LIS2MDL - Ultra-low-power, high-performance 3-axis digital magnetic sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Lis2Mdl.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Lis2Mdl/)

Some of the applications mentioned by the datasheet:

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

- Tilt-compensated compasses
- Map rotation
- Intelligent power saving for handheld devices
- Gaming and virtual reality input devices

## Documentation

- [Datasheet](https://www.st.com/resource/en/datasheet/lis2mdl.pdf)

## Wiring

Example for a 3.3 V-compatible LIS2MDL breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Breakout connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply/VDDIO | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (physical pin 6) | PB9 |
| SCL | GPIO22 | GP5 (physical pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use 3.3 V pull-ups, select I2C according to the module schematic and use address `0x1E`. Leave unused interrupt outputs unconnected. On Pico and STM32, omit ESP32-specific imports and pin configuration; use the firmware's associated I2C pins and bus. An integrated sensor uses its host board's internal wiring instead.

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C bus you want to use.

```csharp
using Iot.Device.Lis2Mdl;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;

using Lis2Mdl lis2mdlDevice = new(CreateI2cDevice());

while (true)
{
    var tempValue = lis2mdlDevice.Temperature;
    var magFieldValue = lis2mdlDevice.MagneticField;

    Debug.WriteLine($"Temperature: {tempValue.DegreesCelsius:F1}\u00B0C");
    Debug.WriteLine($"Mag. field X: {magFieldValue[0].Milligausses:F3}mG");
    Debug.WriteLine($"Mag. field Y: {magFieldValue[1].Milligausses:F3}mG");
    Debug.WriteLine($"Mag. field Z: {magFieldValue[2].Milligausses:F3}mG");

    Thread.Sleep(1000);
}

I2cDevice CreateI2cDevice()
{
    I2cConnectionSettings settings = new(1, Lis2Mdl.DefaultI2cAddress);
    return I2cDevice.Create(settings);
}

```
