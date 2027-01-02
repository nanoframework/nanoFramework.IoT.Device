# ADC128D818 - Analog to Digital Converter

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Adc128D818.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Adc128D818/)

ADC128D818 is an Analog-to-Digital converter (ADC) 12-Bit, 8-Channel, ADC system monitor with temperature sensor and internal/external reference.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [ADC guide](https://docs.nanoframework.net/content/getting-started-guides/adc-explained.html).

## Documentation

Product datasheet can be found at the manufacturer website [here](https://www.ti.com/product/ADC128D818).

## Wiring

Example for a 3.3 V ADC128D818 breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Device connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VDD | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (physical pin 6) | PB9 |
| SCL | GPIO22 | GP5 (physical pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use 3.3 V I2C pull-ups and strap the address pins to match the configured address. Connect analog signals to IN0-IN7 and observe the input/reference limits in the datasheet; these are not MCU GPIO connections. On Pico and STM32, omit `nanoFramework.Hardware.Esp32` imports and `Configuration.SetPinFunction` calls. The table uses firmware defaults; change the bus and pins together for another target.

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`. For this you have to install the `nanoFramework.Hardware.ESP32` NuGet package. Please note that the I2C pin in your device can be different from the ones in the code snippet.

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the pre-set pins for the I2C bus you want to use.

```csharp
// set I2C bus ID: 1
// ADC128D818 A0 and A1 pins connected to GND
I2cConnectionSettings settings = new I2cConnectionSettings(1, (int)I2cAddress.Low_Low);
I2cDevice device = I2cDevice.Create(settings);

// pass in I2cDevice
using (Adc128D818 adc = new Adc128D818(device))
{
    // set device to mode 0
    adc.Mode = Mode.Mode0;

    // enable internal voltage reference
    adc.VoltageReference = VoltageReference.Internal2_56;

    // set conversion mode to continuous
    adc.ConversionRate = ConversionRate.Continuous;

    // start conversion
    adc.Start();

    // read raw data from channel IN0
    int channelIn0 = adc.ReadChannel(Channel.In0);

    // output reading
    Console.WriteLine($"Channel IN0 reading: {channelIn0}");

    // read local temperature
    int localTemp = adc.ReadChannel(Channel.Temperature);)

    // convert temperature reading 
    Temperature temperature = Adc128D818.ConvertLocalTemperatureReading(localTemp);

    // output temperature
    Console.WriteLine($"Local temperature: {temperature.DegreesCelsius} °C");

    // shutdown the device
    adc.DeepShutdown();
}
```

## Acknowledgments

The development of this library was kindly sponsored by [OrgPal.IoT](https://www.orgpal.com/)!

![orgpallogo.png](./orgpallogo.png)
