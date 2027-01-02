# Module and Unit 4 Relay - I2C relay

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Relay4.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Relay4/)

Module and Unit 4 Relay are a realys that can be piloted thru I2C. They are available with M5Stack.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

* The 4 Relay Module documentation can be found [here](https://docs.m5stack.com/en/module/4relay)
* The 4 Relay Unit documentation can be found [here](https://docs.m5stack.com/en/unit/4relay)

## Wiring

Example for an external Unit 4 Relay:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Unit connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| GND | Board and unit-supply GND | Board and unit-supply GND | Board and unit-supply GND |
| VCC | Regulated 5 V supply, as specified for the unit | Regulated 5 V supply, as specified for the unit | Regulated 5 V supply, as specified for the unit |
| nanoFramework I2C bus | 1 | 1 (I2C0 in the Pico pinout) | 1 (I2C1) |

Check the unit revision, connector polarity and I2C pull-up voltage; use a bidirectional level shifter if SDA/SCL are pulled up to 5 V. Size the supply for all energized relays. The stackable Module 4 Relay instead uses the M5Stack's internal connector. Use only suitably rated low-voltage loads for a beginner example and keep contact wiring separate from MCU signals. Pico/STM32 do not need the ESP32 hardware package/import or pin-function calls.

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

On STM32, Pico and other non-ESP32 boards, omit ESP32-specific imports/configuration and use the firmware-assigned I2C SDA/SCL pins and bus. This relay does not use SPI or chip select.

```csharp
using Iot.Device.Relay;
using System.Device.I2c;
using System.Threading;

Unit4Relay unit4Relay = new(new I2cDevice(new I2cConnectionSettings(1, Base4Relay.DefaultI2cAddress)));
// This will synchronize the led with the relay
unit4Relay.SynchronizedMode = true;
// Set relay 2, the led 2 should be on
unit4Relay.SetRelay(2, State.On);
// Set back the asyn modo
unit4Relay.SynchronizedMode = false;
// Set relay 1, the led 1 should be off while the relay on
unit4Relay.SetRelay(1, State.On);
// Set led 0 to on, the relay should be off
unit4Relay.SetLed(0, State.On);
```
