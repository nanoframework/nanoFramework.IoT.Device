# MAX31865 - Resistance Temperature Detector Amplifier

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Max31865.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Max31865/)

The MAX31865 device is a SPI interface Resistance Temperature Detector to Digital Converter.

Learn how to connect and exchange data with this device in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html).

![MAX31865](./sensor.jpg)

## Documentation

* MAX31865 [datasheet](https://datasheets.maximintegrated.com/en/ds/MAX31865.pdf)

## Wiring

Example SPI wiring for a 3.3 V-compatible MAX31865 breakout:

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| Supply | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDI (MOSI) | GPIO23 | GP19 (pin 25) | PE6 |
| SDO (MISO) | GPIO19 | GP16 (pin 21) | PE5 |
| CLK (SCK) | GPIO18 | GP18 (pin 24) | PE2 |
| CS | GPIO25 | GP17 (pin 22) | PE3 |
| nanoFramework SPI bus | 1 | 1 (SPI0) | 4 (SPI4) |

Connect the RTD to the breakout's terminals, selecting its two-/three-/four-wire jumpers and the matching binding configuration. Match the reference resistor and nominal RTD resistance to the module/probe (PT100 and PT1000 boards are not interchangeable unchanged). Update the sample's chip-select and SPI configuration. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's SPI pins/bus.

## Circuit

The following fritzing diagram illustrates one way to wire up the MAX31865 Resistance Temperature Detector to Digital Converter with a MCU

![MCU circuit diagram](./MAX31865_circuit_bb.png)

* SDI - MOSI
* SDO - MISO
* CLK - SCLK
* CS  - CE0
* VIN - 3V
* GND - GND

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
SpiConnectionSettings settings = new(1, 42)
{
    ClockFrequency = Max31865.SpiClockFrequency,
    Mode = Max31865.SpiMode1,
    DataFlow = Max31865.SpiDataFlow
};

using SpiDevice device = SpiDevice.Create(settings);
using Max31865 sensor = new(device, PlatinumResistanceThermometerType.PT1000, ResistanceTemperatureDetectorWires.ThreeWire, ElectricResistance.FromOhms(4300));

while (true)
{
    Debug.WriteLine($"Temperature: {sensor.Temperature.DegreesCelsius} ℃");

    // wait for 2000ms
    Thread.Sleep(2000);
}
```

**Note:** _You can use any PT100 or PT1000 temperature sensor which has 2/3/4 wires._

## Hardware Required

* MAX31865
* Male/Female Jumper Wires

## Known limitations

This version only performs the one shot temperature conversion and not the continuous temperature conversion.
