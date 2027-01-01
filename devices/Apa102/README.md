# APA102 - Double line transmission integrated control LED

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Apa102.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Apa102/)

APA102 is a intelligent control LED light source that the control circuit and RGB chip are integrated in a package of 5050/2020 components. It internal include 3 groups shift register and Selfdetection sign decoder circuit.

Learn how to connect and exchange data with this device in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html).

Unlike WS2812, APA102 has a clock line in addition to the data line. This allows an SPI peripheral on an ESP32 or another supported MCU to clock the data, rather than relying on precisely timed GPIO pulses.

There are other models like APA107, HD107s, SK9822, etc. The controls are exactly the same.

Model  | SCLK   | PWM
-------|--------|--------
APA102 | 20 MHz | 20 kHz
APA107 | 30 MHz | 9 kHz  
HD107s | 40 MHz | 27 kHz
SK9822 | 15 MHz | 4.7 kHz

## Documentation

- [APA102](https://cdn.instructables.com/ORIG/FC0/UYH5/IOA9KN8K/FC0UYH5IOA9KN8K.pdf)
- [SK9822](https://cdn.instructables.com/ORIG/F66/Q8GE/IOA9KN8U/F66Q8GEIOA9KN8U.pdf)
- [Compare](https://www.instructables.com/id/Compare-SK6822-WS2813-APA102-SK9822/) SK6822 WS2813 APA102 SK9822 LED
- [Difference](https://www.rose-lighting.com/the-difference-of-hd107s-apa107-sk9822led/) between APA102, APA107,HD107s and SK9822

## Wiring

Example for a 5 V APA102 strip, using a suitable 3.3 V-to-5 V logic buffer on both control lines:

| Strip connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| DI (data input) | GPIO21 (MOSI), via buffer | GP19 (pin 25, MOSI), via buffer | PE6 (MOSI), via buffer |
| CI (clock input) | GPIO23 (SCK), via buffer | GP18 (pin 24, SCK), via buffer | PE2 (SCK), via buffer |
| GND | Board and strip-supply GND | Board and strip-supply GND | Board and strip-supply GND |
| 5 V | Separate regulated 5 V supply | Separate regulated 5 V supply | Separate regulated 5 V supply |
| nanoFramework SPI bus | 1 | 1 (SPI0 in the Pico pinout) | 4 (SPI4) |

Connect to the strip's input end, following its arrows. Size the supply/wiring for the total LED current and provide the manufacturer's recommended decoupling and power injection. Do not power a strip from GPIOs. APA102 has no MISO or chip-select input; use `-1` for chip select. On Pico/STM32, omit ESP32-specific imports/configuration and use the firmware's SPI pins and bus.

## Usage

**Important**: make sure you properly setup the SPI pins especially for ESP32 before creating the `SpiDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the SPI GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(22, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(23, DeviceFunction.SPI1_CLOCK);
// APA102 does not use a chip-select line.
```

On STM32, Raspberry Pi Pico and other non-ESP32 boards, the `nanoFramework.Hardware.Esp32` package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the SPI pins and bus number assigned by your board's firmware, and select an appropriate chip-select pin if required.

Here is an example how to use the APA102:

```csharp
using System;
using System.Device.Spi;
using System.Drawing;
using System.Threading;
using Iot.Device.Apa102;

var random = new Random();

using SpiDevice spiDevice = SpiDevice.Create(new SpiConnectionSettings(1, -1)
{
    ClockFrequency = 20_000_000,
    DataFlow = DataFlow.MsbFirst,
    Mode = SpiMode.Mode0 // ensure data is ready at clock rising edge
});
using Apa102 apa102 = new Apa102(spiDevice, 16);

while (true)
{
    for (var i = 0; i < apa102.Pixels.Length; i++)
    {
        apa102.Pixels[i] = Color.FromArgb(255, random.Next(256), random.Next(256), random.Next(256));
    }

    apa102.Flush();
    Thread.Sleep(1000);
}
```
