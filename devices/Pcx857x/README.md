# PCx857x/PCF8574/PCF8575/PCA8574/PCA8575 - NXP/TI GPIO expansion

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Pcx857x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Pcx857x/)

The PCX857X device family provides 8/16-bit, general purpose parallel I/O expansion for I2C SPI applications. These chips provide simple I/O expansion with reduced bus traffic as they don't take command bytes.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

PCX857X devices contain different markings to distinguish features like packaging, bus speed support, and address space.  Please review specific datasheet for more information.

* PCF8574 [datasheet](https://www.nxp.com/docs/en/data-sheet/PCF8574_PCF8574A.pdf)
* PCF8575 [datasheet](https://www.nxp.com/docs/en/data-sheet/PCF8575.pdf)
* PCA8574 [datasheet](https://www.nxp.com/docs/en/data-sheet/PCA8574_PCA8574A.pdf)
* PCA8575 [datasheet](https://www.nxp.com/docs/en/data-sheet/PCA8575.pdf)

## Wiring

Example for a PCF8574/PCF8575 GPIO-expander breakout operated at 3.3 V:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Device connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VDD | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Strap A0-A2 for the configured address and use 3.3 V pull-ups. Keep loads within the expander's current limits and add LED resistors where needed. A 5 V LCD backpack is a different case: use I2C level shifting if its pull-ups are at 5 V. On Pico and STM32, omit ESP32-specific imports and pin configuration; use the firmware's associated I2C pins and bus.

## Usage

```csharp
 // 0x20 is the device address in this example.
var connectionSettings = new I2cConnectionSettings(1, 0x20);
var i2cDevice = I2cDevice.Create(connectionSettings);
var pcf8574 = new Pcf8574(i2cDevice);
```

## Binding Notes

This binding includes an `Pcx857x` abstract base class and derived abstract classes for both 8-bit (`Pcx8574`) and 16-bit (`Pcx8575`) variants.
