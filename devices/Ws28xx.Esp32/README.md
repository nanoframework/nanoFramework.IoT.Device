# Ws28xx/WS2812B/WS2815B/WS2808/SK6812/Neo pixel for ESP32 using RMT - LED drivers

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ws28xx.Esp32.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ws28xx.Esp32/)

This binding allows you to update the RGB LEDs on Ws28xx, SK6812 and based strips and matrices.

Learn about this binding's technologies in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html) and [ESP32 RMT samples](https://docs.nanoframework.net/samplesdetails/Hardware.Esp32.Rmt/README.html).

To see how to use the binding in code, see the [sample](samples/Program.cs).

> Important: This implementation is for ESP32 boards only. Do not use with other boards. USe the [SPI implementation](../Ws28xx/README.md) instead.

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

Example for a 5 V WS2812B strip on a classic ESP32 DevKit:

| Strip connection | ESP32 connection |
|---|---|
| DIN | GPIO23, through a suitable 3.3 V-to-5 V logic buffer |
| GND | Board and strip-supply GND |
| 5 V | Separate regulated 5 V supply sized for the strip |

Connect at the input end, following the strip arrows. Follow the manufacturer's data-resistor, decoupling and power-injection guidance; never power the strip from a GPIO. Other supported strips may require different supplies. This binding uses ESP32 RMT, not an SPI clock/CS connection. For STM32 or Pico, use the [generic binding](../Ws28xx/README.md#wiring) with firmware-supported SPI instead.

## Usage

```csharp
using Iot.Device.Ws28xx.Esp32;
using System.Diagnostics;
using System.Drawing;

// Configure the count of pixels
const int Count = 10;
// Adjust the pin number
const int Pin = 23;

// Use Ws2812 or SK6812 instead if needed
Ws28xx neo = new Ws2808(Pin, Count);
Rainbow(neo, Count);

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
    }
}
```

## Using BitmapImage

The `BitmapImage` gives you the opportunity to work on rectangular matrix. For example is you are using a M5Stack Atom Matrix, you'll be able to use a 5 x 5 matrix. In this case, you'll be able to set a specific pixel with coordinates using the `SetPixel` function.

Also nothing is display before the `Update` function is called.

## Advance usage

The Ws28xx class provide a generic driver. 
In case your strip is not supported or colors are inverted or coded in a different number of colors, you can use specific definitions and create your own class. 

The various `BitmapImage***` classes already take into account the color schemes, the bit per color coding. Use one of them to accommodate your needs.

The timing values of the `T0L`, `T0H`, `T1L`, `T1H` and `Reset` should be taken from the data sheet of the led strip.

The `T0L` and `T0H` are the pulse coding for the zero bit. 
The `T1L` and `T1H` are the pulse coding for the one bit. 

And a `Reset` is the pulse used at the end of the pulse sequence to indicate the end.

Each timing value is 10MHz based so is 100ns in length. 
Use that to calculate timing values. i.e for 600ns length use pulse count of 6.

## Limitations

If you are using a very long chain, depending on your board and the memory available on it, you can be out of memory while preparing the pulse chain to send.
