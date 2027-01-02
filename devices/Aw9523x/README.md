# AW9523X - I2C GPIO and LED controller

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Aw9523x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Aw9523x/)

AW9523X is a generic 16-channel I2C GPIO expander and LED controller. This binding intentionally exposes generic register and port operations so it can be used on any AW9523X-based board.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- [AW9523X datasheet](https://www.awinic.com/en/searchAll?keyword=AW9523)
- M5Stack CoreS3 [reference implementation](https://github.com/m5stack/M5Unified/blob/master/src/utility/Power_Class.cpp) (Power class)

## Wiring

CoreS3 doesn't need any wiring.
Example for an external AW9523X breakout, not the CoreS3's internally wired expander:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Device connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VDD | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use 3.3 V pull-ups, set the address straps and hold reset inactive. Connect LEDs with the current-control circuit specified by the module. Pico and STM32 do not need ESP32-specific imports or pin configuration; use their firmware's I2C pins and bus. Do not copy CoreS3 power-control bit assignments to an unrelated breakout.

## Usage

```csharp
using System.Device.I2c;
using Iot.Device.Aw9523x;

I2cDevice i2c = I2cDevice.Create(new I2cConnectionSettings(1, Aw9523x.DefaultI2cAddress));
Aw9523x aw9523 = new Aw9523x(i2c);

byte chipId = aw9523.ChipId;
```

### Generic port access

```csharp
// Configure all pins on port 0 as outputs
aw9523.WriteDirectionPort(Port.Port0, 0x00);

// Set bit 1 on output port 0
aw9523.SetOutputBits(Port.Port0, OutputMask.PortBit1);

// Read current input state on port 1
byte inputs = aw9523.ReadInputPort(Port.Port1);
```

### CoreS3 usage pattern

On CoreS3, board-level functions are wired through AW9523X output bits. You can apply the same policy used by M5Unified in the application/sample layer:

```csharp
const OutputMask coreS3BusEn = OutputMask.PortBit1;
const OutputMask coreS3UsbOtgEn = OutputMask.PortBit5;
const OutputMask coreS3BoostEn = OutputMask.PortBit7;

// Enable internal bus power
aw9523.SetOutputBits(Port.Port0, coreS3BusEn);
aw9523.SetOutputBits(Port.Port1, coreS3BoostEn);

// Enable USB OTG output
aw9523.SetOutputBits(Port.Port0, coreS3UsbOtgEn);
aw9523.SetOutputBits(Port.Port1, coreS3BoostEn);
```
