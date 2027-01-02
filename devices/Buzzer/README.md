# Buzzer - Piezo Buzzer Controller

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Buzzer.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Buzzer/)

This device binding allows playing certain tones using piezo buzzer. It uses PWM with 50% duty cycle and various frequencies.

Learn how to control pulse frequency and duty cycle in the .NET nanoFramework [PWM guide](https://docs.nanoframework.net/content/getting-started-guides/pwm-explained.html).

Piezo buzzers with three pins supported as well as piezo buzzers with two pins.

## Device Family

This binding was tested on two types of piezo buzzers. First type of buzzer has two pins *vcc* and *gnd*. Second type of buzzers has addition *signal* pin.

## Wiring

Example for a passive buzzer module with a **3.3 V-compatible control input**:

| Module connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| Signal/PWM | GPIO21 | GP16 (pin 21, PWM slice 0 A) | PB7 (TIM4 CH2) |
| GND | Board and supply GND | Board and supply GND | Board and supply GND |
| VCC | Module's rated supply | Module's rated supply | Module's rated supply |

Use a module or transistor driver when buzzer current exceeds GPIO limits. A small two-terminal piezo can be connected through a suitable series resistor only if its loading is safe for the GPIO; magnetic buzzers need an appropriate driver and inductive protection. Active buzzers usually cannot reproduce arbitrary pitches. Update the pin/PWM channel for your board. Pico/STM32 do not need ESP32-specific imports/configuration; use the firmware-supported PWM pin and timer/channel.

## Usage

The  `Buzzer`  class can use either software or hardware PWM. This is done fully transparently by the initialization.

If you want to use the software PWM, you have to call the constructor that takes in one integer: `public Buzzer(int pinNumber)`.

To use the hardware PWM, make sure you reference correctly the chip and channel you want to use, and call the constructor that takes two integers (chip and channel).

Also you could explicitly pass a PwmChannel if you want to construct that yourself.

Here's an example how you could use `Buzzer`.

```csharp
using (Buzzer buzzer = new Buzzer(21)); // Initialize buzzer with software PWM connected to pin 21.
{
    buzzer.PlayTone(440, 1000); // Play tone with frequency 440 hertz for one second.
}
```

> **Important** Depending on your platform, you may have to setup the pins properly. In case of ESP32, use the `nanoFramework.Hardware.Esp32` nuget then configure the pin properly like `Configuration.SetPinFunction(21, DeviceFunction.PWM1);`. That should be done before creating the Buzzer. 

`Buzzer` allows to play tone for certain duration like in example above.
Or you could start tone playing, perform some operation and then stop tone playing like in a following example.

```csharp
using (Buzzer buzzer = new Buzzer(21));
{
    buzzer.StartPlaying(440);
    Thread.Sleep(1000);
    buzzer.StopPlaying();
}
```

The result will be the same as in previous example.

`Buzzer` allows you to play only single tone at a single moment. If you will call `SetFrequency` sequentially with a different frequencies then the last call will override previous calls. Following example explains it.

```csharp
using (Buzzer buzzer = new Buzzer(21)); // Initialize buzzer with software PWM connected to pin 21.
{
    buzzer.StartPlaying(440);
    Thread.Sleep(1000);
    buzzer.StartPlaying(880);
    Thread.Sleep(1000);
    buzzer.StopPlaying();
}
```

This example will play tone with frequency 440 for a second and then will play tone with a frequency 880 for a second.

## Example of Alphabet song played using Buzzer

### Schematic

You have 2 types of buzzers. Those with 2 pins only and those with 3 pins.
For a three-pin module, connect its 3.3 V-compatible *signal* input to the selected PWM GPIO, *vcc* to the module's rated supply and *gnd* to shared ground. For a two-pin buzzer, use a suitable driver unless its electrical loading is explicitly safe for direct GPIO drive; see the wiring precautions above. The picture is illustrative and does not establish voltage/current compatibility.

Use a passive buzzer for variable-pitch melodies; active buzzers generate their own fixed tone.

![schema](./Buzzer.Samples.wiring.png)

### Code

This sample contains a wrapper on a Buzzer called `MelodyPlayer`.

#### MelodyPlayer and MelodyElement

To create an instance of a MelodyPlayer use following line:

```csharp
MelodyPlayer player = new MelodyPlayer(new  Buzzer(26));
```

Constructor takes a single parameter type of `Buzzer`.

After initialization MelodyPlayer allows playing melody represented by sequence of `MelodyElement` objects.
MelodyElement is a base class for two types of elements:

* `NoteElement` - It will be played. So in a constructor it accepts `Note` and `Octave` to determine frequency of the sound and `Duration` to determine duration of the sound.
* `PauseElement` - It's supposed to make a pause between two NoteElements so it's only have duration of pause as constructor parameter.

#### How to use

Following example demonstrates how to create MelodyElement sequence and how to play it using MelodyPlayer:

```csharp
IListMelodyElement sequence = new ListMelodyElement()
{
    new NoteElement(Note.C, Octave.Fourth, Duration.Quarter),
    new PauseElement(Duration.Quarter),
    new NoteElement(Note.C, Octave.Fourth, Duration.Quarter)
};

using (var player = new MelodyPlayer(new Buzzer(21)))
{
    player.Play(sequence, 100);
}
```

`Play` method MelodyPlayer accepts a sequence of MelodyElements as the first parameter and a tempo as the second.
Tempo is an amount of quarter notes per minute. So the more tempo is the quicker melody will be played.

Also there is an overload of `MelodyPlayer.Play` with 3 parameters: MelodyElement sequence, tempo and transposition value. Transposition increases or decreases every tone of melody sequence by desired amount of semitones. For example: following line will decrease every tone of sequence by one octave since octave consists of 12 semitones.

```csharp
player.Play(sequence, 100, -12);
```

#### Parallel buzzer playing

As far as `MelodyPlayer.Play` method is not asynchronous, calls of this method are wrapped by task like this:

```csharp
var player1 = new MelodyPlayer(new Buzzer(21));
player1.Play(AlphabetSong, 100, -12);
player1.Play(AlphabetSong, 100);
```

This approach allows playing two melodies independently however example above plays a single melody in the same time using two different buzzers.

#### Alphabet song

Presented sample plays Alphabet song using two buzzers. The song is hardcoded in a `Buzzer.Sample.cs` file as a sequence of MelodyElements. Read more about Alphabet song on [Wikipedia](https://en.wikipedia.org/wiki/Alphabet_song)