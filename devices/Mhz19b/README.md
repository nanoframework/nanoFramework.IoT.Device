# MH-Z19B CO2-Sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mhz19b.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mhz19b/)

Binding for the MH-Z19B NDIR infrared gas module. The gas module measures the CO2 gas concentration in the ambient air.

Learn how to configure serial communication with this device in the .NET nanoFramework [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html).

## Documentation

[MH-Z19b Datasheet](https://www.winsen-sensor.com/d/files/infrared-gas-sensor/mh-z19b-co2-ver1_0.pdf)

## Wiring

The MH-Z19B gas module provides a UART interface with 3.3 V logic. Supply the module with regulated 5 V and share ground with the MCU.

![Mhz19B_bb](https://user-images.githubusercontent.com/71304298/149633116-bc10424b-8d61-439c-b059-b305dd3fbf05.png)

| MH-Z19B connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| Pin 6 (VIN) | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| Pin 7 (GND) | Supply and board GND | Supply and board GND | Supply and board GND |
| Pin 2 (RXD, sensor input) | GPIO33 (MCU TX) | GP0 (pin 1, MCU TX) | PC12 (MCU TX) |
| Pin 3 (TXD, sensor output) | GPIO32 (MCU RX) | GP1 (pin 2, MCU RX) | PD2 (MCU RX) |
| nanoFramework serial port | COM2 | COM1 (UART0) | COM5 (UART5) |

The ESP32 table matches the sample: GPIO32 is `COM2_RX` and GPIO33 is `COM2_TX`. Follow these assignments if the illustration uses different GPIOs. Use the selected column's COM name and UART pins. Pico/STM32 do not need the ESP32 hardware package, import or pin-function calls.

## Usage

**Important**: Make sure you install the `nanoFramework.Hardware.ESP32 nuget` and properly setup the UART pins especially for ESP32 before creating the `Serialport`.

The binding can be instantiated using an existing serial UART stream or with the name (e.g. ```COM2``` ) of the serial interface to be used.
If using an existing stream ```shouldDispose``` indicates whether the stream shall be disposed when the binding gets disposed.
If providing the name of the serial interface the connection gets closed and disposed when the binding is disposed.

```csharp
public Mhz19b(Stream stream, bool shouldDispose)
public Mhz19b(string uartDevice)
```

The CO2 concentration reading can be retrieved with

```csharp
public VolumeConcentration GetCo2Reading()
```

The sample application demonstrates the use of the binding API for sensor calibration.

**Note:** Refer to the datasheet for more details on sensor calibration **before** using the calibration API of the binding. You may decalibrate the sensor otherwise!

## Binding Notes

The binding supports the connection through an UART interface (e.g. ``COM2```) or (serial port) stream.
When using the UART interface the binding instantiates the port with the required UART settings and opens it.
The use of an existing stream adds flexibility to the actual interface that used with the binding.
In either case the binding supports all commands of the module.

**Make sure that you read the datasheet carefully before altering the default calibration behaviour.
Automatic baseline correction is enabled by default.**

An example of the expected output from the sample :
![ExpectedOutput](https://user-images.githubusercontent.com/71304298/149633134-001c57cf-f45a-4547-aa69-6248b8e16803.png)


