# MCP3001/MCP3002/MCP3004/MCP3008/MCP3201/MCP3202/MCP3204/MCP3208/MCP3301/MCP3302/MCP3304 family of Analog to Digital Converters

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mcp3xxx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mcp3xxx/)

External analog-to-digital converters, such as the Microchip MCP3000, MCP3200 and MCP3300 families, provide additional analog inputs or a different resolution or voltage reference for an MCU such as an ESP32. These devices communicate over [SPI](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html).

For ADC principles, see the .NET nanoFramework [ADC beginner's guide](https://docs.nanoframework.net/content/getting-started-guides/adc-explained.html), which focuses on MCU ADC pins.

You can use these converters in your project to access analog devices.

## Documentation

The sample is based on [Adafruit's MCP3008 Python implementation](https://github.com/adafruit/Adafruit_Python_MCP3008/blob/master/Adafruit_MCP3008/MCP3008.py), ported to C#.

- [ESP32 and MCP3008 SPI guide](https://ctrlaltbrian.com/tutorials/esp32-mcp3008-spi-adc/) (Arduino; different pin assignments, not bench-tested).

## Wiring

Wire the MCP3008 and potentiometer as follows:

![MCP3008 and potentiometer connected to an ESP32](./esp32-trimpot_spi.png)

[Fritzing source for this ESP32 wiring](./esp32-trimpot-spi.fzz).

| MCP3008 | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| VDD, VREF | 3.3 V | 3V3(OUT) | 3.3 V |
| AGND, DGND | GND | GND | GND |
| CLK | GPIO18 | GP18 (pin 24) | PE2 |
| DOUT (MISO) | GPIO19 | GP16 (pin 21) | PE5 |
| DIN (MOSI) | GPIO13 | GP19 (pin 25) | PE6 |
| CS/SHDN | GPIO5 | GP17 (pin 22) | PE3 |
| CH0 | Potentiometer wiper | Potentiometer wiper | Potentiometer wiper |
| nanoFramework SPI bus | 1 | 1 (SPI0) | 4 (SPI4) |

Connect the potentiometer's outer terminals to 3.3 V and GND. Keep the analog input within the MCP3008 supply and reference limits. GPIO5 is a bootstrapping pin on classic ESP32; check your board's boot requirements or choose another output and update the chip select.

The following alternative diagram uses GPIO22 for CLK, GPIO21 for DOUT, GPIO19 for DIN, and GPIO5 for CS. Update the SPI configuration to match if using this wiring.

![Alternative MCP3008 and potentiometer wiring to an ESP32](./esp32-trimpot_alternate.png)

[Fritzing source for the alternative ESP32 wiring](./esp32-trimpot_alternate.fzz).

## Usage

**Important**: make sure you properly setup the SPI pins especially for ESP32 before creating the `SpiDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the SPI GPIOs
// used for the bus
Configuration.SetPinFunction(13, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(19, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(18, DeviceFunction.SPI1_CLOCK);
```

On STM32, Raspberry Pi Pico and other non-ESP32 boards, the `nanoFramework.Hardware.Esp32` package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the SPI pins and bus number assigned by your board's firmware, and select an appropriate chip-select GPIO.

### Hardware elements

The following elements are used in this sample:

- [Potentiometer](https://www.adafruit.com/product/356)
- [MCP3008](https://www.adafruit.com/product/856)

### Accessing the MCP3008 via SPI

The following example uses hardware SPI on an ESP32. Adapt the pins and chip select to your board; the separate [sample](./samples/Program.cs) must also be configured for its wiring.

```csharp
var hardwareSpiSettings = new SpiConnectionSettings(1, 5)
{
    ClockFrequency = 1000000
};

using (SpiDevice spi = SpiDevice.Create(hardwareSpiSettings))
using (Mcp3008 mcp = new Mcp3008(spi))
{
    while (true)
    {
        double value = mcp.Read(0);
        value = value / 10.24;
        value = Math.Round(value);
        Debug.WriteLine($"{value}%");
        Thread.Sleep(500);
    }
}
```

### Processing the data

Independent of the way in which you access the MCP3008 chip, the code to process its results is the same, which follows.

```csharp
while (true)
{
    double value = mcp.Read(0);
    value = value / 10.24;
    value = Math.Round(value);
    Debug.WriteLine(value);
    Thread.Sleep(500);
}
```

The chip is 10-bit, which means that it will generate values from 0-1023 (recall that 2^10 is 1024). We can transform the value to a more familiar 0-100 scale by dividing the 10-bit value by 10.24.

## Remarks

These bindings support the following ADC's

- [Mcp3001](http://ww1.microchip.com/downloads/en/DeviceDoc/21293C.pdf) 10 bit resolution with a single pseudo-differential input.
- [Mcp3002](http://ww1.microchip.com/downloads/en/DeviceDoc/21294E.pdf) 10 bit resolution with two single ended inputs or a single pseudo-differential input.
- [Mcp3004](http://ww1.microchip.com/downloads/en/devicedoc/21295c.pdf) 10 bit resolution with four single ended inputs or two single pseudo-differential inputs.
- [Mcp3008](http://ww1.microchip.com/downloads/en/devicedoc/21295c.pdf) 10 bit resolution with eight single ended inputs or four single pseudo-differential inputs.

- [Mcp3201](http://ww1.microchip.com/downloads/en/devicedoc/21290d.pdf) 12 bit resolution with a single pseudo-differential input.
- [Mcp3202](http://ww1.microchip.com/downloads/en/devicedoc/21034d.pdf) 12 bit resolution with two single ended inputs or a single pseudo-differential input.
- [Mcp3204](http://ww1.microchip.com/downloads/en/DeviceDoc/21298c.pdf) 12 bit resolution with four single ended inputs or two single pseudo-differential inputs.
- [Mcp3208](http://ww1.microchip.com/downloads/en/DeviceDoc/21298c.pdf) 12 bit resolution with eight single ended inputs or four single pseudo-differential inputs.

- [Mcp3301](http://ww1.microchip.com/downloads/en/devicedoc/21700d.pdf) 13 bit signed resolution with a single true differential input.
- [Mcp3202](http://ww1.microchip.com/downloads/en/DeviceDoc/21697F.pdf) 12 bit resolution with four single ended inputs or 13 bit signed resolution with two true differential inputs.
- [Mcp3304](http://ww1.microchip.com/downloads/en/DeviceDoc/21697F.pdf) 12 bit resolution with eight single ended inputs or 13 bit signed resolution with four true differential inputs.

Note: Currently untested on the Mcp33xx family.
