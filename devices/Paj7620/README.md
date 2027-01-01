# PAJ7620U2 gesture sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Paj7620.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Paj7620/)

`Iot.Device.Paj7620` is a .NET nanoFramework binding for the PixArt PAJ7620U2 gesture sensor.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Features

- I2C communication (`0x73` default address)
- Device ID validation during initialization
- Seeed-compatible initialization sequence
- Gesture decoding for:
  - Up, Down, Left, Right
  - Forward, Backward
  - Clockwise, CounterClockwise
  - Wave

## Wiring

Example for a PAJ7620U2 breakout specified for 3.3 V power and logic (not a bare sensor):

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Breakout connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use 3.3 V pull-ups and address `0x73`. Leave the sensing window unobstructed; an unused interrupt output can remain unconnected. Update the sample pins/bus to match the selected column. On Pico and STM32, omit ESP32-specific imports and pin configuration.

## Usage

Create `Paj7620`, call `Initialize()`, then poll `TryReadGesture(...)`.

```csharp
using Iot.Device.Paj7620;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using nanoFramework.Hardware.Esp32;

Configuration.SetPinFunction(Gpio.IO05, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(Gpio.IO06, DeviceFunction.I2C1_CLOCK);

I2cConnectionSettings settings = new(1, Paj7620.DefaultI2CAddress);

using (Paj7620 sensor = new(I2cDevice.Create(settings)))
{
    sensor.GestureDebounceMilliseconds = 500;

    sensor.Initialize();
    Debug.WriteLine("PAJ7620 initialized.");

    while (true)
    {
        if (sensor.TryReadGesture(out Gesture gesture))
        {
            Debug.WriteLine($"Gesture: {gesture}");
        }

        Thread.Sleep(50);
    }
}
```

See [samples](samples) for a complete sample application.

## Gesture mapping

The driver maps gesture result bitfields to the enum `Gesture` as follows:

- `0x0001` -> `Up`
- `0x0002` -> `Down`
- `0x0004` -> `Left`
- `0x0008` -> `Right`
- `0x0010` -> `Forward`
- `0x0020` -> `Backward`
- `0x0040` -> `Clockwise`
- `0x0080` -> `CounterClockwise`
- `0x0100` -> `Wave`

## Notes

- The sensor requires successful `Initialize()` before reads.
- There is a default 500 ms debounce period after each detected gesture. This can be adjusted at runtime using `sensor.GestureDebounceMilliseconds`.
- Polling intervals between 20 ms and 100 ms are commonly stable in practice.
- Reliable detection depends on distance, hand speed, and ambient conditions.
- The sample uses I2C pins 5 (SDA) and 6 (SCL) on ESP32. Adjust pin configuration as needed for your board and wiring.
