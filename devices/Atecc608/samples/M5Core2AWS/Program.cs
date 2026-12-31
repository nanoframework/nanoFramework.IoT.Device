// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Device.I2c;
using System.Diagnostics;
using System.IO;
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
string selfTestResult;
try
{
    selfTestResult = atecc.RunSelfTest() ? "passed" : "failed";
}
catch (InvalidOperationException ex)
{
    selfTestResult = $"not run: {ex.Message}";
}

Atecc608TrustGoCertificateChain certificateChain = atecc.ReadTrustGoCertificateChain();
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
Debug.WriteLine($"Self-test: {selfTestResult}");
Debug.WriteLine($"Trust&GO template: {certificateChain.DeviceTemplateId}");
Debug.WriteLine($"Device certificate: {certificateChain.DeviceCertificate.Length} bytes");
Debug.WriteLine($"Signer certificate: {certificateChain.SignerCertificate.Length} bytes");
Debug.WriteLine($"Root certificate: {certificateChain.RootCertificate.Length} bytes");

string certificateExportResult;
try
{
    certificateExportResult = ExportCertificateChain(
        certificateChain,
        ToHex(serial, 0, serial.Length, string.Empty));
}
catch (IOException ex)
{
    certificateExportResult = $"SD card export failed: {ex.Message}";
}

Debug.WriteLine(certificateExportResult);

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
    Console.WriteLine($"Self-test: {selfTestResult}");
    Console.WriteLine(certificateExportResult);
    Console.WriteLine("Secure element: asleep");
    Console.WriteLine(string.Empty);
    Console.WriteLine("Middle button: public key");
}

void ShowPublicKey()
{
    Console.Clear();
    Console.WriteLine("P-256 public point");
    Console.WriteLine("X (first 32 bytes):");
    Console.WriteLine(publicKeyX);
    Console.WriteLine("Y (next 32 bytes):");
    Console.WriteLine(publicKeyY);
    Console.WriteLine("Use: 04 || X || Y");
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

string ExportCertificateChain(Atecc608TrustGoCertificateChain chain, string deviceId)
{
    if (!M5Core2.SDCard.IsMounted)
    {
        M5Core2.SDCard.Mount();
        long deadline = DateTime.UtcNow.Ticks + 50000000;
        while (!M5Core2.SDCard.IsMounted && DateTime.UtcNow.Ticks < deadline)
        {
            Thread.Sleep(10);
        }
    }

    if (!M5Core2.SDCard.IsMounted)
    {
        throw new IOException("The M5Core2 SD card did not mount within five seconds.");
    }

    string exportDirectory = "D:\\ATECC608\\" + deviceId;
    Directory.CreateDirectory(exportDirectory);

    WriteDerAndPem(exportDirectory + "\\device.der", exportDirectory + "\\device.pem", chain.DeviceCertificate);
    WriteDerAndPem(exportDirectory + "\\signer.der", exportDirectory + "\\signer.pem", chain.SignerCertificate);
    WriteDerAndPem(exportDirectory + "\\root.der", exportDirectory + "\\root.pem", chain.RootCertificate);

    return $"Certificate chain exported to {exportDirectory}";
}

void WriteDerAndPem(string derPath, string pemPath, byte[] certificate)
{
    File.WriteAllBytes(derPath, certificate);
    File.WriteAllText(
        pemPath,
        "-----BEGIN CERTIFICATE-----\n" +
        WrapBase64(Convert.ToBase64String(certificate)) +
        "-----END CERTIFICATE-----\n");
}

string WrapBase64(string value)
{
    string result = string.Empty;
    for (int i = 0; i < value.Length; i += 64)
    {
        int count = value.Length - i;
        if (count > 64)
        {
            count = 64;
        }

        result += value.Substring(i, count) + "\n";
    }

    return result;
}
