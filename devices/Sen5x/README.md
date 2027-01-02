# Sensirion SEN5x series module

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Sen5x.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Sen5x/)

This is a library to interact with the Sensirion SEN5x Environmental Node.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

Description from its [product page](https://developer.sensirion.com/sensirion-products/sen5x-environmental-sensor-node/):

> The SEN5x environmental node is a straightforward, all-in-one sensor solution platform for the accurate measurement of various environmental parameters, such as particulate matter, volatile organic compounds (VOCs), oxidizing gases, such as nitrogen oxide compounds (NOx), as well as humidity & temperature. Thanks to proprietary algorithms, the module enables straightforward integration into various applications. This allows device manufacturers to save valuable project time and personnel resources and focus on their core competencies. End customers receive reliable air quality measurement data based on the SEN5x and benefit from improved air quality to increase health and comfort.

![Sen5x-image.png](./Sen5x-image.png)

## Documentation

Refer to the official [datasheet](https://sensirion.com/media/documents/6791EFA0/62A1F68F/Sensirion_Datasheet_Environmental_Node_SEN5x.pdf) and [product page](https://developer.sensirion.com/sensirion-products/sen5x-environmental-sensor-node/).

There are three variants at the time of this writing:

* `SEN50-SDN-T`, which outputs: Particulate Matter
* `SEN54-SDN-T`, which outputs: Particulate Matter, Relative Humidity, Temperature, VOC Index
* `SEN55-SDN-T`, which outputs: Particulate Matter, Relative Humidity, Temperature, VOC Index, NOx Index

**Note that only the `SEN54-SDN-T` variant has been tested at this time.** Even though the NOx-specific methods have been made available, they have not been tested.

## Wiring

Connect the SEN5x to an I2C bus as follows. The ESP32 pins match the example below; for other boards, use their I2C bus pins.

| SEN5x connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Pin 1 (VDD) | Regulated 5 V supply (4.5-5.5 V) | Regulated 5 V supply (4.5-5.5 V) | Regulated 5 V supply (4.5-5.5 V) |
| Pin 2 (GND) | Board and supply GND | Board and supply GND | Board and supply GND |
| Pin 3 (SDA) | GPIO21 | GP4 (pin 6) | PB9 |
| Pin 4 (SCL) | GPIO22 | GP5 (pin 7) | PB8 |
| Pin 5 (SEL) | GND to select I2C | GND to select I2C | GND to select I2C |
| Pin 6 (NC) | Leave unconnected | Leave unconnected | Leave unconnected |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Use a suitable sensor cable and check the connector orientation against the [datasheet](https://sensirion.com/media/documents/6791EFA0/62A1F68F/Sensirion_Datasheet_Environmental_Node_SEN5x.pdf); do not rely on wire colors for an unidentified cable. The sensor requires a 5 V supply, not 3.3 V. Ensure SDA and SCL have appropriate I2C pull-ups to a voltage compatible with both the sensor and board (for example, 3.3 V for a 3.3 V ESP32), and check any pull-ups already present on an adapter. Use a level shifter if signal levels are incompatible.

## Usage

The example project is built for ESP32 and therefore uses the `nanoFramework.Hardware.Esp32` package to configure the correct pins for the I2C interface:

```csharp
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

On STM32, Raspberry Pi Pico and other non-ESP32 boards, the `nanoFramework.Hardware.Esp32` package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the I2C SDA/SCL pins and bus number assigned by your board's firmware.

Create the `I2cConnectionSettings` using correct I2C bus, address and speed. You can use the constants on the `Sen5xSensor` class for the defaults. Create the `I2cDevice` and pass that to the `Sen5xSensor` to create the instance to work with:

```csharp
var settings = new I2cConnectionSettings(1, Sen5xSensor.DefaultI2cAddress, Sen5xSensor.DefaultI2cBusSpeed);
var i2c = new I2cDevice(settings);
var sensor = new Sen5xSensor(i2c);
```

Use `sensor` for all interactions with the SEN5x sensor. The following starts the measurements, reads and prints measurements as they become ready:

```csharp
sensor.StartMeasurement();
while (true)
{
    if (sensor.ReadDataReadyFlag())
    {
        var measurement = sensor.ReadMeasurement();
        Debug.WriteLine(measurement.ToString());
    }
    Thread.Sleep(1000);
}
```

Make sure to refer to the datasheet when using the more advanced features.