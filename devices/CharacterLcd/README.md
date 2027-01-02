# Character LCD (Liquid Crystal Display)

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.CharacterLcd.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.CharacterLcd/)

This device binding is meant to work with character LCD displays which use a HD44780 compatible controller. Almost all character LCDs fall into this category. Simple wrappers for 16x2 and 20x4 variants are included.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

Please make sure you are using the [latest nuget](https://www.nuget.org/packages/nanoFramework.Iot.Device.CharacterLcd).

## Documentation

This binding should work with a variety of 16x2 and 20x4 displays both in 4bit and 8bit mode and via i2C adapters (such as on the CrowPi). It should work with any character LCD with a 5x8 size character. Common names are 1602LCD and 2004LCD. Also supports [Grove - LCD RGB Backlight](http://wiki.seeedstudio.com/Grove-LCD_RGB_Backlight/).

- [Good guide](http://www.site2241.net/november2014.htm) explaining how the device works internally
- Seeedstudio, Grove - [LCD RGB Backlight library](https://github.com/Seeed-Studio/Grove_LCD_RGB_Backlight)
- [PCF8574T information](https://alselectro.wordpress.com/2016/05/12/serial-lcd-i2c-module-pcf8574/)

## Wiring an I2C LCD

The diagram below shows a typical 5 V HD44780 LCD with a PCF8574 I2C backpack. It applies to the I2C examples below, not the parallel GPIO or Grove RGB connections.

![ESP32 connected to a 5 V character LCD I2C backpack through a bidirectional I2C level shifter](./esp32-character-lcd-i2c.svg)

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| SDA | GPIO21 to shifter LV1; HV1 to backpack SDA | GP4 (pin 6) to shifter LV1; HV1 to backpack SDA | PB9 to shifter LV1; HV1 to backpack SDA |
| SCL | GPIO22 to shifter LV2; HV2 to backpack SCL | GP5 (pin 7) to shifter LV2; HV2 to backpack SCL | PB8 to shifter LV2; HV2 to backpack SCL |
| Level shifter LV | 3.3 V | 3V3(OUT) | 3.3 V |
| Level shifter HV and backpack VCC | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| GND | Board, shifter, backpack and supply GND | Board, shifter, backpack and supply GND | Board, shifter, backpack and supply GND |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Use a **bidirectional level shifter designed for I2C**, with pull-ups on both sides to their respective supply voltages. Many 5 V backpacks pull SDA and SCL up to 5 V: do not connect these directly to ESP32 GPIOs.

**Raspberry Pi Pico and Pico W (RP2040) GPIOs are also not 5 V-tolerant.** Use the same level-shifting arrangement for a 5 V backpack, replacing the ESP32 GPIO connections with your firmware's assigned Pico I2C SDA/SCL pins. The Pico's VBUS/VSYS power pins do not make its GPIOs 5 V-tolerant.

**For Raspberry Pi Pico 2 and Pico 2 W (RP2350), use the level shifter with a 5 V backpack as well.** GPIO26-GPIO29 are not 5 V-tolerant; other GPIOs tolerate 5 V only while the I/O supply is powered. Do not apply 5 V to them when the board is unpowered. A direct connection requires suitable pins and controlled power sequencing, so the level shifter is recommended for this wiring. See the [RP2350 datasheet](https://datasheets.raspberrypi.com/rp2350/rp2350-datasheet.pdf) for the electrical limits.

### Alternative: a 3.3 V-compatible LCD and backpack

You can omit the level shifter if **both the LCD and its I2C backpack are specified to operate at 3.3 V**, with SDA and SCL pulled up only to 3.3 V. Connect them directly:

| LCD backpack | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | Rated 3.3 V supply | Rated 3.3 V supply | Rated 3.3 V supply |
| GND | Board and LCD supply GND | Board and LCD supply GND | Board and LCD supply GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Check the complete module's specifications, not just the PCF8574 chip: a 5 V LCD may not operate correctly at 3.3 V. Size the supply for the LCD and backlight current. Ensure the SDA/SCL pull-ups are present and connected to 3.3 V, never 5 V.

This direct 3.3 V connection is also suitable for Raspberry Pi Pico and Pico W: use the Pico's 3V3(OUT) supply pin (within its available current budget), GND and your firmware's assigned I2C SDA/SCL pins instead of the ESP32 connections above.

On ESP32, use the `nanoFramework.Hardware.Esp32` package to configure GPIO21 as `DeviceFunction.I2C1_DATA` and GPIO22 as `DeviceFunction.I2C1_CLOCK` using `Configuration.SetPinFunction` before creating the I2C device on bus 1.

On STM32, Raspberry Pi Pico and other non-ESP32 boards, this package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the I2C SDA/SCL pins and bus number assigned by your board's firmware.

Verify the backpack address (often `0x27` or `0x3F`) and adjust its contrast potentiometer if the text is not visible.

## Usage

These devices are controlled purely by GPIO (except Grove LCD RGB Backlight). There are two different types of GPIO pins that are used, the control pins, and the data pins. The data pins are the ones that will send out the text that should be printed out on the LCD screen. This binding supports two different configurations for the data pins: using 4 data pins, and using 8 data pins. When using only 4 data pins, we will require two send two messages to the controller, each sending half of the byte that should be printed.

Here is a Hello World example of how to consume this binding:

```csharp
using LcdInterface lcdInterface = LcdInterface.CreateI2c(_i2cDevice, false);
using Hd44780 lcd = new Lcd1602(lcdInterface);
lcd.UnderlineCursorVisible = false;
lcd.Write("Hello World!");
```

Grove LCD RGB Backlight uses two i2c devices:

- the device to control LCD (address 0x3E)
- the device to control RGB backlight (address 0x62)

Make sure the Grove-LCD RGB Backlight is connected to a I2C port. Not the Digital port!
Here is a Hello World example of how to consume Grove LCD RGB Backlight binding:

```csharp
var i2cLcdDevice = I2cDevice.Create(new I2cConnectionSettings(busId: 1, deviceAddress: 0x3E));
var i2cRgbDevice = I2cDevice.Create(new I2cConnectionSettings(busId: 1, deviceAddress: 0x62));
using LcdRgb lcd = new LcdRgb(new Size(16, 2), i2cLcdDevice, i2cRgbDevice);
{
    lcd.Write("Hello World!");
    lcd.SetBacklightColor(Color.Azure);
}
```

PCF8574T/PCF8574AT Sample
The I2C backpack based on the PCF8574T/AT IC uses specific pin mapping, to consume this device binding on this backpack use like so

```csharp
var i2cDevice = I2cDevice.Create(new I2cConnectionSettings(busId: 1, deviceAddress: 0x27));
var controller = new Pcf8574(i2cDevice);
var lcd = new Lcd1602(registerSelectPin: 0, enablePin: 2, dataPins: new int[] { 4, 5, 6, 7}, backlightPin: 3, readWritePin: 1, controller: controller);
```

there is a full working example in the samples directory called Pcf8574tSample.cs
For PCF8574T i2c addresses can be between 0x27 and 0x20 depending on bridged solder jumpers and for PCF8574AT i2c addresses can be between 0x3f and 0x38 depending on bridged solder jumpers

This device binding can be combined with the [ShiftRegister](https://github.com/dotnet/iot/tree/main/src/devices/ShiftRegister/README.md) binding in order to drive an HD44780 display using a shift register. The [ShiftRegister](https://github.com/dotnet/iot/tree/main/src/devices/ShiftRegister/README.md) binding enables interaction via GPIO or SPI. Any shift register can be used as long as it's output length is evenly divisible by 8. Example:

```csharp
int registerSelectPin = 1;
int enablePin = 2;
int[] dataPins = new int[] { 6, 5, 4, 3 };
int backlightPin = 7;
// Gpio
using ShiftRegister sr = new(ShiftRegisterPinMapping.Minimal, 8);
// Spi
// using SpiDevice spiDevice = SpiDevice.Create(new(0, 0));
// using ShiftRegister sr = new(spiDevice, 8);
using LcdInterface lcdInterface = LcdInterface.CreateFromShiftRegister(registerSelectPin, enablePin, dataPins, backlightPin, sr);
using Lcd1602 lcd = new(lcdInterface);
```

The sample code works with Adafruit's [I2C / SPI character LCD backpack](https://learn.adafruit.com/i2c-spi-lcd-backpack) which uses the [Sn74hc595](https://github.com/dotnet/iot/blob/main/src/devices/Sn74hc595/README.md) 8-bit shift register to support SPI communication. The pin parameters are set according to the backpack's [schematic](https://learn.adafruit.com/i2c-spi-lcd-backpack/downloads).

## Character LCD display Samples

[Different samples](./samples/) are provided. The main method will use the Board's Gpio pins to drive the LCD display. The second example will instead use an MCP Gpio extender backpack to drive the LCD display. Also the second example can use Grove RGB LCD Backlight via i2c bus. This second example has been tested on a CrowPi device and Grove LCD RGB Backlight device.
