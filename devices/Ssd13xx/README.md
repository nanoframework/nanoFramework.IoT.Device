# SSD13xx/SSD1306/SSD1327 & SSH1106 - OLED display family

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ssd13xx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ssd13xx/)

The SSD1306/SSH1106 are a single-chip CMOS OLED/PLED driver with controllers for organic/polymer light emitting diode dot-matrix graphic display system. It consists of 128 segments and 64 commons. This IC is designed for Common Cathode type OLED panel.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- IoT NanoFramework SSD1306/SSH1106 [Driver](https://github.com/nanoframework/nanoFramework.IoT.Device)
- SSD1306 [datasheet](https://cdn-shop.adafruit.com/datasheets/SSD1306.pdf)
- SSD1327 [datasheet](https://github.com/SeeedDocument/Grove_OLED_1.12/raw/master/resources/SSD1327_datasheet.pdf)

### Related Devices

- [HiLetgo 1.3" SPI 128x64 SSH1106 OLED LCD Display LCD](https://www.amazon.com/HiLetgo-128x64-SSH1106-Display-Arduino/dp/B01N1LZT8L/ref=sr_1_2?crid=C88G1YX0AN3Q&dchild=1&keywords=ssh1106&qid=1634064423&sr=8-2)
- [SunFounder 0.96" Inch Blue I2C IIC Serial 128x64 OLED LCD LED SSD1306 Modul](https://www.amazon.com/SunFounder-SSD1306-Arduino-Raspberry-Display/dp/B014KUB1SA)
- [Diymall 0.96" blue and yellow I2C OLED module](https://www.amazon.com/Diymall-Yellow-Arduino-Display-Raspberry/dp/B00O2LLT30)

## Wiring

Example for a four-pin SSD1306 I2C module specified for 3.3 V power and logic:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Module connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Check the module's pin order, address and pull-up voltage; use 3.3 V pull-ups or appropriate bidirectional level shifting. A bare OLED panel needs a controller/power circuit and must not be connected as this module. Seven-pin configurable modules require their own interface straps/reset wiring, as below. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's assigned I2C pins and bus.

## Board

The SSD1306 I2C addresses are `Ssd1306.DefaultI2cAddress` (0x3C) and `Ssd1306.SecondaryI2cAddress` (0x3D). Check your module's documentation for its address and pinout.

The following diagram shows an example I2C connection between an ESP32 and an SSD1306 module. This module has a different pin layout from the seven-pin module in the table below.

![Example SSD1306 I2C connection to an ESP32](./Ssd1306_OLED_128x64_I2C_SPI.png)

### Seven-pin I2C/SPI module

Some modules can be configured for I2C or SPI using resistors:

- I2C — R1, R4, R8;
- SPI — R3, R4.

For I2C, check the module's resistor configuration:

![SSD1306 I2C/SPI module back](./Ssd1306_I2C_SPI_back.jpg)

### Connection table

| Pin No: | Pin Name: | Description: |
| ------------ | ------------ | ------------ |
| 1 | Ground (Gnd) | Connected to the ground of the circuit |
| 2 | Supply (Vdd,Vcc,5V) | Use the module's specified supply; a 5V VIN label does not imply 5V-safe GPIO signals |
| 3 | SCK (D0,SCL,CLK) | The display supports both IIC and SPI, for which clock is supplied through this pin |
| 4 | SDA (D1,MOSI) | This is the data pin of the both, it can either be used for IIC or for SPI |
| 5 | RES(RST,RESET) | When held to ground momentarily this pin resets the module (operational work, High value) |
| 6 | DC (A0) | I2C — follow the module's address strap; use its specified logic voltage. SPI — data/command input |
| 7 | Chip Select (CS) | I2C — follow the module's strap requirements. SPI — active-low chip select |

## Binding Notes

The binding supports controller commands and drawing pixels, lines, shapes, bitmaps, and text. Drawing methods update an internal buffer; call `Display()` to send it to the display. See the [sample](./samples/) for examples.

The following connection types are supported by this binding.

- [X] I2C
- [ ] SPI

## Usage notes

There are two groups of drawing methods.

1. Various specialized drawing methods allowing to draw on screen pixel-by-pixel, like:
    - ````DrawPixel(...)````: draws one pixel
    - ````DrawHorizontalLine(...)````: draws a horizontal line
    - ````DrawVerticalLine(...)````: draws a vertical line
    - ````DrawFilledRectangle(...)````: draws a filled rectangle
    - ````DrawBitmap(...)````: draws a bitmap
    - ````DrawString(...)````: draws a string with preset font

    Using these methods you do not need to care about any technique the driver uses to display your drawing instructions.

2. Methods allowing to modify screen content by blocks of internal representation (screen buffer), like:
    - ````DrawDirectAligned(...)````: overwrites screen buffer with given content
    - ````ClearDirectAligned(...)````: clears out (with 0x00) given part of screen buffer

    These methods copy or clear whole bytes in the screen buffer, with some constraints:
    - Bitmaps must use the display buffer's vertical, 1-bit-per-pixel format.
    - Existing buffer data in the affected area is overwritten, including pixels drawn by other methods.
    - The `y` coordinate and bitmap height must be multiples of eight pixels.
    - For `DrawDirectAligned`, the buffer length must be `width * height / 8` bytes.

The two groups can be mixed (for example, draw text with `DrawString(...)` and an image below it with `DrawDirectAligned(...)`). Call `Display()` after drawing to update the screen.

Examples for 1. can be found in ````samples```` folder.

The following example draws and clears a 16-by-16-pixel block using the aligned methods. Select the bus and address for your display. On ESP32, configure the I2C pins before creating the device, as shown in the [sample](./samples/).

````csharp
using System.Device.I2c;
using System.Threading;
using Iot.Device.Ssd13xx;

int x = 0;
int y = 0;
int width = 16;
int height = 16;
byte[] buffer = new byte[width * height / 8];
for (int i = 0; i < buffer.Length; i++)
{
    buffer[i] = 0xFF;
}

I2cDevice i2cDevice = I2cDevice.Create(new I2cConnectionSettings(1, Ssd1306.DefaultI2cAddress));
using (Ssd1306 ssd1306 = new Ssd1306(i2cDevice, Ssd13xx.DisplayResolution.OLED128x64))
{
    ssd1306.DrawDirectAligned(x, y, width, height, buffer);
    ssd1306.Display();
    Thread.Sleep(2000);

    ssd1306.ClearDirectAligned(x, y, width, height);
    ssd1306.Display();
}
````

To display double byte fonts (for example fonts of Asian languages) you have to set the font to `DoubleByteFont()`, like this:

```csharp
device.Font = new DoubleByteFont();
device.DrawString(2, 2, "功夫＄", 2, false);
device.DrawString(2, 34, "８９ＡＢ功夫＄", 1, true);
device.Display();
```

Follows the output on the display:

![double-byte.fonts](./display-with-double-byte-chars.jpg)

## Fonts

Fonts can be used following the [IFont](./IFont.cs) implementation.

Sample fonts are provided both in the [sample directory](./samples/) and in the [additional font one](./Additionnal_Fonts/). A tool called `Bitmap2Font` is also provided helping to automatically generate the Font class. In short, it can take any black and white image of fixed size font and generate the Font class. More [information here](./Bitmap2Font/).

## IotByteFont: .NET Dot Matrix Font Creator Tool

[IotByteFont](https://github.com/sangyuxiaowu/IotByteFont) is a .NET dot matrix font creation tool. It can load your favorite font files and generate custom dot matrix font code.

### Installation

You can install the IotByteFont tool with the following command:

```bash
dotnet tool install -g IotByteFont
```

### Usage

Here are the command-line options for the IotByteFont tool:

| Option | Default Value | Description |
| ------ | ------------- | ----------- |
| -f, --font | Microsoft YaHei UI | Font file path or font name. |
| -c, --char | chars.txt | Char file path or char string. |
| -s, --size | 16 | Font size. |
| -w, --width | 0 | Font width. 0 means same as font size. |
| -y, --yoffset | 0.75 | Font y offset. size * y. Not recommended to adjust. Adjust with debug mode. |
| -t, --threshold | 128 | Threshold for binarization. |
| -n, --name | IotByteFont | Output class name. |
| -d, --debug | false | Debug mode. Print debug info and bitmap. |

### Example

When creating a font, you need to specify the font file or font name, the characters to include in the font, and the size of the font. You can also specify the width of the font, the y offset, and the name of the output class. Turning on debug mode can print debug information and the final font bitmap.

```bash
IotByteFont --char "abcde功夫＄" --size 8
IotByteFont --font ms.ttf --char chars.txt --yoffset 0.6 --name MyFont --debug
```
