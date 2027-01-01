# AHT10/15/20/21 - Temperature and humidity sensor modules

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ahtxx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ahtxx/)

The AHT10/15, AHT20 and AHT21 sensors are high-precision, calibrated temperature and relative humidity sensor modules with an I2C digital interface. For a combined AHT21 and ENS160 module, see the [ENS160 sample](../Ens160/README.md).

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

### Supported Devices

The binding supports the following types:

* [AHT10](http://www.aosong.com/en/products-40.html)
* [AHT15](http://www.aosong.com/en/products-45.html)
* [AHT20](http://www.aosong.com/en/products-32.html)
* AHT21

### Functions

The binding supports the following sensor functions:

* acquiring the temperature and relative humidty readings
* reading status
* issueing calibration and reset commands

### Sensor classes

You need to choose the class depending on the sensor type.

|Sensor|Required class|
|-----|---------------|
|AHT10|Aht10          |
|Aht15|Aht10          |
|Aht20|Aht20          |
|AHT21|Aht21          |

## Wiring

Example for an AHTxx module specified for 3.3 V operation:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Check the exact sensor/module supply range and keep I2C pull-ups at 3.3 V. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware-assigned SDA/SCL pins and bus.

The AHTxx sensor is wired to the I2C interface (SCL/SDA) of the MCU. The sensor is supplied with 3.3V to comply with the 3.3V interface level of the MCU.

![Sample wiring](./Ahtxx_sample.png)

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C bus you want to use.

The binding gets instantiated using an existing `I2cDevice` instance. The AHT-sensor modules support only the default I2C address.

Setup for an AHT20 sensor module:

```csharp
const int I2cBus = 1;
I2cConnectionSettings i2cSettings = new I2cConnectionSettings(I2cBus, Aht20.DefaultI2cAddress);
I2cDevice i2cDevice = I2cDevice.Create(i2cSettings);
Aht20 sensor = new Aht20(i2cDevice);
```

The temperature and humidity readings are acquired by using the following methods:

```csharp
public Temperature GetTemperature()
public RelativeHumidity GetHumidity()
public void GetMeasurements(out Temperature temperature, out RelativeHumidity humidity)
```

Use `GetMeasurements` to obtain both values from one conversion. Allow at least one second between conversions to limit self-heating. See the [sample application](./samples/Program.cs).
