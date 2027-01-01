# Plantower PMS5003 particulate-matter sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Pms5003.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Pms5003/)

The PMS5003 measures PM1.0, PM2.5, and PM10 mass concentration and particle counts in six size bins. This binding reads the sensor's 32-byte active-reporting frames over UART and validates the frame header, length, and checksum.

Learn how to configure serial communication with this device in the .NET nanoFramework [UART guide](https://docs.nanoframework.net/content/getting-started-guides/uart-explained.html).

## Documentation

- [PMS5003 data manual](https://www.digikey.com/htmldatasheets/production/2903006/0/0/1/pms5003-series-manual.html)

## Wiring

| PMS5003 | ESP32-C3 Super Mini | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY | Notes |
|---|---|---|---|---|
| Pin 1 VCC | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply | Sensor power |
| Pin 2 GND | Supply and board GND | Supply and board GND | Supply and board GND | Common ground |
| Pin 4 RXD | GPIO21 (TX) | GP0 (pin 1, TX) | PC12 (TX) | Optional for active-reporting mode |
| Pin 5 TXD | GPIO20 (RX) | GP1 (pin 2, RX) | PD2 (RX) | Sensor data to MCU RX |
| Pin 3 SET | GPIO3 | GP20 (pin 26) | PD3 | Driven high for normal operation |
| Pin 6 RESET | GPIO2 | GP21 (pin 27) | PD4 | Driven high to keep the sensor out of reset |
| nanoFramework serial port | COM2 | COM1 (UART0) | COM5 (UART5) | Update the sample's port name |

The PMS5003 UART uses 9600 baud, 8 data bits, no parity, and one stop bit. Configure the ESP32 UART pin functions before opening `SerialPort`. After reset, allow 30 seconds for the fan and measurement chamber to stabilize before reading the first frame.

Pico/STM32 use firmware-assigned UART pins and do not need ESP32-specific imports/configuration. Update the SET/RESET GPIOs and COM name to match the selected column.

## Usage

```csharp
const int Reset = 2;
const int Set = 3;

GpioController gpioController = new GpioController();
GpioPin resetPin = gpioController.OpenPin(Reset, PinMode.Output);
GpioPin setPin = gpioController.OpenPin(Set, PinMode.Output);
setPin.Write(PinValue.High);
resetPin.Write(PinValue.Low);
Thread.Sleep(100);
resetPin.Write(PinValue.High);
Thread.Sleep(30000); // Allow the fan and measurement chamber to stabilize.
Configuration.SetPinFunction(Gpio.IO20, DeviceFunction.COM2_RX);
Configuration.SetPinFunction(Gpio.IO21, DeviceFunction.COM2_TX);

SerialPort serialPort = new SerialPort("COM2", Pms5003.DefaultBaudRate, Parity.None, 8, StopBits.One);
serialPort.ReadTimeout = 5000;
serialPort.Open();
Pms5003 sensor = new Pms5003(serialPort);

PmsReading reading = sensor.Read();
Debug.WriteLine($"PM2.5: {reading.Pm2Point5Atmospheric} ug/m3");
```

`Read()` synchronizes to the next frame header. A serial timeout is surfaced by `SerialPort`; malformed frames throw `InvalidOperationException`. Dispose the sensor to dispose its serial port, or pass `shouldDispose: false` to retain ownership.