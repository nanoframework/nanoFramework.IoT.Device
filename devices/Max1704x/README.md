# MAX1704x/MAX17043/MAX17044/MAX17048/MAX17049 - Battery gauge

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Max1704x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Max1704x/)

Library designed for controlling MAX1704x IC.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Functions

The binding supports all functionalities for MAX1704x family. Implemented based on [SparkFun implementation](https://github.com/sparkfun/SparkFun_MAX1704x_Fuel_Gauge_Arduino_Library/blob/main/src/SparkFun_MAX1704x_Fuel_Gauge_Arduino_Library.cpp).

## Classes

* Max17043 - class for MAX17043
* Max17044 - class for MAX17044
* Max17048 - class for MAX17048
* Max17049 - class for MAX17049
* Max1704x - base class for all max IC

## Wiring

Example for a MAX1704x battery-gauge breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Breakout connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| GND | Board and battery negative | Board and battery negative | Board and battery negative |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| I2C pull-up supply | 3.3 V | 3V3(OUT) | 3.3 V |
| nanoFramework I2C bus | 1 | 1 | 1 |

Connect battery positive and any separate gauge supply to the terminals specified by your module. MAX17043/48 and MAX17044/49 target different cell configurations; do not interchange their battery wiring or exceed their limits. Verify that SDA/SCL are pulled up to 3.3 V, not the battery voltage, and do not connect a battery directly to MCU power/GPIO pins. On Pico and STM32, omit ESP32-specific imports/configuration and use the firmware's I2C pins/bus.

## Usage

```csharp
// Make sure your pins are configured correctly especially for ESp32
var i2cDevice = I2cDevice.Create(new I2cConnectionSettings(1, Max1704X.DefaultAddress));
var max = new Max17048(i2cDevice);
Console.WriteLine($"Voltage: {max.BatteryVoltage.Volts} V");
Console.WriteLine($"Percent: {max.BatteryPercent.Percent} %");
```

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`.
```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```
