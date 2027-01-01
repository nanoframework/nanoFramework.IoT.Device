# Ws28xx/WS2812B/WS2815B/WS2808/SK6812/Neo pixel using SPI - LED drivers

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ws28xx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ws28xx/)

This binding uses SPI to generate the data signal for compatible addressable LED strips and matrices. For an ESP32-specific alternative using RMT, see [Ws28xx.Esp32](../Ws28xx.Esp32/README.md).

> **WS2808 limitation:** The SPI `Ws2808` implementation currently sends raw RGB bytes without the required pulse encoding and reset interval. Do not use it to drive WS2808 LEDs. On ESP32, use the [RMT-based WS2808 driver](../Ws28xx.Esp32/README.md) instead.

Learn how to connect and exchange data with this device in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html).

To see how to use the binding in code, see the [sample](samples/Program.cs).

## Documentation

* WS2812B: [Datasheet](https://cdn-shop.adafruit.com/datasheets/WS2812B.pdf)
* WS2815B: [Datasheet](http://www.world-semi.com/DownLoadFile/138)
* WS2808: [Datasheet](https://datasheetspdf.com/pdf-file/806051/Worldsemi/WS2801/1)
* SK6812: [Datasheet](https://cdn-shop.adafruit.com/product-files/2757/p2757_SK6812RGBW_REV01.pdf)
* [Neo pixels guide](https://learn.adafruit.com/adafruit-neopixel-uberguide)
* [Neo pixels x8 stick](https://www.adafruit.com/product/1426)

## Board

### WS2812B

![image](./WS2812B.png)



## Wiring

The following wiring is for a WS2812B strip and the ESP32 SPI bus used in the example:

| LED strip connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| DIN (data input), via suitable logic-level shifter | GPIO23 (MOSI) | GP19 (pin 25, MOSI) | PE6 (MOSI) |
| 5V / VCC | Rated regulated 5 V supply | Rated regulated 5 V supply | Rated regulated 5 V supply |
| GND | Supply and board GND | Supply and board GND | Supply and board GND |
| nanoFramework SPI bus | 2 | 1 (SPI0) | 4 (SPI4) |

Connect to the strip's **input** end, following its direction arrows. Do not connect MOSI to DOUT. The LEDs do not use SPI clock, MISO, or chip select; leave these signals disconnected from the strip. The example still configures the ESP32 SPI clock and MISO pins for the SPI peripheral.

Check the voltage and wiring requirements for your exact strip; other supported models can require a different supply voltage. Do not power a strip from a GPIO pin. Use a common ground with an external supply, and do not connect its 5 V output to an ESP32 GPIO. If the strip requires a higher data voltage than the board provides, use a logic-level shifter suitable for the LED data rate. See the [NeoPixel guide](https://learn.adafruit.com/adafruit-neopixel-uberguide) for power sizing and recommended data-line resistors and supply capacitors.

## Usage

Install `nanoFramework.Iot.Device.Ws28xx` and, for the ESP32 pin configuration below, `nanoFramework.Hardware.Esp32`. On STM32, Raspberry Pi Pico and other non-ESP32 boards, the ESP32 package and pin configuration are not needed: omit the ESP32 namespace import and `Configuration.SetPinFunction` calls, and use the SPI pins and bus number assigned by your board's firmware. This SPI bus should be dedicated to the LEDs, since they have no chip select to ignore other transfers.

```csharp
using System.Device.Spi;
using System.Drawing;
using System.Threading;
using Iot.Device.Ws28xx;
using nanoFramework.Hardware.Esp32;

// Configure the count of pixels
const int Count = 8;

// Must specify pin functions on ESP32
Configuration.SetPinFunction(23, DeviceFunction.SPI2_MOSI);
Configuration.SetPinFunction(19, DeviceFunction.SPI2_MISO);
Configuration.SetPinFunction(18, DeviceFunction.SPI2_CLOCK);

// No chip select is used by the LED strip.
SpiConnectionSettings settings = new SpiConnectionSettings(2, -1)
{
    ClockFrequency = 2_400_000,
    Mode = SpiMode.Mode0,
    DataBitLength = 8
};
using SpiDevice spi = SpiDevice.Create(settings);

Ws28xx neo = new Ws2812b(spi, Count);

while (true)
{
    Rainbow(neo, Count);
    Thread.Sleep(100);
}

void Rainbow(Ws28xx neo, int count, int iterations = 1)
{
    BitmapImage img = neo.Image;
    for (var i = 0; i < 255 * iterations; i++)
    {
        for (var j = 0; j < count; j++)
        {
            img.SetPixel(j, 0, Wheel((i + j) & 255));
        }

        neo.Update();
        Thread.Sleep(20);
    }
}

Color Wheel(int position)
{
    if (position < 85)
    {
        return Color.FromArgb(position * 3, 255 - position * 3, 0);
    }
    else if (position < 170)
    {
        position -= 85;
        return Color.FromArgb(255 - position * 3, 0, position * 3);
    }
    else
    {
        position -= 170;
        return Color.FromArgb(0, position * 3, 255 - position * 3);
    }
}
```

Use the driver class matching your LEDs. Changes to `neo.Image` are sent to the strip only when `neo.Update()` is called.
