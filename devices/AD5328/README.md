# AD5328 - Digital to Analog Convertor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.AD5328.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.AD5328/)

AD5328 is an Digital-to-Analog converter (DAC) with 12 bits of resolution.

Learn about this binding's technologies in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html) and [DAC guide](https://docs.nanoframework.net/content/getting-started-guides/dac-explained.html).

## Documentation

Product information and documentation can he found [here](https://www.analog.com/en/products/ad5328.html)

## Wiring

Example with the AD5328 powered at 3.3 V:

| AD5328 signal | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| VDD | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| DIN (MOSI) | GPIO23 | GP19 (pin 25) | PE6 |
| SCLK | GPIO18 | GP18 (pin 24) | PE2 |
| SYNC (chip select) | GPIO25 | GP17 (pin 22) | PE3 |
| nanoFramework SPI bus | 1 | 1 (hardware SPI0) | 4 (SPI4) |

Supply VREFA and VREFB with valid reference voltages matching the values passed to the driver; connect loads to the DAC outputs within their limits. There is no MISO connection. Adapt the code's pin configuration and chip select to this table. On ESP32, configure the SPI functions before creating the device. On Pico and STM32, omit ESP32-specific imports/configuration and use the firmware's assigned SPI pins and bus.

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

```csharp
using System.Device.Spi;
using System.Threading;
using Iot.Device.DAC;
using UnitsNet;

var spisettings = new SpiConnectionSettings(1, 42)
{
    Mode = SpiMode.Mode2
};

var spidev = SpiDevice.Create(spisettings);
var dac = new AD5328(spidev, ElectricPotential.FromVolts(2.5), ElectricPotential.FromVolts(2.5));
Thread.Sleep(1000);
dac.SetVoltage(0, ElectricPotential.FromVolts(1));
```
