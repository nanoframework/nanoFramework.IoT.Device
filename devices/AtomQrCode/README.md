# M5Stack ATOM QR Code reader

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.AtomQrCode.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.AtomQrCode/)

This is a library to interact with the ATOM QR Code reader from M5Stack.

Learn how to configure serial communication with this device in the .NET nanoFramework [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html).

![atom-qr-reader.png](./atom-qr-reader.png)

## Documentation

* The module documentation can be found [here](https://docs.m5stack.com/en/atom/atomic_qr)

## Wiring

Example for the ATOMIC QR reader's TTL UART interface:

| Reader connection | M5Stack ATOM QR kit (ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| Reader TX to MCU RX | GPIO22 (kit wiring) | GP1 (pin 2, MCU RX) | PD2 |
| Reader RX from MCU TX | GPIO19 (kit wiring) | GP1 (pin 2, MCU RX) | PC12 |
| GND | Kit ground | Board and peripheral-supply GND | Board and reader supply GND |
| nanoFramework serial port | COM2 | COM1 (UART0) | COM5 (UART5) |

Use the kit's documented supply and connector pinout; on another board, power the reader separately as specified and verify 3.3 V UART compatibility. The ATOM example uses the existing kit connections, not arbitrary Grove pins. On STM32 or Pico, omit ESP32-specific imports/configuration and use the firmware's assigned UART pins and COM port.

## Usage

**Important**: make sure you properly setup the UART pins for ESP32 before creating the `QrCodeReader`. For this, make sure you install the `nanoFramework.Hardware.ESP32` NuGet:

```csharp
///////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the UART GPIOs
// the GPIOs below are the ones from the ATOM device that's part of the
// ATOM QR Code reader kit from M5Stack.
Configuration.SetPinFunction(22, DeviceFunction.COM2_RX);
Configuration.SetPinFunction(19, DeviceFunction.COM2_TX);
```

For other devices, like STM32, please make sure you're using the pins for the UART you want to use.

```csharp
using Iot.Device.AtomQrCode;
using nanoFramework.Hardware.Esp32;

// reader is connected to COM2
QrCodeReader reader = new QrCodeReader("COM2");
```

The reader offers various options to work with. Let's explore the most common usage scenarios.

### Reading a barcode

To perform readings "on-demand" the trigger mode has to be set to `Host` and then calling `TryReadBarcode()`.

```csharp
// set scan mode to HOST so it reads on request
reader.TriggerMode = TriggerMode.Host;

// try reading barcode
string code;

if (reader.TryReadBarcode(out code))
{
    Debug.WriteLine(code);
}
else
{
    Debug.WriteLine("*** failed to read barcode ***");
}
```

Upon successful decoding a barcode, it will return the barcode data. On failure an empty string is returned.

### Continuous scanning

For random readings when there is no previous knowledge when there is barcode present (for example on a kiosk) one has to set the trigger mode to `Automatic`, setup an event handler and then call `StartScanning()`.

```csharp
// set scan mode to AUTOSENSING 
reader.TriggerMode = TriggerMode.Autosensing;

// setup handler
reader.BarcodeDataAvailable += Reader_BarcodeDataAvailable;

// start scanning
reader.StartScanning();
```

The scanner will detect changes in the brightness of the surroundings and will trigger a reading when the brightness changes.
Upon successful decoding a barcode, an event is triggered with the barcode data on the respective argument.


```csharp
void Reader_BarcodeDataAvailable(object sender, BarcodeDataAvailableEventArgs e)
{
    Debug.WriteLine("*** barcode data received ***");
    Debug.WriteLine(e.BarcodeData);
}
```

### Settings and configurations

The library exposes several configurations and working options for the reader through properties and commands. Please explore the documentation here.

## Acknowledgments

The development of this library was kindly sponsored by [greenYng](https://greenyng.com/)!

![greenyng-logo.png](./greenyng-logo.png)
