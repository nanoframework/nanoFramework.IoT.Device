# MFRC522 - RFID reader

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Mfrc522.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Mfrc522/)

MFRC522 is a very cheap RFID/NFC reader for Iso 14443 Type A cards. Part of those cars are the [Mifare](../Card/Mifare) and [Ultralight](../Card/Ultralight) family. This reader implement the proprietary Mifare cryptography protocol and can be used transparently.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html), [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html), [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- MFRC5222 [Datasheet](https://www.nxp.com/docs/en/data-sheet/MFRC522.pdf)

## SPI wiring

The following ESP32 wiring matches the code below. These GPIO assignments are examples, not fixed defaults; use pins supported by your board and firmware.

| MFRC522 module pin | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| 3.3V / VCC | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA / SS / NSS (SPI chip select) | GPIO22 | GP17 (pin 22) | PE3 |
| SCK | GPIO19 | GP18 (pin 24) | PE2 |
| MOSI | GPIO23 | GP19 (pin 25) | PE6 |
| MISO | GPIO25 | GP16 (pin 21) | PE5 |
| RST | GPIO21 | GP20 (pin 26) | PD3 |
| IRQ | Not connected | Not connected | Not connected |
| nanoFramework SPI bus | 1 | 1 (SPI0) | 4 (SPI4) |

Check your module's pin labels and interface configuration before connecting it. Use 3.3 V logic and do not connect 5 V signals to the reader.

## Usage

MFRC522 supports SPI, I2C and UART (Serial Port). You can create the reader with any of those protocols.

**Note**: most of the popular boards you'll buy are SPI only. This documentation will focus on SPI. You have in the [samples](./samples) more information on how to setup I2C and UART.

### Interface testing

| Interface | Testing status |
| --- | --- |
| SPI | Thoroughly tested |
| I2C | Barely tested due to limited hardware availability |
| UART | Barely tested due to limited hardware availability |

### Creating the reader

On ESP32, install `nanoFramework.Hardware.Esp32` and configure the SPI pins before creating the SPI device. On STM32, Raspberry Pi Pico and other non-ESP32 boards, this package and pin configuration are not needed. Omit both `using nanoFramework.Hardware.Esp32;` and the `Configuration.SetPinFunction` calls, and use the SPI pins and bus number assigned by your board's firmware. Select appropriate chip-select and reset GPIOs for your board.

```csharp
using System.Device.Gpio;
using System.Device.Spi;
using Iot.Device.Mfrc522;
using nanoFramework.Hardware.Esp32;

GpioController gpioController = new GpioController();
// adjust the GPIO used for the hard reset
int pinReset = 21;

Configuration.SetPinFunction(23, DeviceFunction.SPI1_MOSI);
Configuration.SetPinFunction(25, DeviceFunction.SPI1_MISO);
Configuration.SetPinFunction(19, DeviceFunction.SPI1_CLOCK);

SpiConnectionSettings connection = new(1, 22);
// Here you can use as well MfRc522.MaximumSpiClockFrequency which is 10_000_000
// Anything lower will work as well
connection.ClockFrequency = 5_000_000;
SpiDevice spi = SpiDevice.Create(connection);
MfRc522 mfrc522 = new(spi, pinReset, gpioController, false);
```

The code creates an MFRC522 reader using GPIO21 for hardware reset and passes an explicit `GpioController`. See the [samples](./samples/) for more examples and card types.

You can get the version using the `Version` property.

```csharp
Debug.WriteLine($"Version: {mfrc522.Version}, version should be 1 or 2. Some clones may appear with version 0");
```

Keep in mind that having a version which is 0.0 doesn't necessary means that your reader is not working properly, if you bought a cheap copy of an original MFRC522, the internal version may not be recognized.

MFRC522 only supports ISO 14443 Type A. You can pull a card like this:

```csharp
bool res;
Data106kbpsTypeA card;
do
{
    res = mfrc522.ListenToCardIso14443TypeA(out card, TimeSpan.FromSeconds(2));
    Thread.Sleep(res ? 0 : 200);
}
while (!res);
```

As soon as a card will be detected, it will get out a `Data106kbpsTypeA` class which is a card. You will have the Unique Identifier from the card as well as the rest of the elements to help identifying it.

You can then create a Mifare card and fo operation on it:

```csharp
var mifare = new MifareCard(mfrc522, 0);
mifare.SerialNumber = card.NfcId;
mifare.Capacity = MifareCardCapacity.Mifare1K;
mifare.KeyA = MifareCard.DefaultKeyA;
mifare.KeyB = MifareCard.DefaultKeyB;

mifare.BlockNumber = 0;
mifare.Command = MifareCardCommand.AuthenticationB;
int ret = mifare.RunMifareCardCommand();
if (ret < 0)
{
    mifare.ReselectCard();
    Debug.WriteLine($"Error reading bloc: {mifare.BlockNumber}");
}
else
{
    mifare.Command = MifareCardCommand.Read16Bytes;
    ret = mifare.RunMifareCardCommand();
    if (ret >= 0)
    {
        if (mifare.Data is object)
        {
            Debug.WriteLine($"Bloc: {mifare.BlockNumber}, Data: {BitConverter.ToString(mifare.Data)}");
        }
    }
    else
    {
        mifare.ReselectCard();
        Debug.WriteLine($"Error reading bloc: {mifare.BlockNumber}");
    }
}
```

**Important**: you have to do the `ReselectCard()` operation every time you have a failure in reading or authentication. By default the card will stop responding. This behavior is wanted by design to make is longer to brute force the authentication mechanism. The [samples](./samples) shows a way how to find a key from known keys for [NDEF](../Card/Ndef) scenarios for example. Note that the sample is not fully optimize, it is to help understanding what as the mechanism behind.

## Other notes

- I2C and UART have limited test coverage as noted above; please report issues encountered with these interfaces.
- When using I2C, the address can be setup using the hardware pin, it's the reason why there is no default address.
- If you are using UART, it is more than strongly recommended to use as high as possible serial baud transfer.
