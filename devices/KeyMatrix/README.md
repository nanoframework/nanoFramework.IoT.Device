# Key Matrix

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.KeyMatrix.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.KeyMatrix/)

An M×N key matrix driver.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

(M is number of output pins and N is number of input pins.)

## Documentation

These key matrices look like this:

![4x4-Keypad](./4x4-Keypad-1.jpg)

This is a 4×4 matrix. And [here is the schematic](https://www.waveshare.com/w/upload/e/ea/4x4-Keypad-Schematic.pdf)

You can connect any M×N key matrix, theoretically, by using M+N GPIO pins.

You can also use any compatible GPIO controller like [Mcp23xxx](../Mcp23xxx) instead of native controller.

- [How Key Matrices works](http://pcbheaven.com/wikipages/How_Key_Matrices_Works/)
- [4x4 Keypad](https://www.waveshare.com/wiki/4x4_Keypad)

## Wiring

For a passive 4x4 keypad, connect R1-R4 to the four `outputs` pins and C1-C4 to the four `inputs` pins, in array order. The original GPIO example below uses outputs 26, 19, 13, 6 and inputs 21, 20, 16, 12; use those connections only with a GPIO controller that provides these pins.

These original pin numbers are **not a classic ESP32 pinout**: GPIO6 is normally connected to flash, GPIO20 does not exist, and GPIO16 can be reserved for PSRAM. The following table gives board-specific alternatives; adapt the pin arrays locally when using one of these boards.

| Keypad connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Row outputs R1-R4 | GPIO23, 22, 21, 19 | GP10, 11, 12, 13 (pins 14-17) | PA0, PA1, PA4, PA5 |
| Column inputs C1-C4 | GPIO32, 33, 34, 35 | GP14, 15, 16, 17 (pins 19-22) | PA6, PA7, PB0, PB1 |

Verify row/column order with the keypad schematic or continuity testing. Add pull-down resistors from each column to GND; classic ESP32 GPIO34/35 have no internal pull-downs. A passive matrix needs no VCC connection.

With an MCP23017, use expander-local GPIO numbers 0-15 rather than MCU pin numbers. For example, wire R1-R4 to GPA0-GPA3 (0-3) and C1-C4 to GPA4-GPA7 (4-7). The original arrays retained in the MCP23017 snippet below exceed that range and must be adapted before running it.

## Usage

You need to create 2 lists of int, one for the input and one for the output.

```csharp
int[] outputs = new int[] { 26, 19, 13, 6 };
int[] inputs = new int[] { 21, 20, 16, 12 };
KeyMatrix mk = new KeyMatrix(outputs, inputs, TimeSpan.FromMilliseconds(20));
```

You can use as well any GpioController like the MCP23017 in the following example

```csharp
var settings = new System.Device.I2c.I2cConnectionSettings(1, 0x20);
var i2cDevice = System.Device.I2c.I2cDevice.Create(settings);
var mcp23017 = new Iot.Device.Mcp23xxx.Mcp23017(i2cDevice);
GpioController gpio = new GpioController(PinNumberingScheme.Logical, mcp23017);
int[] outputs = new int[] { 26, 19, 13, 6 };
int[] inputs = new int[] { 21, 20, 16, 12 };
KeyMatrix mk = new KeyMatrix(outputs, inputs, TimeSpan.FromMilliseconds(20), gpio, true);
```

## Read on Key

To read a key, just the `ReadKey` function:

```csharp
KeyMatrixEvent? key = mk.ReadKey();
```

KeyMatrixEvent contains the event that happened. Please note that ReadKey is blocked up to the moment an event is detected.

## Event based approach

`KeyMatrix` supports events. Just subscribe to the event and have a function to handle the events:

```csharp
Debug.WriteLine("This will now start listening to events and display them for 60 seconds.");
mk.KeyEvent += KeyMatrixEventReceived;
mk.StartListeningKeyEvent();
Thread.Sleep(60000);

mk.StopListeningKeyEvent();

void KeyMatrixEventReceived(object sender, KeyMatrixEvent keyMatrixEvent)
{
    // Do something here, you have an event!
}
```

## Tips and tricks

- Using diodes(eg. 1N4148) for each button prevents "ghosting" or "masking" problem.
- Input pins need pull-down resistors connect to ground if your MCU doesn't have it. So you need to have a pull-down on a the MCU for example.
- If your key matrix doesn't work well, try to swap output and input pins. Some includes diodes and if they are used the reverse way won't work properly.

## Key Matrix Samples

This shows how to connect the matrix.

**Important**: Please make you don't forget to place a pull down on the input matrix.

## Connection using on-board GPIO

![Connection using MCU](./4x4kb.png)

## Connection using MCP23017

![Connection using a MCP23017](./4x4kb_via_mcp23017.png)
