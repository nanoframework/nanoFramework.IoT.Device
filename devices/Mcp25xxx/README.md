# Mcp25xxx/MCP2515/MCP2565 device family - CAN bus

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mcp25xxx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mcp25xxx/)

**This binding is currently not finished. Please consider contributing to help us finish it.**

Learn about this binding's technologies in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

The MCP25XXX is a stand-alone CAN controller and includes features like faster throughput, databyte filtering, and support for time-triggered protocols.

## Documentation

- [MCP25625 PICtail Plus Daughter Board (ADM00617)](https://www.microchip.com/wwwproducts/DevTool/digikey/MCP25625)
- [MCP25625 Mini Can Bus Shield (MCP2515 compatible)](https://www.tindie.com/products/geraldjust/mcp25625-mini-can-bus-shield-mcp2515-compatible/)
- [CAN-BUS Shield](https://www.sparkfun.com/products/13262)
- [TotalPhase CAN tools](https://www.totalphase.com/protocols/can/)

MCP25XXX devices contain different markings to distinguish features like interfacing, packaging, and temperature ratings.  For example, MCP25625 contains a CAN transceiver. Please review specific datasheet for more information.

- MCP2515 [datasheet](http://ww1.microchip.com/downloads/en/devicedoc/21801e.pdf)
- MCP25625 [datasheet](http://ww1.microchip.com/downloads/en/DeviceDoc/20005282B.pdf)

## Wiring

Example for an MCP2515 CAN module with a **3.3 V-compatible MCU interface**:

| Module signal | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| GND | GND | GND | GND |
| SI/MOSI | GPIO23 | GP19 (pin 25) | PE6 |
| SO/MISO | GPIO19 | GP16 (pin 21) | PE5 |
| SCK | GPIO18 | GP18 (pin 24) | PE2 |
| CS | GPIO25 | GP17 (pin 22) | PE3 |
| INT, if used | GPIO27 | GP20 (pin 26) | PD3 |
| nanoFramework SPI bus | 1 | 1 (hardware SPI0) | 4 (SPI4) |

Power the controller and CAN transceiver according to the module schematic. Many modules use 5 V logic and require level shifting on their MCU interface; do not connect them directly to these boards. CANH/CANL connect to the CAN network, not GPIOs. Use a CAN transceiver, common reference ground where required and 120-ohm termination at each end of the bus. Match the driver's oscillator setting to the module crystal. Update the code's pins/bus; only ESP32 needs the ESP32 hardware package and pin configuration.

## Usage

**Important**: make sure you properly setup the SPI pins especially for ESP32 before creating the `SpiDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the SPI GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(22, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(23, DeviceFunction.SPI1_CLOCK);
// Make sure as well you are using the right chip select
```

For other devices like STM32, please make sure you're using the preset pins for the SPI bus you want to use. The chip select can as well be pre setup.

You can create a Mcp25625 device like this:

```csharp
SpiConnectionSettings spiConnectionSettings = new(1, 42);
SpiDevice spiDevice = SpiDevice.Create(spiConnectionSettings);
Mcp25625 mcp25xxx = new Mcp25625(spiDevice);
```

### Read all the registers

You can read all the registers like this:

```csharp
Debug.WriteLine("Read Instruction for All Registers");
Array addresses = Enum.GetValues(typeof(Address));

foreach (Address address in addresses)
{
    byte addressData = mcp25xxx.Read(address);
    Debug.WriteLine($"0x{(byte)address:X2} - {address,-10}: 0x{addressData:X2}");
}
```

to read a single register, just use the `Address` enum.

### RX Status

The RX status is available like this:

```csharp
Debug.WriteLine("Rx Status Instruction");
RxStatusResponse rxStatusResponse = mcp25xxx.RxStatus();
Debug.WriteLine($"Value: 0x{rxStatusResponse.ToByte():X2}");
Debug.WriteLine($"Filter Match: {rxStatusResponse.FilterMatch}");
Debug.WriteLine($"Message Type Received: {rxStatusResponse.MessageTypeReceived}");
Debug.WriteLine($"Received Message: {rxStatusResponse.ReceivedMessage}");
```

### Read Status

The Read status is available like this:

```csharp
Debug.WriteLine("Read Status Instruction");
ReadStatusResponse readStatusResponse = mcp25xxx.ReadStatus();
Debug.WriteLine($"Value: 0x{readStatusResponse:X2}");
Debug.WriteLine($"Rx0If: {readStatusResponse.HasFlag(ReadStatusResponse.Rx0If)}");
Debug.WriteLine($"Rx1If: {readStatusResponse.HasFlag(ReadStatusResponse.Rx1If)}");
Debug.WriteLine($"Tx0Req: {readStatusResponse.HasFlag(ReadStatusResponse.Tx0Req)}");
Debug.WriteLine($"Tx0If: {readStatusResponse.HasFlag(ReadStatusResponse.Tx0If)}");
Debug.WriteLine($"Tx0Req: {readStatusResponse.HasFlag(ReadStatusResponse.Tx0Req)}");
Debug.WriteLine($"Tx1If: {readStatusResponse.HasFlag(ReadStatusResponse.Tx1If)}");
Debug.WriteLine($"Tx1Req: {readStatusResponse.HasFlag(ReadStatusResponse.Tx1Req)}");
Debug.WriteLine($"Tx2Req: {readStatusResponse.HasFlag(ReadStatusResponse.Tx2Req)}");
Debug.WriteLine($"Tx2If: {readStatusResponse.HasFlag(ReadStatusResponse.Tx2If)}");
```

### Transmit a message

You can transmit a message like this:

```csharp
Debug.WriteLine("Transmit Message");

mcp25xxx.WriteByte(
    new CanCtrl(CanCtrl.PinPrescaler.ClockDivideBy8,
        false,
        false,
        false,
        OperationMode.NormalOperation));

byte[] data = new byte[] { 0b0000_0001, 0b0010_0011, 0b0100_0101, 0b0110_0111, 0b1000_1001 };

mcp25xxx.Write(
    Address.TxB0Sidh,
    new byte[]
    {
        new TxBxSidh(0, 0b0000_1001).ToByte(), new TxBxSidl(0, 0b001, false, 0b00).ToByte(),
        new TxBxEid8(0, 0b0000_0000).ToByte(), new TxBxEid0(0, 0b0000_0000).ToByte(),
        new TxBxDlc(0, data.Length, false).ToByte()
    });

mcp25xxx.Write(Address.TxB0D0, data);

// Send with TxB0 buffer.
mcp25xxx.RequestToSend(true, false, false);
cp25xxx.RequestToSend(false, false, true);
```

**Note**: You will find detailed way of using this binding in the [sample file](samples)

## Binding Notes

More details will be added in future PR once core CAN classes/interfaces are determined.
