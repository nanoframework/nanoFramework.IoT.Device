# Max7219 (LED Matrix driver)

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Max7219.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Max7219/)
Learn how to connect and exchange data with this device in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html).

 You can use [Max7219.cs](Max7219.cs) in your project to drive a Max7219 based Dot Matrix Module. Write to a 8x8 Dot Matrix Module demonstrates a concrete example using this class.

 The following fritzing diagram illustrates one way to wire up the Max7219, with a MCU like ESP32.

![ESP32 Breadboard diagram](./Schema_bb.png)

## Wiring

Example for a 5 V MAX7219 display module:

| Module connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| DIN | GPIO21 (MOSI), via 3.3 V-to-5 V buffer | GP19 (pin 25, MOSI), via buffer | PE6 (MOSI), via buffer |
| CLK | GPIO23 (SCK), via buffer | GP18 (pin 24, SCK), via buffer | PE2 (SCK), via buffer |
| CS/LOAD | GPIO25, via buffer | GP17 (pin 22), via buffer | PE3, via buffer |
| GND | Board and display-supply GND | Board and display-supply GND | Board and display-supply GND |
| VCC | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| nanoFramework SPI bus | 1 | 1 (SPI0 in the Pico pinout) | 4 (SPI4) |

The MAX7219's 5 V logic specification does not guarantee recognition of 3.3 V inputs; use a suitable logic buffer on DIN, CLK and LOAD. MISO is not needed. Size the supply for all cascaded displays and check module decoupling/current-setting resistors. The retained picture illustrates the signal routing but does not replace this level-translation requirement. Update the example's chip-select GPIO; on Pico/STM32 omit ESP32-specific imports/configuration and use the firmware's SPI pins/bus.

## Usage

**Important**: make sure you properly setup the SPI pins especially for ESP32 before creating the `SpiDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the SPI GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(22, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(23, DeviceFunction.SPI1_CLOCK);
// Make sure as well you are using the right chip select
```

For other devices like STM32, please make sure you're using the preset pins for the SPI bus you want to use. The chip select can as well be pre setup.

You can use .NET nanoFramework to drive MAX7219 based Dot Matrix Modules.

These Modules can be cascaded to get a bigger matrix.

### Accessing the MAX7219 via SPI

The MCU has support for SPI. 

```csharp
// Note: the ChipSelect pin should be adjusted to your device, here 42
var connectionSettings = new SpiConnectionSettings(1, 42)
{
    ClockFrequency = 10_000_000,
    Mode = SpiMode.Mode0
};
var spi = SpiDevice.Create(connectionSettings);
var devices = new Max7219(spi, cascadedDevices: 4);
```

The following pin layout:

* MAX7219 VCC to MCU 5V
* MAX7219 GND to MCU GND
* MAX7219 DIN to MCU MOSI
* MAX7219 CS to MCU Chip Select
* MAX7219 CLK to MCU SPI Clock

### Writing to the Matrix

Write a smiley to devices buffer.

```csharp
var smiley = new byte[] { 
    0b00111100, 
    0b01000010, 
    0b10100101, 
    0b10000001, 
    0b10100101, 
    0b10011001, 
    0b01000010, 
    0b00111100 
    };
devices.Init();
devices.Rotation = RotationType.Half;
for (var i = 0; i < devices.CascadedDevices; i++)
{
    for (var digit = 0; digit < 8; digit++)
    {
        devices[new DeviceIdDigit( deviceId: i, digit: digit )] = smiley[digit];
    }

    devices.Flush();
}

```

Flush the smiley to the devices using a different rotation each iteration.

```csharp
foreach (RotationType rotation in Enum.GetValues(typeof(RotationType)))
{
    devices.Rotation = rotation;
    devices.Flush();
    Thread.Sleep(1000);
}
```

Write "Hello World from MAX7219!" to the Matrix using different fonts each iteration.

```csharp
devices.Init();
devices.Rotation = RotationType.Left;
var writer = new MatrixGraphics(devices, Fonts.CP437);
foreach (var font in new[]{Fonts.CP437, Fonts.LCD, Fonts.Sinclair, Fonts.Tiny, Fonts.CyrillicUkrainian}) {
    writer.Font = font;
    writer.ShowMessage("Hello World from MAX7219!", alwaysScroll: true);
}
```
