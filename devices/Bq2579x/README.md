# BQ2579x/BQ25792/BQ25798 - Buck-boost battery charger

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Bq2579x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Bq2579x/)

This library supports several Bq2579x devices, namely:

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [ADC guide](https://docs.nanoframework.net/content/getting-started-guides/adc-explained.html).

- The BQ25798 is an I²C controlled, 1-4-cell, 5-A buck-boost solar battery charger with dual-input selector and MPPT.
- The BQ25792 is an I²C controlled, 5-A, 1-4 cell buck-boost charger with dual-input selector and USB PD 3.0 OTG output.

## Documentation

- BQ25792 [datasheet](https://www.ti.com/lit/gpn/bq25792)
- BQ25798 [datasheet](https://www.ti.com/lit/gpn/bq25798)

## Device & EVM

| ![Sensor image](./29pins_package.png) |
|:--:|
| VQFN 29 pins chip package |

| ![Simplified schematic](./bq25798_schematic.svg) |
|:--:|
| Simplified schematic |

| ![Evaluation Module](./bq25798evm.png) |
|:--:|
| Evaluation Module |

## Wiring

Example for the **control interface of a correctly powered BQ2579x EVM**, not a bare charger circuit:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| EVM connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| Signal GND | EVM and board GND | EVM and board GND | EVM and board GND |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Power the EVM and connect its input, system load and battery only as its user guide specifies. Set pull-ups to MCU-safe 3.3 V or use bidirectional level shifting; disconnect any conflicting onboard USB/I2C master. Verify battery chemistry, cell count, protection and charging settings before enabling charging. The chip's internal regulator is not an MCU supply input. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's I2C pins/bus.

## Usage

>**Warning**: If using an ESP32, make sure to properly setup the I2C pins before creating the `I2cDevice`. Add a reference to  `nanoFramework.Hardware.ESP32` NuGet package and add the following code lines:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C bus you want to use.

### Hardware Required

- BQ25798 EVM
- Male/Female Jumper Wires

### Circuit

- SCL - SCL
- SDA - SDA
- EVM power - use the evaluation board's documented input terminals and supply limits
- GND - GND

### Code

The following code creates an I2C configuration and instantiates a Bq25798 object. Then it prints the Minimum System Voltage detected by the device at boot. Last it enters a loop where it prints the current Vbus voltage each second.

```csharp
I2cConnectionSettings settings = new I2cConnectionSettings(1, Bq25798.DefaultI2cAddress);
I2cDevice device = I2cDevice.Create(settings);

using (Bq25798 charger = new Bq25798(device))
{
    Debug.WriteLine("");
    Debug.WriteLine($"BQ25798 connected to I2C{device.ConnectionSettings.BusId}");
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
