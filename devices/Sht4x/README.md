# Sht4x/SHT40/SHT41/SHT45 - Temperature & Humidity Sensor with internal heater

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Sht4x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Sht4x/)

Sht4x is the next generation of Sensirion's temperature and humidity sensors. This project supports SHT40, SHT41, SHT43 and SHT45.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- SHT4X [datasheet](https://sensirion.com/media/documents/33FD6951/662A593A/HT_DS_Datasheet_SHT4x.pdf)

## Wiring

Example for a 3.3 V-compatible SHT4x breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Keep pull-ups at 3.3 V and select the address of the exact SHT4x variant. A bare SHT4x must not be powered at 5 V; use a properly regulated breakout if feeding 5 V VIN. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's I2C pins/bus.

## Usage

### Hardware Required

- Sht4x
- Male/Female Jumper Wires

### Circuit

- SCL - SCL
- SDA - SDA
- VCC - 3.3V for the example above
- GND - GND

### Code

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
I2cConnectionSettings settings = new I2cConnectionSettings(1, (byte)I2cAddress.AddrLow);
I2cDevice device = I2cDevice.Create(settings);

using Sht4X sensor = new(device);
var data = sensor.ReadData(MeasurementMode.NoHeaterHighPrecision);
Debug.WriteLine($"Temperature: {data.Temperature.DegreesCelsius:0.#}\u00B0C");
Debug.WriteLine($"Relative humidity: {data.RelativeHumidity.Percent:0.#}%RH");
}
```