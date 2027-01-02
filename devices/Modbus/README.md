# Modbus - Machine to machine communication protocol

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Modbus.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Modbus/)

Modbus communication protocol addresses architectures for distributed automation systems across multiple market segments. It can be serial port based or network based. This implementation is serial port based but can be adjusted to support networking easily.

Learn how to configure serial communication with this device in the .NET nanoFramework [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html).

## Documentation

Modbus specifications can be found on the [Modbus organization website](https://www.modbus.org/specs.php).

## Wiring

Example for **Modbus RTU over RS-485**, using a transceiver module with 3.3 V-compatible MCU signals:

| Transceiver connection | ESP32 DevKit (ESP32-WROOM, no PSRAM) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| DI (driver input) | GPIO17 (MCU TX) | GP0 (pin 1, MCU TX) | PC12 (MCU TX) |
| RO (receiver output) | GPIO16 (MCU RX) | GP1 (pin 2, MCU RX) | PD2 (MCU RX) |
| DE and active-low RE | GPIO18 (COM2 RTS) | Managed by automatic-direction module; no MCU GPIO | Managed by automatic-direction module; no MCU GPIO |
| Logic supply/GND | 3.3 V/GND | 3V3(OUT)/GND | 3.3 V/GND |
| nanoFramework serial port | COM2 | COM1 (UART0) | COM5 (UART5) |

The ESP32 column matches the sample's COM2 configuration, including RTS for RS-485 direction control. GPIO16/17 can be reserved for PSRAM on other ESP32 boards; choose available pins and update the configuration on those boards.

Connect A/B to the RS-485 pair, not directly to UART GPIOs. Follow the transceiver's polarity labels, grounding/isolation, biasing and end-of-bus termination requirements. The binding uses `SerialPort.Mode` for direction control; it does not drive a separate GPIO. For the Pico and STM32 examples, use a compatible automatic-direction module and pass `mode: SerialMode.Normal` instead of the default `SerialMode.RS485`. Follow the module's instructions for DE/RE connections. On STM32 or Pico, omit ESP32-specific imports/configuration and use the firmware's UART pins/port. Modbus TCP uses networking instead and needs no RS-485 wiring.

## Usage

If you are using an ESP32, you must initialize the pins to use serial port like this:

```csharp
// SerialPort COM2
Configuration.SetPinFunction(16, DeviceFunction.COM2_RX);
Configuration.SetPinFunction(17, DeviceFunction.COM2_TX);
Configuration.SetPinFunction(18, DeviceFunction.COM2_RTS);
```

With an ESP32, you can almost use any pin for any function. When using an STM32 or other MCU, the pins are usually fixed. Refer to the documentation of your MCU to understand which pin to use.

### Modbus client

To initialize and use a Modbus client, you can do the following:

```csharp
// Modbus Client
var client = new ModbusClient("COM2");
client.ReadTimeout = client.WriteTimeout =2000;

client.WriteMultipleRegisters(2,0x5, new ushort[] {3,5,2,3 });
client.Raw(2, FunctionCode.Diagnostics, new byte[] {0x01,0x01,0x01,0x01 });

var data1 = client.ReadHoldingRegisters(2,0x7,4);
var data2 = client.ReadCoils(2,0x23,2);
```

For the automatic-direction modules in the Pico/STM32 wiring examples, initialize the client instead with:

```csharp
using System.IO.Ports;

// Pico: COM1. STM32F429I-DISCOVERY: use COM5 instead.
var client = new ModbusClient("COM1", mode: SerialMode.Normal);
```

As shown in the sample, you have the possibility to write multiple registers, use raw function and also ready multiple registers.

### Support for logging

This library uses `Microsoft.Extensions.Logging`. The `ModbusClient` exposes a `Logger` property you can assign with any `ILogger` implementation. When set, TX/RX frames and errors are logged. Function codes are rendered with readable names. Server-side logging is not implemented yet.

Minimal example:

```csharp
using Iot.Device.Modbus.Client;
using nanoFramework.Logging.Debug; // DebugLogger
using Microsoft.Extensions.Logging;

// Create client and attach a logger (use any ILogger implementation)
var client = new ModbusClient("COM2");
var logger = new DebugLogger("ModbusClient") { MinLogLevel = LogLevel.Debug };
client.Logger = logger;

// Operations now emit logs like:
// Reading ReadHoldingRegisters from Device ID2, Start Address7, Count4
// COM2 TX (1):02
// COM2 TX (8):020300070004 C5 F9
// COM2 RX (13):02030800000000000000003A C4
// Errors (if any) look like:
// COM2 RX (E): Modbus ErrorCode IllegalDataAddress
client.ReadHoldingRegisters(2,0x7,4);
```

You can plug any logging provider compatible with `Microsoft.Extensions.Logging` (for example, [nanoFramework.Logging](https://www.nuget.org/packages/nanoFramework.Logging/)).

### Modbus server

A server implementation is also available:

```csharp
// Modbus Server
var server = new ModbusServer(new Device(1), "COM2");
server.ReadTimeout = server.WriteTimeout =2000;
server.StartListening();
```

This server implementation will allow you to act as a server. It can be extended.

## Hardware implementation

When using Modbus with an RS485, you can for example use a MAX485 to make the interface between the traditional serial port and RS485:

![MAX485](MAX485.png)

## RS232 support

You can change the ```mode``` parameter in constructor to0 (SerialMode.Normal) if you're using Modbus over RS232
```csharp
// Modbus Client
var client = new ModbusClient("COM3",SerialMode.Normal); 
// Modbus Server
var server = new ModbusServer(new Device(1), "COM2",mode:SerialMode.Normal);
```

## Limitations

**NOTE:** nanoFramework only (currently) supports the "Modbus-RTU" protocol.
