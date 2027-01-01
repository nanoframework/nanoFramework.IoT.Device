# MCP9808 - Digital Temperature Sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mcp9808.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mcp9808/)

Microchip Technology Inc.’s MCP9808 digital temperature sensor converts temperatures between -20°C and +100°C to a digital word with ±0.25°C/±0.5°C (typical/maximum) accuracy

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- You can find the datasheet [here](http://ww1.microchip.com/downloads/en/DeviceDoc/25095A.pdf)

## Wiring

Example for a MCP9808 module at 3.3 V:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VDD | 3.3 V | 3V3(OUT) | 3.3 V |
| GND, A0-A2 | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

The all-low address straps select `0x18`. Keep I2C pull-ups at 3.3 V; ALERT is optional for polling. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's I2C pins/bus.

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

### Hardware Required

- MCP9808
- Male/Female Jumper Wires

### Circuit

- SCL - SCL
- SDA - SDA
- VCC - 3.3V for the example above
- GND - GND

### Code

```csharp
I2cConnectionSettings settings = new I2cConnectionSettings(1, Mcp9808.DefaultI2cAddress);
I2cDevice device = I2cDevice.Create(settings);

using(Mcp9808 sensor = new Mcp9808(device))
{
    while (true)
    {
        Debug.WriteLine($"Temperature: {sensor.Temperature.Celsius} ℃");
        Debug.WriteLine();

        Thread.Sleep(1000);
    }
}
```
