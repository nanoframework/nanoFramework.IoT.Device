# nRF24L01 - Single Chip 2.4 GHz Transceiver

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Nrf24l01.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Nrf24l01/)

The nRF24L01 is a single chip radio transceiver for the world wide 2.4 - 2.5 GHz ISM band.

Learn about this binding's technologies in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- The bindging datasheet can be found [here](https://cdn.datasheetspdf.com/pdf-down/N/R/F/NRF24L01-Nordic.pdf)

## Board

![Sensor picture](./sensor.jpg)

## Hardware Required

- nRF24L01 × 2
- Male/Female Jumper Wires

## Wiring

The example uses two radios. Each table cell lists **sender / receiver** connections. ESP32 and Pico use separate SPI buses; on STM32 both radios share SPI4 with separate CSN, CE and IRQ GPIOs. Update both device constructors and bus numbers for the selected board.

![Two nRF24L01 radios connected to an ESP32](./esp32-nrf24l01-wiring.svg)

| Radio pin | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| VCC | 3.3 V / 3.3 V | 3V3(OUT) / 3V3(OUT) | 3.3 V / 3.3 V |
| GND | GND / GND | GND / GND | GND / GND |
| MOSI | GPIO23 / GPIO13 | GP19 / GP11 | PE6 / PE6 |
| MISO | GPIO19 / GPIO27 | GP16 / GP12 | PE5 / PE5 |
| SCK | GPIO18 / GPIO14 | GP18 / GP10 | PE2 / PE2 |
| CSN | GPIO21 / GPIO22 | GP17 / GP13 | PE3 / PE4 |
| CE | GPIO25 / GPIO26 | GP20 / GP14 | PD3 / PD4 |
| IRQ | GPIO32 / GPIO33 | GP21 / GP15 | PD5 / PD6 |
| nanoFramework SPI bus | 1 / 2 | 1 (SPI0) / 2 (SPI1) | 4 (SPI4) / 4 (SPI4) |

Use a stable 3.3 V supply sized for both modules and connect all grounds together. A local decoupling capacitor at each module can help with supply fluctuations.

## Usage

### Code

For ESP32, install the `nanoFramework.Hardware.Esp32` NuGet package and configure both buses before creating the `SpiDevice` instances:

```csharp
using nanoFramework.Hardware.Esp32;

Configuration.SetPinFunction(23, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(19, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(18, DeviceFunction.SPI1_CLOCK);
Configuration.SetPinFunction(13, DeviceFunction.SPI2_MOSI);
Configuration.SetPinFunction(27, DeviceFunction.SPI2_MISO);
Configuration.SetPinFunction(14, DeviceFunction.SPI2_CLOCK);
```

On STM32, Raspberry Pi Pico and other non-ESP32 boards, the `nanoFramework.Hardware.Esp32` package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the SPI pins and bus numbers assigned by your board's firmware, and select appropriate GPIOs for chip select, CE and IRQ. For this two-bus example, check that your firmware exposes both SPI buses.

```csharp

SpiConnectionSettings senderSettings = new SpiConnectionSettings(1, 21)
{
    ClockFrequency = Nrf24l01.SpiClockFrequency,
    Mode = Nrf24l01.SpiMode
};

SpiConnectionSettings receiverSettings = new SpiConnectionSettings(2, 22)
{
    ClockFrequency = Nrf24l01.SpiClockFrequency,
    Mode = Nrf24l01.SpiMode
};
var senderDevice = SpiDevice.Create(senderSettings);
var receiverDevice = SpiDevice.Create(receiverSettings);

// SPI Device, CE Pin, IRQ Pin, Receive Packet Size
using (Nrf24l01 sender = new Nrf24l01(senderDevice, 25, 32, 20))
{
    using (Nrf24l01 receiver = new Nrf24l01(receiverDevice, 26, 33, 20))
    {
        // Set sender send address, receiver pipe0 address (Optional)
        byte[] receiverAddress = Encoding.UTF8.GetBytes("NRF24");
        sender.Address = receiverAddress;
        receiver.Pipe0.Address = receiverAddress;

        // Binding DataReceived event
        receiver.DataReceived += Receiver_ReceivedData;

        // Loop
        while (true)
        {
            sender.Send(Encoding.UTF8.GetBytes("Hello! nanoFramework"));

            Thread.Sleep(2000);
        }
    }
}

private static void Receiver_ReceivedData(object sender, DataReceivedEventArgs e)
{
    var raw = e.Data;
    var msg = Encoding.UTF8.GetString(raw, 0, raw.Length);

    Debug.Write("Received Raw Data: ");
    foreach (var item in raw)
    {
        Debug.Write($"{item} ");
    }
    Debug.WriteLine();

    Debug.WriteLine($"Message: {msg}");
    Debug.WriteLine();
}
```

### Result

![Sample result](./RunningResult.jpg)
