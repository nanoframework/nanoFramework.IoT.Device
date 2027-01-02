# ATECC608A/B - CryptoAuthentication Hardware Encryption Device

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Atecc608.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Atecc608/)

The [ATECC608](https://www.microchip.com/en-us/product/atecc608b) is a Microchip CryptoAuthentication™ secure element providing hardware-based key storage and cryptographic acceleration over I2C. It is the first hardware encryption chip binding in this repository.

## Documentation

### Supported Devices

| Device | Notes |
|---|---|
| [ATECC608A](https://www.microchip.com/en-us/product/atecc608b) | Original variant |
| [ATECC608B](https://www.microchip.com/en-us/product/atecc608b) | Enhanced security, backwards-compatible with 608A |
| ATECC608B-TNGTLSU (Trust&GO) | Pre-provisioned variant, used in M5Stack Core2 for AWS |

### Key Features

- Hardware-accelerated ECDSA sign/verify (NIST P256)
- ECDH key agreement
- SHA-256, HMAC-SHA256 computation
- AES-128 single-block encrypt/decrypt (ECB mode)
- Secure key storage for up to 16 keys/certificates
- Internal NIST-compliant random number generator (RNG)
- Two monotonic counters
- Unique 72-bit serial number
- I2C interface (up to 1 MHz)

### Datasheet

- [ATECC608B Summary Datasheet (HTML)](https://onlinedocs.microchip.com/g/GUID-5C346303-A9CB-4341-B67F-4354AB92FE04)
- [ATECC608B Summary Datasheet (PDF)](https://ww1.microchip.com/downloads/aemDocuments/documents/SCBU/ProductDocuments/DataSheets/ATECC608B-CryptoAuthentication-Device-Summary-Data-Sheet-DS40002239B.pdf)

## Wiring

Example for an accessible ATECC608 I2C breakout at 3.3 V:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus / speed | 1 / 100 kHz | 1 (I2C0) / 100 kHz | 1 (I2C1) / 100 kHz |

Keep pull-ups at 3.3 V and match the device's provisioned address (`0x60` is the generic default). On a Core2 for AWS the secure element is already wired internally and uses `0x35`; do not rewire it or assume its provisioning can be changed. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's bus pins. The wake sequence below still applies.

## Usage

**Important**: Make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`. Install the `nanoFramework.Hardware.ESP32` NuGet:

```csharp
//////////////////////////////////////////////////////////////////////
// When connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus.
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, use the preset pins for the I2C bus you want to use.

> **I2C Bus Speed**: The I2C bus **must** be configured at **100 kHz** for reliable wake-up.
> The ATECC608 wake sequence requires SDA to be held LOW for at least 60 microseconds (tWLO).
> At 100 kHz, an I2C write to the General Call address produces ~90 us of SDA LOW, which
> satisfies this requirement. At 400 kHz the SDA-low duration is only ~22 us and wake will fail.

### Basic Setup

```csharp
// M5Stack Core2 for AWS uses address 0x35.
// For generic boards, use Atecc608Device.DefaultI2cAddress (0x60).
I2cConnectionSettings settings = new(1, Atecc608Device.M5StackI2cAddress, I2cBusSpeed.StandardMode);
I2cDevice i2c = I2cDevice.Create(settings);
Atecc608Device atecc = new(i2c);
```

The constructor automatically creates an internal I2C device at the General Call address (0x00)
on the same bus for the wake pulse. If you need to supply your own wake device (e.g., for
shared-bus scenarios), use the two-parameter constructor:

```csharp
I2cConnectionSettings wakeSettings = new(1, 0x00, I2cBusSpeed.StandardMode);
I2cDevice wakeI2c = I2cDevice.Create(wakeSettings);
Atecc608Device atecc = new(i2c, wakeI2c);
```

The generic sample is in `samples/Default`. The M5Core2 for AWS sample in `samples/M5Core2AWS` reads the ATECC608 identity, displays it on the device screen, and reconstructs and exports the factory Trust&GO certificate chain to the SD card.

### Wake, Read Info, Sleep

```csharp
atecc.Wake();

byte[] serial = atecc.GetSerialNumber();
byte[] revision = atecc.GetRevisionNumber();

bool configLocked = atecc.IsConfigLocked;
bool dataLocked = atecc.IsDataLocked;

atecc.Sleep();
```

### Generate Random Number

```csharp
atecc.Wake();
byte[] random = atecc.GetRandomNumber(); // returns 32 bytes
atecc.Sleep();
```

### Compute SHA-256 Hash

```csharp
atecc.Wake();
byte[] message = new byte[] { 0x48, 0x65, 0x6C, 0x6C, 0x6F }; // "Hello" in ASCII
byte[] hash = atecc.ComputeSha256(message); // returns 32-byte digest
atecc.Sleep();
```

### Read Configuration Zone

```csharp
atecc.Wake();
byte[] config = atecc.ReadConfigZone(); // returns 128 bytes
atecc.Sleep();
```

### Generate ECC P256 Key Pair

The ATECC608 generates a random private key inside the chip. The private key never leaves the device; only the 64-byte public key (X, Y) is returned.

```csharp
atecc.Wake();

// Preserve an existing identity by reading its public key.
// Reading the public key does not alter or restore the private key.
byte[] existingPublicKey = atecc.GetPublicKey(0);

// Generate a key only in an empty, writable secondary slot.
const int keySlot = 2;
Atecc608SlotConfig configuration = atecc.GetSlotConfiguration(keySlot);
if (!configuration.IsPrivate || configuration.KeyType != 4 || atecc.IsSlotLocked(keySlot))
{
    throw new InvalidOperationException("The selected slot is not available for key generation.");
}

// WARNING: This permanently replaces any key currently present in the slot.
byte[] publicKey = atecc.GeneratePrivateKey(keySlot);

atecc.Sleep();
```

The returned 64 bytes are the public point on the NIST P-256 curve:

- bytes 0-31 are the 32-byte big-endian X coordinate;
- bytes 32-63 are the 32-byte big-endian Y coordinate.

Together they identify one elliptic-curve public key. Neither coordinate is secret or usable alone for AWS IoT authentication. Do not reverse their byte order.

When supplied to another library, use the format it expects. The common uncompressed SEC 1 encoding is the 65-byte form `0x04 || X || Y`; X.509 certificates and PKCS#10 certificate requests use that encoded public key as part of a SubjectPublicKeyInfo structure. A standards-capable PKI/ASN.1 library should construct those structures rather than embedding the X or Y display text directly.

For the factory Trust&GO identity, the slot-0 public point reconstructs the device public-key field in the compressed device certificate. The certificate signature is verified with the signer CA public key stored in slot 11; the slot-0 point itself does not verify that signature. For a replacement identity in a secondary slot, the same X/Y point becomes the public key in the new CSR/certificate while the matching private key remains in the secure element. CSR construction and AWS registration are higher-level application responsibilities not implemented by this binding.

### ECDSA Sign and Verify

Sign a SHA-256 digest and verify the signature using an external public key.

```csharp
atecc.Wake();

// Hash the message on-chip.
byte[] message = new byte[] { 0x54, 0x65, 0x73, 0x74 }; // "Test"
byte[] digest = atecc.ComputeSha256(message);

// Sign the digest with the private key in slot 0.
byte[] signature = atecc.SignDigest(0, digest);
// signature is 64 bytes: 32-byte R + 32-byte S

// Verify the signature against the public key.
byte[] publicKey = atecc.GetPublicKey(0);
bool valid = atecc.VerifyDigest(publicKey, digest, signature);

atecc.Sleep();
```

For more control, load the digest into TempKey separately:

```csharp
atecc.Wake();

atecc.LoadNonce(digest);          // load digest into TempKey
byte[] sig = atecc.Sign(0);       // sign TempKey contents

atecc.LoadNonce(digest);          // reload for verify
bool ok = atecc.Verify(publicKey, sig);

atecc.Sleep();
```

### ECDH Key Agreement

Perform an Elliptic-Curve Diffie-Hellman key exchange using an on-chip private key and the other party's public key.

```csharp
atecc.Wake();

byte[] otherPartyPublicKey = ...; // 64-byte public key from the peer
byte[] sharedSecret = atecc.Ecdh(0, otherPartyPublicKey);
// sharedSecret is 32 bytes (X coordinate of the ECDH point)

atecc.Sleep();
```

### AES-128 Encrypt and Decrypt

Encrypt and decrypt a 16-byte block using AES-128 ECB. The slot must be configured with KeyType = AES and contain a 16-byte key.

```csharp
atecc.Wake();

// Encrypt a 16-byte block using the AES key in slot 9.
byte[] plaintext = new byte[16] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F };
byte[] ciphertext = atecc.AesEncrypt(9, plaintext);

// Decrypt the ciphertext back.
byte[] decrypted = atecc.AesDecrypt(9, ciphertext);

atecc.Sleep();
```

### MAC (Challenge-Response Authentication)

Compute a SHA-256 based MAC using a provisioned 32-byte secret and a 32-byte challenge. Useful for challenge-response authentication. Select a slot from the device's configuration that permits the MAC command; do not assume slot 4 supports MAC on Trust&GO devices. Its `NoMac` flag must be clear and the slot must already contain the secret.

```csharp
atecc.Wake();

const int macSlot = 7; // Replace with the configured and provisioned MAC slot.
Atecc608SlotConfig macConfiguration = atecc.GetSlotConfiguration(macSlot);
if (!macConfiguration.IsSecret || macConfiguration.NoMac)
{
    throw new InvalidOperationException("The selected slot is not configured for MAC.");
}

byte[] challenge = atecc.GetRandomNumber();
byte[] mac = atecc.ComputeMac(macSlot, challenge);
// mac is 32 bytes

atecc.Sleep();
```

### Monotonic Counters

The ATECC608 has two monotonic counters (index 0 and 1), each with a maximum value of 2,097,151. Counter increments are irreversible.

```csharp
atecc.Wake();

int value = atecc.ReadCounter(0);       // read counter 0
int newValue = atecc.IncrementCounter(0); // increment and read new value

atecc.Sleep();
```

### Device Self-Test

Run the built-in self-test for all cryptographic engines (RNG, ECC, AES, SHA).

```csharp
atecc.Wake();
bool passed = atecc.RunSelfTest();
atecc.Sleep();
```

### Slot Configuration

Read and parse the configuration of any slot. Returns `SlotConfig` and `KeyConfig` field values.

```csharp
atecc.Wake();

Atecc608SlotConfig cfg = atecc.GetSlotConfiguration(0);
bool isEcc = cfg.KeyType == 4;   // P256 ECC key
bool isAes = cfg.KeyType == 6;   // AES key
bool isPrivate = cfg.IsPrivate;
bool lockable = cfg.Lockable;

// Or parse from a pre-read config zone dump:
byte[] configZone = atecc.ReadConfigZone();
Atecc608SlotConfig cfg2 = Atecc608SlotConfig.Parse(1, configZone);

atecc.Sleep();
```

## I2C Addresses

| Board / Variant | I2C Address (7-bit) |
|---|---|
| Factory default (unconfigured) | 0x60 |
| M5Stack Core2 for AWS (ATECC608B-TNGTLSU-G) | 0x35 |

## Hardware Use Case: M5Stack Core2 for AWS IoT EduKit

The [M5Stack Core2 ESP32 IoT Development Kit for AWS](https://shop.m5stack.com/products/m5stack-core2-esp32-iot-development-kit-for-aws-iot-edukit) integrates an ATECC608B-TNGTLSU-G (Trust&GO) chip at I2C address 0x35. This enables hardware-level security for IoT cloud communication with AWS IoT Core.

### Certificates, Rotation, and AWS IoT

The ATECC608B-TNGTLS in this board is provisioned before shipment. Its default AWS identity is made of:

| Slot | Content | Can be replaced? |
|---|---|---|
| 0 | Primary private key | No |
| 10 | Compressed device certificate | No |
| 11 | Signer public key | No |
| 12 | Compressed signer certificate | No |
| 2-4 | Secondary private keys | Yes, until the individual slot is locked |

Certificate slots 10, 11, and 12 are read-only. The private key in slot 0 never leaves the device and cannot be regenerated. `GeneratePrivateKey(0)` is therefore not a certificate-rotation mechanism for a Trust&GO M5Core2.

The factory certificate chain can be reconstructed as DER without writing any slot:

```csharp
atecc.Wake();
Atecc608TrustGoCertificateChain chain = atecc.ReadTrustGoCertificateChain();

byte[] deviceCertificate = chain.DeviceCertificate;
byte[] devicePublicKey = chain.DevicePublicKey;
byte[] signerCertificate = chain.SignerCertificate;
byte[] rootCertificate = chain.RootCertificate;

atecc.Sleep();
```

`ReadTrustGoCertificateChain()` is read-only and requires a TNGTLS Trust&GO provisioning profile recognized from the OTP zone. `DeviceTemplateId` reports whether the device uses legacy TNGTLS template 2 or current template 3. An unsupported or non-TNGTLS profile throws `NotSupportedException`.

The returned certificate properties contain complete X.509 certificates in DER form. The method temporarily sleeps and wakes the device to avoid its watchdog expiring during multi-slot reads; it returns with the device awake, so callers should call `Sleep()` when the operation is complete.

The chain can be inspected with standard X.509 tooling, but the binding does not convert the byte arrays to `X509Certificate2`. On nanoFramework, use them as DER when constructing the certificate types required by the application.

To export a chain on an M5Core2, insert an SD card before startup. The M5Core2 AWS sample waits for the card to mount and writes:

```text
D:\ATECC608\<device-serial>\device.der
D:\ATECC608\<device-serial>\device.pem
D:\ATECC608\<device-serial>\signer.der
D:\ATECC608\<device-serial>\signer.pem
D:\ATECC608\<device-serial>\root.der
D:\ATECC608\<device-serial>\root.pem
```

The sample overwrites these six files on each run. PEM encoding is performed by the sample; no private-key material is written.

The slot-0 private key cannot be exported or collected as a file. To prove that a reconstructed device certificate belongs to the key inside the secure element, sign a digest with slot 0 and verify it with the certificate's P-256 public key:

```csharp
atecc.Wake();
byte[] digest = atecc.ComputeSha256(new byte[] { 0x54, 0x65, 0x73, 0x74 });
byte[] signature = atecc.SignDigest(0, digest);
bool keyMatchesCertificate = atecc.VerifyDigest(chain.DevicePublicKey, digest, signature);
atecc.Sleep();
```

The binding's hardware test additionally extracts the public key from the reconstructed DER certificate and uses that key for the verification. This proves the slot-0 private key and reconstructed leaf certificate are a matching pair without exposing the private key.

There are two practical AWS IoT flows:

1. **Use the factory identity.** Read and reconstruct the factory device certificate from slot 10, use its signer certificate chain from slots 11 and 12, register that certificate in AWS IoT, and attach the required policy/thing. The certificate is presented by the application or TLS stack; the private signing operation stays in slot 0.
2. **Create a new identity in a secondary slot.** On an unlocked TNGTLS device, generate a new P-256 private key in slot 2, 3, or 4, obtain its public key, and build/sign a certificate request. A CA trusted by AWS IoT must issue the replacement certificate. Store that full certificate outside the secure element, for example in MCU flash or the device file system, while the TLS/authentication code continues to use the matching secondary private-key slot for signing.

Before regenerating a secondary key, check both its policy and individual lock state:

```csharp
const int secondarySlot = 2;
Atecc608SlotConfig configuration = atecc.GetSlotConfiguration(secondarySlot);

if (!configuration.IsPrivate || configuration.KeyType != 4 || atecc.IsSlotLocked(secondarySlot))
{
    throw new InvalidOperationException("Slot 2 is not available for a P-256 private key.");
}

byte[] replacementPublicKey = atecc.GeneratePrivateKey(secondarySlot);
```

A certificate and its private key are separate items. Replacing a certificate does not rotate the corresponding private key. For an existing key, issue a new certificate for the same public key only when that certificate chain is accepted by the AWS IoT configuration.

For rotation, register and activate the replacement certificate and attach its policy/thing before disabling the old certificate. Keep both credentials usable during rollout, verify the replacement, and only then deactivate/revoke the old certificate. Backing up a public key is only for comparison/attestation; it cannot restore a lost or replaced private key. If the requirement is to rotate away from the immutable slot-0 private key, use an empty secondary key slot or replace the physical Trust&GO device.

#### Provisioning and attestation slots

The term "provisioning slot" must be qualified for TNGTLS because several slots support different provisioning operations:

- **Slot 1** is the internal signing key used to attest internally generated messages. It cannot sign arbitrary externally supplied messages.
- **Slots 2-4** are secondary private-key slots used for new identities and remote key provisioning. They can be regenerated with `GeneratePrivateKey()` until individually locked.
- **Slot 6** is the optional I/O-protection key used to pair the MCU and secure element. This is a 32-byte symmetric key, not an AWS certificate or a P-256 private key.
- **Slot 8** is writable general-purpose data and can be used for provisioning metadata; it must not be assumed to contain a certificate.

When I/O protection is required, the first-boot flow is:

1. Generate a random 32-byte value with `GetRandomNumber()`.
2. Store the value securely in MCU-managed storage.
3. Write it to slot 6 with the required `WriteZone()` policy/authentication.
4. Verify it with a MAC challenge before making it permanent.
5. Only when the production enrollment is fully verified, optionally make slot 6 permanent with `LockSlot(6)`.

`LockSlot(6)` is irreversible and should never be called by a discovery, identity-display, or general hardware-validation sample. The binding exposes the low-level write and lock operations, but the application still must provide secure host storage, rollback/error handling, and any MAC/attestation protocol required for production pairing.

This binding exposes signing, raw data-zone access, and read-only reconstruction of the factory Trust&GO certificate chain. It does **not** implement:

- PKCS#10 certificate-request construction;
- an AWS IoT/X.509 certificate store or cloud provisioning workflow;
- key attestation required for remote provisioning of a generated secondary key;
- automatic integration between `Sign()`/`SignDigest()` and a TLS stack.

Those responsibilities must be supplied by the application or a higher-level AWS/TLS package. In particular, a certificate chain alone is not enough to connect to AWS IoT: the current nanoFramework TLS flow expects an in-memory private key. Trust&GO requires an external/opaque signing path from managed TLS through mbedTLS to the ATECC608. Slot 10-12 certificate data should be treated as source material to reconstruct or validate the factory certificate, not as an update target.

## Known Limitations

- **I2C bus speed must be 100 kHz** for reliable wake-up. Higher speeds may cause the wake pulse to be too short.
- **Lock operations are irreversible.** Once a configuration or data zone is locked, it cannot be unlocked.
- **Counter increments are irreversible.** Each counter has a maximum value of 2,097,151.
- Trust&GO variants come pre-provisioned and pre-locked. Configuration zone modification is not available on these devices.
- The ECDH `Ecdh()` method returns the shared secret in clear text over I2C. Direct output-to-slot ECDH is not exposed by this binding.
- AES operations use ECB mode (single 16-byte block). For multi-block encryption, use a software chaining mode (e.g., CBC) around `AesEncrypt`/`AesDecrypt`.
- TLS PRF/HKDF key derivation is not implemented — these require complex multi-step operations that are not practical on nanoFramework.
- Secure boot (SecureBoot command) requires device-specific configuration setup and is not yet exposed through this binding.
