# Home Assistant MQTT Integration

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.HomeAssistant.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.HomeAssistant/)

This binding provides a Home Assistant MQTT integration for .NET nanoFramework. It implements the [Home Assistant MQTT Discovery protocol](https://www.home-assistant.io/integrations/mqtt/#mqtt-discovery), automatically registering device entities in Home Assistant and keeping their state in sync over MQTT.

## Features

- **MQTT Discovery** — entities are automatically registered in Home Assistant on connect
- **Auto-generated topics** — state and command topics derived from the device and entity names
- **Built-in entity types** — Switch, Number, Sensor, Binary Sensor, Select, Text, Time, and more
- **Availability tracking** — Last-Will-Testament and online/offline publishing
- **HA restart detection** — re-publishes discovery and state when Home Assistant comes back online
- **Sensor presets** — ready-made configurations for temperature, humidity, pressure, energy, and more

## Wiring (sample)

The ESP32 sprinkler sample described below uses the following connections:

| Relay connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico W (RP2040) | STM32F769I-DISCOVERY |
|---|---|---|---|
| IN | GPIO15 (sample default) | GP14 (pin 19) | PA6 |
| GND | Board and relay-supply GND | Board and relay-supply GND | Board and relay-supply GND |
| VCC | Module's rated supply | Module's rated supply | Module's rated supply |

The relay GPIO pin and active-high/active-low polarity are configurable from Home Assistant at runtime.

## Usage

### 1. Create device info

```csharp
var device = new HomeAssistantDeviceInfo(
    id:           "my_device",
    name:         "My Device",
    model:        "ESP32",
    manufacturer: "nanoFramework");
```

### 2. Create the client

```csharp
var client = new HomeAssistantClient(
    device:               device,
    brokerAddress:        "192.168.1.2",
    brokerPort:           1883,
    mqttClientIdPrefix:   "my-device-",
    mqttUsername:         null,    // optional
    mqttPassword:         null);   // optional
```

The device's `Name` (from `HomeAssistantDeviceInfo`) is normalized to lowercase with dashes and becomes the root MQTT topic prefix:
`My Device` → `nanoframework/my-device/…`

### 3. Add entities

```csharp
// Switch (binary on/off)
HomeAssistantSwitch lightSwitch = client.AddSwitch("my_device_light", "Light");

// Number (integer input)
HomeAssistantNumber brightness = client.AddNumber(
    objectId:          "my_device_brightness",
    name:              "Brightness",
    min:               "0",
    max:               "100",
    step:              "1",
    unitOfMeasurement: "%");

// Sensor (read-only numeric value)
HomeAssistantNumber temperature = client.AddSensor(
    objectId:          "my_device_temperature",
    name:              "Temperature",
    unitOfMeasurement: "°C",
    deviceClass:       HomeAssistantDeviceClass.Temperature);

// Binary sensor (read-only ON/OFF, no command topic — for example a door or motion sensor)
HomeAssistantSwitch doorSensor = client.AddBinarySensor(
    objectId:    "my_device_door",
    name:        "Front Door",
    deviceClass: "door");

// Select (enumerated options)
HomeAssistantSelect mode = client.AddSelect(
    objectId: "my_device_mode",
    name:     "Mode",
    options:  new[] { "Off", "Low", "High" });

// Diagnostic text sensor (read-only, shown under Diagnostics in HA)
HomeAssistantTextItem status = client.AddDiagnosticStringSensor(
    objectId:     "my_device_status",
    name:         "Status",
    initialValue: "OK");

// Time (time of day, for example a schedule or alarm time)
HomeAssistantTime startTime = client.AddTime(
    objectId:     "my_device_start_time",
    name:         "Start Time",
    initialValue: new TimeSpan(6, 30, 0));
```

### 4. Subscribe to state changes

```csharp
lightSwitch.OnStateChange += (sender, oldState, newState) =>
{
    if (newState == "ON")
    {
        // turn on hardware
    }
    else
    {
        // turn off hardware
    }
};

brightness.OnStateChange += (sender, oldState, newState) =>
{
    int value;
    if (int.TryParse(newState, out value))
    {
        // apply brightness
    }
};

startTime.OnStateChange += (sender, oldState, newState) =>
{
    // newState is an ISO time string (HH:MM:SS); Value parses it for you
    TimeSpan timeOfDay = startTime.Value;
    // apply schedule
};
```

Use `startTime.SetValue(new TimeSpan(7, 0, 0))` to publish a new time from the device. Only the hours, minutes and seconds components are used, and negative values throw `ArgumentOutOfRangeException` (as does a negative `initialValue` passed to `AddTime`).

### 5. Connect and publish

```csharp
bool connected = client.Connect();

if (connected)
{
    // Publish initial entity states
    lightSwitch.PublishState("OFF");
    brightness.PublishState("50");
    temperature.PublishState("21.5");
}
```

`Connect()` automatically sets a Last-Will-Testament on `client.AvailabilityTopic` (payload `"offline"`), so Home Assistant marks the device unavailable if it disconnects ungracefully. Pass a different topic to `willTopic` to override it — `client.AvailabilityTopic` then reflects that custom topic for the rest of the session, so `PublishOnline()`, `Disconnect()`, and discovery payloads all stay consistent with the broker's LWT topic. Pass `string.Empty` to connect without an LWT at all (availability publishing still uses the default topic in that case).

### 6. Publish state updates

Use `PublishState` for application-originated changes (does not trigger `OnStateChange`):

```csharp
temperature.PublishState("22.3");
```

Use `SetState` when receiving an external command and you need to run actuation logic (does trigger `OnStateChange`, does not publish):

```csharp
lightSwitch.SetState("ON");
```

After successful actuation, publish the confirmed state:

```csharp
lightSwitch.PublishState("ON");
```

### 7. Handle Home Assistant restarts

Subscribe to incoming MQTT messages and re-publish discovery and state when HA comes back online:

```csharp
client.MqttMessageReceived += (sender, e) =>
{
    string topic = e.Topic;
    string payload = System.Text.Encoding.UTF8.GetString(e.Message, 0, e.Message.Length).Trim();

    if (client.IsHomeAssistantOnlineEvent(topic, payload))
    {
        client.PublishOnline();
        client.PublishDiscovery();
        // re-publish all entity states here
    }
};
```

## MQTT Topic Convention

Topics are auto-generated from the device name and entity name:

| Element | Example value | Resulting topic segment |
| --- | --- | --- |
| Device name | `MyDevice` | `nanoframework/mydevice` |
| Entity name | `Timer ON Seconds` | `timer_on_seconds` |
| State topic | | `nanoframework/mydevice/timer_on_seconds/state` |
| Command topic | | `nanoframework/mydevice/timer_on_seconds/set` |
| Availability | | `nanoframework/mydevice/availability` |

## Sensor Presets

`HomeAssistantSensorPresets` applies common device class, state class, and unit-of-measurement settings to a `HomeAssistantDiscoveryEntity`:

```csharp
HomeAssistantNumber tempSensor = client.AddSensor("my_device_temp", "Temperature");
HomeAssistantSensorPresets.ApplyTemperaturePreset(tempSensor.Discovery);

HomeAssistantNumber humiditySensor = client.AddSensor("my_device_humidity", "Humidity");
HomeAssistantSensorPresets.ApplyHumidityPreset(humiditySensor.Discovery);
```

Available presets:

| Method | Device class | Unit |
| --- | --- | --- |
| `ApplyTemperaturePreset` | `temperature` | °C |
| `ApplyHumidityPreset` | `humidity` | % |
| `ApplyPressurePreset` | `atmospheric_pressure` | hPa |
| `ApplyPowerPreset` | `power` | W |
| `ApplyEnergyPreset` | `energy` | Wh |
| `ApplyWaterPreset` | `water` | L |
| `ApplyVoltagePreset` | `voltage` | V |
| `ApplyCurrentPreset` | `current` | A |
| `ApplyIlluminancePreset` | `illuminance` | lx |
| `ApplyBatteryPreset` | `battery` | % |
| `ApplyDurationPreset` | `duration` | s |
| `ApplyCarbonDioxidePreset` | `carbon_dioxide` | ppm |

## Supported Component Types

`HomeAssistantComponentType` covers:

`Switch`, `Number`, `Sensor`, `BinarySensor`, `Button`, `Select`, `Light`, `Cover`, `Climate`, `Text`, `Time`

> The `Time` entity requires Home Assistant 2026.5 or newer.

## Entity Categories

Use `HomeAssistantEntityCategory` to control where entities appear in the HA UI:

- `HomeAssistantEntityCategory.Config` — shown under *Configuration*
- `HomeAssistantEntityCategory.Diagnostic` — shown under *Diagnostics*

## Sample

See the [repository sample](https://github.com/nanoframework/nanoFramework.IoT.Device/tree/main/devices/HomeAssistant/samples/HomeAssistant.sample) for a complete ESP32 sprinkler controller example that demonstrates:

- Loading Wi-Fi and MQTT credentials from `config.json` stored on the device filesystem
- Connecting to Wi-Fi and an MQTT broker with auto-reconnect
- Registering Switch, Number, and diagnostic Sensor entities
- Controlling a GPIO relay from HA switch commands
- Configurable timer mode with ON/OFF duration entities
- Detecting Home Assistant restarts and re-publishing state

## References

- [Home Assistant MQTT Integration](https://www.home-assistant.io/integrations/mqtt/)
- [MQTT Discovery Protocol](https://www.home-assistant.io/integrations/mqtt/#mqtt-discovery)
- [nanoFramework M2Mqtt](https://github.com/nanoframework/nanoFramework.m2mqtt)
- Credits to [WilliamBZA](https://github.com/WilliamBZA/nanoframework.homeassistant.mqttdiscovery) for the great start to create this binding!
