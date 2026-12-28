// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using Iot.Device.Atecc608;
using nanoFramework.Hardware.Esp32;
using nanoFramework.M5Core2;
using nanoFramework.M5Stack;
using Console = nanoFramework.M5Stack.Console;

Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);

I2cConnectionSettings settings = new(1, Atecc608Device.M5StackI2cAddress, I2cBusSpeed.StandardMode);
using I2cDevice i2c = I2cDevice.Create(settings);
using Atecc608Device atecc = new(i2c);

atecc.Wake();
byte[] serial = atecc.GetSerialNumber();
byte[] revision = atecc.GetRevisionNumber();
bool configLocked = atecc.IsConfigLocked;
bool dataLocked = atecc.IsDataLocked;
bool secondaryKeyLocked = atecc.IsSlotLocked(2);
Atecc608SlotConfig slotConfig = atecc.GetSlotConfiguration(0);
byte[] publicKey = atecc.GetPublicKey(0);
bool selfTestPassed = atecc.RunSelfTest();
byte[] longShaInput = new byte[2112];
for (int i = 0; i < longShaInput.Length; i++)
{
    longShaInput[i] = (byte)(i % 251);
}

string sha2112 = ToHex(atecc.ComputeSha256(longShaInput), 0, 32, string.Empty);
bool longShaPassed = sha2112 == "4C8EFB7D4D290114D33F7CB328953231C7FC6B7E7B4346DD7D2A63D1B48D6F5B";
atecc.Sleep();
Debug.WriteLine("ATECC608 device is now asleep.");

string serialNumber = ToHex(serial, 0, serial.Length, " ");
string revisionNumber = ToHex(revision, 0, revision.Length, " ");
string publicKeyX = ToHex(publicKey, 0, 32, string.Empty);
string publicKeyY = ToHex(publicKey, 32, 32, string.Empty);

Debug.WriteLine($"ATECC608 serial: {serialNumber}");
Debug.WriteLine($"ATECC608 revision: {revisionNumber}");
Debug.WriteLine($"Config locked: {configLocked}");
Debug.WriteLine($"Data locked: {dataLocked}");
Debug.WriteLine($"Slot 2 locked: {secondaryKeyLocked}");
Debug.WriteLine($"Slot 0 private: {slotConfig.IsPrivate}");
Debug.WriteLine($"Slot 0 key type: {slotConfig.KeyType}");
Debug.WriteLine($"Public key X: {publicKeyX}");
Debug.WriteLine($"Public key Y: {publicKeyY}");
Debug.WriteLine($"Self-test passed: {selfTestPassed}");
Debug.WriteLine($"Long SHA passed: {longShaPassed}");

long lastMiddleButtonTicks = 0;
bool publicKeyVisible = false;
M5Core2.InitializeScreen();
M5Core2.TouchEvent += TouchEventCallback;
ShowSummary();

Thread.Sleep(Timeout.Infinite);

void ShowSummary()
{
    Console.Clear();
    Console.WriteLine("ATECC608");
    Console.WriteLine("Serial number:");
    Console.WriteLine(serialNumber);
    Console.WriteLine($"Revision: {revisionNumber}");
    Console.WriteLine($"Locked: C={configLocked}, D={dataLocked}");
    Console.WriteLine($"Slot 0: P={slotConfig.IsPrivate}, T={slotConfig.KeyType}");
    Console.WriteLine($"Slot 2 locked: {secondaryKeyLocked}");
    Console.WriteLine($"Self-test: {selfTestPassed}");
    Console.WriteLine($"Long SHA: {longShaPassed}");
    Console.WriteLine("Secure element: asleep");
    Console.WriteLine(string.Empty);
    Console.WriteLine("Middle button: public key");
}

void ShowPublicKey()
{
    Console.Clear();
    Console.WriteLine("ATECC608 public key");
    Console.WriteLine("X:");
    Console.WriteLine(publicKeyX);
    Console.WriteLine("Y:");
    Console.WriteLine(publicKeyY);
    Console.WriteLine(string.Empty);
    Console.WriteLine("Middle button: back");
}

void TouchEventCallback(object sender, TouchEventArgs e)
{
    bool isMiddleButtonPressed = (e.TouchEventCategory & TouchEventCategory.MiddleButton) == TouchEventCategory.MiddleButton;
    long currentTicks = DateTime.UtcNow.Ticks;

    if (isMiddleButtonPressed && currentTicks - lastMiddleButtonTicks > 5000000)
    {
        lastMiddleButtonTicks = currentTicks;
        publicKeyVisible = !publicKeyVisible;
        if (publicKeyVisible)
        {
            ShowPublicKey();
        }
        else
        {
            ShowSummary();
        }
    }
}

string ToHex(byte[] data, int offset, int length, string separator)
{
    string value = string.Empty;

    for (int i = 0; i < length; i++)
    {
        value += data[offset + i].ToString("X2");
        if (i < length - 1)
        {
            value += separator;
        }
    }

    return value;
}
