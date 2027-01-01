# TLC1543 - 10-bit ADC with 11 input channels

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Tlc1543.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Tlc1543/)

High-speed 10-bit switched-capacitor successive-approximation A/D Converter with 14 channels (11 inputs and 3 self-test channels)

Learn about this binding's technologies in the .NET nanoFramework [SPI guide](https://docs.nanoframework.net/content/getting-started-guides/spi-explained.html), [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html) and [ADC guide](https://docs.nanoframework.net/content/getting-started-guides/adc-explained.html).

## Documentation

- TLC1542/3 [Datasheet](https://www.ti.com/lit/ds/symlink/tlc1543.pdf)

## Wiring

Example for a TLC1543 operated from a regulated 5 V supply:

| ADC signal | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| VCC | External regulated 5 V | External regulated 5 V | External regulated 5 V |
| GND | Supply GND and board GND | Supply GND and board GND | Supply GND and board GND |
| ADDRESS (MOSI) | GPIO23 through 3.3-to-5 V translation | GP19 (pin 25) through 3.3-to-5 V translation | PE6 through 3.3-to-5 V translation |
| DATA OUT (MISO) | GPIO19 through 5-to-3.3 V translation | GP16 (pin 21) through 5-to-3.3 V translation | PE5 through 5-to-3.3 V translation |
| I/O CLOCK | GPIO18 through 3.3-to-5 V translation | GP18 (pin 24) through 3.3-to-5 V translation | PE2 through 3.3-to-5 V translation |
| CS | GPIO25 through 3.3-to-5 V translation | GP17 (pin 22) through 3.3-to-5 V translation | PE3 through 3.3-to-5 V translation |
| nanoFramework SPI bus | 1 | 1 (hardware SPI0) | 4 (SPI4) |

Use level translators suitable for SPI and the ADC's input/output thresholds; a resistor divider is not a complete interface solution. Connect REF+ and REF- to valid references, and analog signals to A0-A10 within the datasheet limits. EOC is not used by this binding. Update the code's chip select and bus to match. Only ESP32 needs ESP32-specific pin configuration; other boards use firmware-assigned pins/buses.

## Usage

### Simple Line finding algorithm with ADC usage

This sample shows how to calculate position of line under matrix of 5 IR sensors with the help of TLC1543 ADC. In this case it's AlphaBot2 Pi from WaveShare with ITR-20001 IR sensors.

### Initialization

```csharp
SpiDevice spi = SpiDevice.Create(new SpiConnectionSettings(1, 5) { DataBitLength = Tlc1543.SpiDataBitLength });
```

### Changing Charge Channel

```csharp
adc.ReadPreviousAndChargeChannel(channels[0]);
```

You can set ChargeChannel to one of the Self Test channels (if you really know what you're doing you can also set it to one of the normal channels - but remember that this may amplify noise going from one channel to the other) if you know exactly what range of values you're expecting on polled channels (less interference on channels with fast changing but weak signals). Default set for SelfTest512 as that's the middle of 10 bit range.

### Getting data

```csharp
int values = adc.ReadPreviousAndChargeChannel(channels[0]);
```

Simple way of reading values into just made list.

### Calculating position

```csharp
for (int i = 0; i < values.Count; i++)
{
    if (values[i] < 300)
    {
        lineAverage += (i - 2);
        onLine++;
    }
}
```

To find where under our matrix is line we need to check values given out from sensors depending on where they are pointing.

- Pointing at sky gives us values ranging from 0 to 50
- Keeping it close to white paper gives values bigger than 600
- Placing it pointed at black tape - taped on white paper(for contrast) gives values ranging from 150 to 250 on sensor exactly above line

So to simplfy things we assume that when we run this program we won't be pointing our sensor matrix at the sky and we will keep it at a flat surface.

Next thing is to calculate average from sensors for when there are more than one sensors seeing line.

For example when first and second sensor sees line values will be

- on first loop `lineAverage = -2` and `onLine = 1`;
- on second loop `lineAverage = -3` and `onLine = 2`;

And now with this data we can calculate linePosition

```csharp
double linePosition = ((double)lineAverage / (double)onLine);
```

`linePosition = -1.5`

and we now know that the line is somewhere between first and second sensor. By using `(i - 2)` in our loop we moved values that the third sensor now indicates middle of the matrix, values less than zero are left from the middle and values above are on the right side. If we would have seven sensor matrix we would move those values by 3. Nine sensors? Move it by 4 - simple as that.

## Binding Notes

Only mode implemented is Fast Mode 1 (10 clocks and !ChipSelect high between conversion cycles).
Respective timing diagram can be seen on figure 9 in datasheet.

It is possible to change ADC charge channel.

```csharp
adc.ReadPreviousAndChargeChannel(channels[0]);
```

Using EndOfConversion mode is not yet supported.
