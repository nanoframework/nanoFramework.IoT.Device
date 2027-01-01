# DAC63004/DAC63004W - Ultra-low-power quad-channel 12-bit smart DAC with I²C, SPI and PWM

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Dac63004.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Dac63004/)

This library supports DAC63004 and DAC63004W devices.
Currently the implementation allows I2C connection to the device. SPI will be added in the future.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [DAC guide](https://docs.nanoframework.net/content/getting-started-guides/dac-explained.html).

## Documentation

- DAC63004 [datasheet](https://www.ti.com/lit/gpn/dac63004)
- DAC63004W [datasheet](https://www.ti.com/lit/gpn/dac63004w)

## Device & EVM

| ![Device diagram](./DAC63004-diagram.png) |
|:--:|
| Device diagram |

| ![Evaluation Module](./DAC63004WCSP-EVM.png) |
|:--:|
| Evaluation Module |

## Wiring

Example for the control interface of a correctly powered DAC63004W EVM:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| EVM connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| Signal GND | EVM and board GND | EVM and board GND | EVM and board GND |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Set the EVM to I2C mode and the desired address, disconnect any conflicting onboard controller, and power it through its documented supply terminals. Keep I2C pull-ups at 3.3 V or use a bidirectional level shifter. DAC outputs go to the intended analog load, not MCU digital outputs; respect the configured output range and load limits. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's I2C pins/bus.

## Usage

>**Warning**: If using an ESP32, make sure to properly setup the I2C pins before creating the `I2cDevice`. Add a reference to  `nanoFramework.Hardware.ESP32` NuGet package and add the following code lines:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C/SPI bus you want to use.

### Hardware Required

- DAC63004W EVM
- Male/Female Jumper Wires

### Circuit

- SCL - SCL
- SDA - SDA
- EVM power - use the evaluation board's documented supply terminals and voltage limits
- GND - GND

### Code

The following code creates an I2C configuration and instantiates a Dac63004 object. Then it prints the Minimum System Voltage detected by the device at boot. Last it enters a loop where it prints the current Vbus voltage each second.

```csharp
I2cConnectionSettings settings = new I2cConnectionSettings(1, Bq25798.DefaultI2cAddress);
I2cDevice device = I2cDevice.Create(settings);

using (Bq25798 charger = new Bq25798(device))
{
    Debug.WriteLine("");
    Debug.WriteLine($"DAC63004 connected to I2C{device.ConnectionSettings.BusId}");
    Debug.WriteLine("");

    Debug.WriteLine($"Minimum System Voltage is config @ {charger.MinimalSystemVoltage.Volts:N3}V");

    while (true)
    {
        Debug.WriteLine($"Current Vbus: {charger.Vbus.Volts:N3}V");

        Debug.WriteLine("");

        Thread.Sleep(1000);
    }
}
```

## Acknowledgments

The development of this library was kindly sponsored by [OrgPal.IoT](https://www.orgpal.com/)!

![orgpallogo.png](./orgpallogo.png)
