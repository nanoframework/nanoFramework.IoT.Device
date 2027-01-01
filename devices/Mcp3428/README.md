# Mcp3428 - Analog to Digital Converter (I2C)

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mcp3428.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mcp3428/)

The library implements the Microchip MCP3428 16 bit A/D converter with I2C interface. It has hardware configurable I2C address and software configurable resolution and gain. Can work in continuous and on-demand conversion modes.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [ADC guide](https://docs.nanoframework.net/content/getting-started-guides/adc-explained.html).

## Documentation

"The   MCP3426,   MCP3427   and   MCP3428   devices (MCP3426/7/8)  are  the  low  noise  and  high  accuracy 16 Bit  Delta-Sigma  Analog-to-Digital  (ΔΣ  A/D)  Converter  family  members  of  the  MCP342X  series  from Microchip Technology Inc. These devices can convert analog inputs to digital codes with up to 16 bits of resolution." - Datasheet

The  3 devices differ only in addressing capability and channel number. The library implements all of them.

* MCP3428 [datasheet](http://ww1.microchip.com/downloads/en/DeviceDoc/22226a.pdf)

## Board

![ESP32 and MCP3428 on a breadboard, measuring the voltage across an LED](./esp32-mcp3428-breadboard.png)

This Fritzing diagram shows an ESP32 powering the MCP3428 from 3.3 V, with SDA connected to GPIO21 and SCL to GPIO22. Channel 1 measures the voltage across an LED powered through a series resistor.

The diagram does not show I2C pull-up resistors; add pull-ups from SDA and SCL to 3.3 V unless already provided. At gain X1 the differential measurement range is +/-2.048 V, so check the LED's forward voltage against this limit.

For an ESP32 using I2C bus 1, connect the MCP3428 VDD to 3.3 V, VSS to GND, SDA to GPIO21, and SCL to GPIO22. Connect ADR0 and ADR1 to GND for the first example. Add I2C pull-ups to 3.3 V if needed, and keep analog input voltages within the limits in the datasheet.

![MCP3428 I2C wiring to an ESP32](./esp32-mcp3428-i2c.svg)

## Usage

For ESP32, install the `nanoFramework.Hardware.Esp32` NuGet package and configure the I2C pins before creating the device. Connect the signal across channel 1's positive and negative inputs. Observe the input voltage and differential range limits in the datasheet.

On STM32, Raspberry Pi Pico and other non-ESP32 boards, this package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls in the example below. Use the I2C SDA/SCL pins and bus number assigned by your board's firmware.

```csharp
using nanoFramework.Hardware.Esp32;

Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);

// I2C address based on pin configuration
var addr = Mcp3428.I2CAddressFromPins(PinState.Low, PinState.Low);
var options = new I2cConnectionSettings(1, addr);

using (var dev = I2cDevice.Create(options))
using (var adc = new Mcp3428(dev, AdcMode.OneShot, AdcResolution.Bit16, AdcGain.X1))
{
    var ch1 = adc.ReadChannel(0);

    Debug.WriteLine($"ADC channel value: {ch1} V");
}
```

The MCP3428 has eight possible I2C addresses selected by the ADR0 and ADR1 pins. The example uses both pins connected to GND; consult the datasheet for other configurations.

Reading with 16-bit resolution can take up to 60–80 ms.
