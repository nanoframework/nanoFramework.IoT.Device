# ADXL343 - Accelerometer

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Adxl343.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Adxl343/)

ADXL343 is a small, thin, low power, 3-axis accelerometer with high resolution (13-bit) measurement at up to ±16g.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

In [English](https://www.analog.com/media/en/technical-documentation/data-sheets/adxl343.pdf)

## Wiring

Example for a 3.3 V ADXL343 breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Device connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC/VDDIO | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (physical pin 6) | PB9 |
| SCL | GPIO22 | GP5 (physical pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use 3.3 V I2C pull-ups. Hold CS high for I2C and connect SDO to GND for address `0x53`, or to VDDIO for `0x1D`. Leave unused interrupt outputs unconnected. On Pico and STM32, omit the ESP32 hardware package/import and `Configuration.SetPinFunction` calls; use the firmware's associated I2C pins and bus.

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

Here is the basic usage:

```csharp
var i2c = new(new I2cConnectionSettings(I2cBusId, I2cAddr));

Adxl343 sensor = new Adxl343(i2c, GravityRange.Range16);

Debug.WriteLine("Testing Vector...");

Vector3 v = new Vector3();

while (true)
{
    if (sensor.TryGetAcceleration(ref v))
    {
        Debug.WriteLine("Get Vector Successful");
        Debug.WriteLine($"X = 0x{v.X}, Y = 0x{v.Y}, Z = 0x{v.Z}");
    }
    Thread.Sleep(1000);
}
```

Also you'll find a lot of functions which will allow you to have a very detailed and precise way to setup the sensor.
