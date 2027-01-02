# Sensirion SPS30 Particulate Matter Sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Sps30.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Sps30/)

This is a library to interact with the Sensirion SPS30 Particulate Matter Sensor. Currently, only the UART interface using the SHDLC protocol is implemented. The SPS30 also supports I2C.

Learn how to configure serial communication with this device in the .NET nanoFramework [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html).

![sps30-image.png](./sps30-image.png)

## Documentation

* The datasheet for this sensor can be found [here](https://sensirion.com/media/documents/8600FF88/616542B5/Sensirion_PM_Sensors_Datasheet_SPS30.pdf)

## Wiring

Example using the SPS30's 3.3 V-logic UART interface:

| Sensor connection | Pycom WiPy (ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| VDD (pin 1) | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| TX (pin 3, sensor output) | P4 / GPIO15 (MCU RX) | GP1 (pin 2, MCU RX) | PD2 (MCU RX) |
| RX (pin 2, sensor input) | P3 / GPIO4 (MCU TX) | GP0 (pin 1, MCU TX) | PC12 (MCU TX) |
| SEL (pin 4) | Leave floating for UART | Leave floating for UART | Leave floating for UART |
| GND (pin 5) | Supply GND and board GND | Supply GND and board GND | Supply GND and board GND |
| nanoFramework serial port | COM2 | COM1 (UART0) | COM5 (UART5) |

Check connector orientation in the datasheet; SEL connected to GND selects I2C instead. Use a supply rated for fan operation and do not obstruct the airflow. On STM32 or Pico, omit ESP32-specific imports/configuration and use the firmware's UART pins and COM port.

## Usage for the UART interface

**Important**: make sure you properly setup the UART pins for ESP32 before creating the `SerialPort`. For this, make sure you install the `nanoFramework.Hardware.Esp32` NuGet and use the `Configuration` class to configure the pins:

```csharp
Configuration.SetPinFunction(4, DeviceFunction.COM2_TX);
Configuration.SetPinFunction(15, DeviceFunction.COM2_RX);
```

Initialize the `SerialPort`, wrap it in the `ShdlcProtocol`, then pass to the `Sps30Sensor`:

```csharp
var serial = new SerialPort("COM2", 115200, Parity.None, 8, StopBits.One);
var shdlc = new ShdlcProtocol(serial, timeoutInMillis: 10000);
var sps30 = new Sps30Sensor(shdlc);
```

Use the `sps30` to interact with the sensor, e.g.:

```csharp
var version = sps30.ReadVersion();
Debug.WriteLine($"SPS30 detected: {version}");
```

Collect a measurement reliably:

```csharp
try { sps30.StopMeasurement(); } catch { } // In case already measuring from a previous run
sps30.StartMeasurement(MeasurementOutputFormat.Float);
Thread.Sleep(5000); // SPS30 requires some time before it can sample data
var measurement = sps30.ReadMeasuredValues();
Debug.WriteLine($"Measurement: {measurement}");
```

The above would output the following:

```text
SPS30 detected: ID=00080000, serial=4E1AD1BB796C64C5, version=Firmware V2.1, Hardware V7, SHDLC V2.0, status=RawRegister: 0, FanSpeedOutOfRange: False, LaserFailure: False, FanFailureBlockedOrBroken: False, cleaninginterval=604800
Measurement: MassConcentration [µg/m³] PM1.0=2.00064229965, PM2.5=5.78215932, PM4.0=8.74958038, PM10.0=9.3430643, NumberConcentration [#/cm³] PM0.5=5.54537582, PM1.0=12.034433364, PM2.5=15.72880268, PM4.0=16.44550895, PM10.0=16.58645629, TypicalParticleSize[nm]=675.40591955
```

Check out the sample for more information.

