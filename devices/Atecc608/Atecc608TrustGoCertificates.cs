// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace Iot.Device.Atecc608
{
    internal static class Atecc608TrustGoCertificates
    {
        private const int DeviceCompressedSlot = 10;
        private const int SignerPublicKeySlot = 11;
        private const int SignerCompressedSlot = 12;

        private const string RootCertificateBase64 =
            "MIIB8TCCAZegAwIBAgIQd9NtlW7IrmIF5Y46y5hagTAKBggqhkjOPQQDAjBPMSEwHwYDVQQKDBhNaWNyb2NoaXAgVGVjaG5vbG9neSBJbmMxKjAoBgNVBAMMIUNyeXB0byBBdXRoZW50aWNhdGlvbiBSb290IENBIDAwMjAgFw0xODExMDgxOTEyMTlaGA8yMDU4MTEwODE5MTIxOVowTzEhMB8GA1UECgwYTWljcm9jaGlwIFRlY2hub2xvZ3kgSW5jMSowKAYDVQQDDCFDcnlwdG8gQXV0aGVudGljYXRpb24gUm9vdCBDQSAwMDIwWTATBgcqhkjOPQIBBggqhkjOPQMBBwNCAAS9VOZt44dUhABrU64VgNUKoGnnit9VeNhc4tVN1bgwKWv/3W5vclb72Z7xoRaxHTOtSRA6oYWHOdz65DfhnWNOo1MwUTAdBgNVHQ4EFgQUeu19bca3eJ2yOAGl6EqMsKQOKowwHwYDVR0jBBgwFoAUeu19bca3eJ2yOAGl6EqMsKQOKowwDwYDVR0TAQH/BAUwAwEB/zAKBggqhkjOPQQDAgNIADBFAiEAodxjRZDsgZ7h3luBEmVRrdTCxPjllSgu4EvnaOx8AnMCID5rp06eTArWjCSw+y7nk9LmvpRlyhXQ6lvIf1V5mVyt";

        private static readonly byte[] EcPublicKeyOid = new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 0x02, 0x01 };
        private static readonly byte[] Prime256v1Oid = new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 0x03, 0x01, 0x07 };
        private static readonly byte[] EcdsaSha256Oid = new byte[] { 0x2A, 0x86, 0x48, 0xCE, 0x3D, 0x04, 0x03, 0x02 };
        private static readonly byte[] OrganizationOid = new byte[] { 0x55, 0x04, 0x0A };
        private static readonly byte[] CommonNameOid = new byte[] { 0x55, 0x04, 0x03 };
        private static readonly byte[] SerialNumberOid = new byte[] { 0x55, 0x04, 0x05 };
        private static readonly byte[] KeyUsageOid = new byte[] { 0x55, 0x1D, 0x0F };
        private static readonly byte[] BasicConstraintsOid = new byte[] { 0x55, 0x1D, 0x13 };
        private static readonly byte[] SubjectKeyIdentifierOid = new byte[] { 0x55, 0x1D, 0x0E };
        private static readonly byte[] AuthorityKeyIdentifierOid = new byte[] { 0x55, 0x1D, 0x23 };
        private static readonly byte[] SubjectAlternativeNameOid = new byte[] { 0x55, 0x1D, 0x11 };
        private static readonly byte[] RootKeyIdentifier =
            new byte[]
            {
                0x7A, 0xED, 0x7D, 0x6D, 0xC6, 0xB7, 0x78, 0x9D, 0xB2, 0x38,
                0x01, 0xA5, 0xE8, 0x4A, 0x8C, 0xB0, 0xA4, 0x0E, 0x2A, 0x8C
            };

        public static Atecc608TrustGoCertificateChain Read(Atecc608Device device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            byte templateId = DetectDeviceTemplate(device.ReadZone(Atecc608Zone.Otp, 0, 0, true));
            byte[] config = device.ReadConfigZone();
            byte[] devicePublicKey = device.GetPublicKey(0);
            byte[] signerPaddedPublicKey = ReadSlot(device, SignerPublicKeySlot, 72);
            byte[] signerPublicKey = RemovePublicKeyPadding(signerPaddedPublicKey);
            byte[] deviceCompressed = ReadSlot(device, DeviceCompressedSlot, 72);
            byte[] signerCompressed = ReadSlot(device, SignerCompressedSlot, 72);
            byte[] eui = templateId == 3 ? ReadSlot(device, 5, 12) : null;

            ValidateCompressedCertificate(deviceCompressed, templateId);
            ValidateCompressedCertificate(signerCompressed, 1);

            byte[] signerSerial = ComputeCertificateSerial(device, signerPublicKey, signerCompressed);
            byte[] deviceSerial = ComputeCertificateSerial(device, devicePublicKey, deviceCompressed);
            byte[] signerKeyIdentifier = ComputeKeyIdentifier(signerPublicKey);

            string signerId = ToUpperHex(signerCompressed, 67, 2);
            byte[] signerCertificate = BuildSignerCertificate(
                signerPublicKey,
                signerCompressed,
                signerSerial,
                signerId);

            string deviceSerialId = ToUpperHex(config, 0, 4) + ToUpperHex(config, 8, 5);
            byte[] deviceCertificate = BuildDeviceCertificate(
                templateId,
                devicePublicKey,
                deviceCompressed,
                deviceSerial,
                signerId,
                signerKeyIdentifier,
                deviceSerialId,
                eui);
            byte[] certificatePublicKey = ExtractCertificatePublicKey(deviceCertificate);

            device.Sleep();
            device.Wake();

            return new Atecc608TrustGoCertificateChain(
                templateId,
                deviceCertificate,
                certificatePublicKey,
                signerCertificate,
                Convert.FromBase64String(RootCertificateBase64));
        }

        internal static byte[] BuildDeviceCertificate(
            byte templateId,
            byte[] publicKey,
            byte[] compressedCertificate,
            byte[] serialNumber,
            string signerId,
            byte[] signerKeyIdentifier,
            string deviceSerialId,
            byte[] eui)
        {
            byte[] subject;
            byte[] subjectAlternativeName = null;
            if (templateId == 3)
            {
                subject = Name("Microchip Technology Inc", "sn" + deviceSerialId);
                subjectAlternativeName = DirectoryName(Ascii("eui48_" + ToAscii(eui)));
            }
            else if (templateId == 2)
            {
                subject = Name("Microchip Technology Inc", deviceSerialId + " ATECC");
            }
            else
            {
                throw new NotSupportedException("The TNGTLS certificate template is not supported.");
            }

            byte[] commonExtensions = Der(
                0x30,
                BasicConstraints(false),
                KeyUsage(3, new byte[] { 0x88 }),
                SubjectKeyIdentifier(publicKey),
                AuthorityKeyIdentifier(signerKeyIdentifier));

            byte[] extensions;
            if (subjectAlternativeName == null)
            {
                extensions = commonExtensions;
            }
            else
            {
                extensions = Der(
                    0x30,
                    Extension(SubjectAlternativeNameOid, subjectAlternativeName),
                    BasicConstraints(false),
                    KeyUsage(3, new byte[] { 0x88 }),
                    SubjectKeyIdentifier(publicKey),
                    AuthorityKeyIdentifier(signerKeyIdentifier));
            }

            byte[] signature = Copy(compressedCertificate, 0, 64);
            return BuildCertificate(
                serialNumber,
                Name("Microchip Technology Inc", "Crypto Authentication Signer " + signerId),
                subject,
                publicKey,
                compressedCertificate,
                extensions,
                signature);
        }

        internal static byte[] BuildSignerCertificate(
            byte[] publicKey,
            byte[] compressedCertificate,
            byte[] serialNumber,
            string signerId)
        {
            byte[] extensions = Der(
                0x30,
                KeyUsage(1, new byte[] { 0x86 }),
                BasicConstraints(true),
                SubjectKeyIdentifier(publicKey),
                AuthorityKeyIdentifier(RootKeyIdentifier));

            return BuildCertificate(
                serialNumber,
                Name("Microchip Technology Inc", "Crypto Authentication Root CA 002"),
                Name("Microchip Technology Inc", "Crypto Authentication Signer " + signerId),
                publicKey,
                compressedCertificate,
                extensions,
                Copy(compressedCertificate, 0, 64));
        }

        private static byte[] BuildCertificate(
            byte[] serialNumber,
            byte[] issuer,
            byte[] subject,
            byte[] publicKey,
            byte[] compressedCertificate,
            byte[] extensions,
            byte[] rawSignature)
        {
            byte[] signatureAlgorithm = SignatureAlgorithm();
            byte[] tbsCertificate = Der(
                0x30,
                Der(0xA0, Der(0x02, new byte[] { 0x02 })),
                Der(0x02, serialNumber),
                signatureAlgorithm,
                issuer,
                Validity(compressedCertificate),
                subject,
                SubjectPublicKey(publicKey),
                Der(0xA3, extensions));

            byte[] encodedSignature = Der(
                0x30,
                Integer(Copy(rawSignature, 0, 32)),
                Integer(Copy(rawSignature, 32, 32)));
            byte[] bitSignature = Concatenate(new byte[] { 0x00 }, encodedSignature);

            return Der(
                0x30,
                tbsCertificate,
                signatureAlgorithm,
                Der(0x03, bitSignature));
        }

        private static byte DetectDeviceTemplate(byte[] otp)
        {
            if (MatchesAscii(otp, "KQp2ZkD8") || MatchesAscii(otp, "x6tjuZMy"))
            {
                return 3;
            }

            if (MatchesAscii(otp, "wdNxAjae") || MatchesAscii(otp, "Rsuy5YJh"))
            {
                return 2;
            }

            throw new NotSupportedException("The ATECC608 is not provisioned with a recognized TNGTLS certificate template.");
        }

        private static bool MatchesAscii(byte[] data, string value)
        {
            if (data == null || data.Length < value.Length)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                if (data[i] != (byte)value[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void ValidateCompressedCertificate(byte[] compressed, byte templateId)
        {
            byte serialSource = (byte)((compressed[70] >> 4) & 0x0F);
            byte encodedTemplateId = (byte)((compressed[69] >> 4) & 0x0F);
            byte formatVersion = (byte)(compressed[70] & 0x0F);
            byte chainId = (byte)(compressed[69] & 0x0F);

            if (encodedTemplateId != templateId || chainId != 0 || serialSource != 0x0A || formatVersion > 2)
            {
                throw new InvalidOperationException("The stored compressed certificate does not match the TNGTLS certificate definition.");
            }
        }

        private static byte[] ComputeCertificateSerial(Atecc608Device device, byte[] publicKey, byte[] compressed)
        {
            device.Sleep();
            device.Wake();

            int messageLength = 67 + ((compressed[70] & 0x0F) == 0 ? 0 : 1);
            byte[] message = new byte[publicKey.Length + (messageLength - 64)];
            Array.Copy(publicKey, message, publicKey.Length);
            Array.Copy(compressed, 64, message, publicKey.Length, 3);
            if (messageLength > 67)
            {
                message[message.Length - 1] = (byte)(compressed[71] & 0xF0);
            }

            byte[] digest = device.ComputeSha256(message);
            byte[] serial = Copy(digest, 0, 16);
            serial[0] = (byte)((serial[0] & 0x7F) | 0x40);
            return serial;
        }

        private static byte[] ReadSlot(Atecc608Device device, int slot, int count)
        {
            byte[] result = new byte[count];
            ushort address = 0;
            int offset = 0;
            while (offset < count)
            {
                int remaining = count - offset;
                bool use32ByteBlock = remaining >= 32;
                byte[] block = device.ReadZone(
                    Atecc608Zone.Data,
                    (ushort)slot,
                    address,
                    use32ByteBlock);
                int copyLength = block.Length < remaining ? block.Length : remaining;
                Array.Copy(block, 0, result, offset, copyLength);
                offset += copyLength;
                address += (ushort)(copyLength / 4);
            }

            return result;
        }

        private static byte[] RemovePublicKeyPadding(byte[] padded)
        {
            byte[] publicKey = new byte[64];
            Array.Copy(padded, 4, publicKey, 0, 32);
            Array.Copy(padded, 40, publicKey, 32, 32);
            return publicKey;
        }

        private static byte[] Validity(byte[] compressed)
        {
            int formatVersion = compressed[70] & 0x0F;
            int issueYear = formatVersion == 0
                ? 2000 + ((compressed[64] >> 3) & 0x1F)
                : 2000 + ((compressed[64] >> 3) & 0x1F) + ((compressed[71] & 0xC0) >> 1);
            int month = ((compressed[64] & 0x07) << 1) | ((compressed[65] >> 7) & 0x01);
            int day = (compressed[65] >> 2) & 0x1F;
            int hour = ((compressed[65] & 0x03) << 3) | ((compressed[66] >> 5) & 0x07);
            int expireYears = compressed[66] & 0x1F;
            if (formatVersion != 0)
            {
                expireYears |= (compressed[71] & 0x30) << 1;
            }

            string expireDate = expireYears == 0
                ? "99991231235959Z"
                : FormatGeneralizedDate(issueYear + expireYears, month, day, hour);
            return Der(
                0x30,
                Der(0x17, Ascii(FormatUtcDate(issueYear, month, day, hour))),
                Der(0x18, Ascii(expireDate)));
        }

        private static byte[] ExtractCertificatePublicKey(byte[] certificate)
        {
            for (int i = 0; i <= certificate.Length - 68; i++)
            {
                if (certificate[i] == 0x03 &&
                    certificate[i + 1] == 0x42 &&
                    certificate[i + 2] == 0x00 &&
                    certificate[i + 3] == 0x04)
                {
                    return Copy(certificate, i + 4, 64);
                }
            }

            throw new InvalidOperationException("The reconstructed certificate does not contain a P-256 public key.");
        }

        private static string FormatUtcDate(int year, int month, int day, int hour)
        {
            return Pad2(year % 100) + Pad2(month) + Pad2(day) + Pad2(hour) + "0000Z";
        }

        private static string FormatGeneralizedDate(int year, int month, int day, int hour)
        {
            return Pad4(year) + Pad2(month) + Pad2(day) + Pad2(hour) + "0000Z";
        }

        private static string Pad2(int value)
        {
            return value < 10 ? "0" + value : value.ToString();
        }

        private static string Pad4(int value)
        {
            if (value < 10)
            {
                return "000" + value;
            }

            if (value < 100)
            {
                return "00" + value;
            }

            if (value < 1000)
            {
                return "0" + value;
            }

            return value.ToString();
        }

        private static byte[] Name(string organization, string commonName)
        {
            byte[] organizationName = Der(
                0x30,
                Der(0x06, OrganizationOid),
                Der(0x0C, Ascii(organization)));
            byte[] commonNameValue = Der(
                0x30,
                Der(0x06, CommonNameOid),
                Der(0x0C, Ascii(commonName)));
            byte[] organizationAttribute = Der(
                0x31,
                organizationName);
            byte[] commonNameAttribute = Der(
                0x31,
                commonNameValue);

            return Der(
                0x30,
                organizationAttribute,
                commonNameAttribute);
        }

        private static byte[] SubjectPublicKey(byte[] publicKey)
        {
            byte[] algorithm = Der(
                0x30,
                Der(0x06, EcPublicKeyOid),
                Der(0x06, Prime256v1Oid));
            byte[] encodedPublicKey = Der(
                0x03,
                Concatenate(new byte[] { 0x00, 0x04 }, publicKey));

            return Der(
                0x30,
                algorithm,
                encodedPublicKey);
        }

        private static byte[] SignatureAlgorithm()
        {
            return Der(0x30, Der(0x06, EcdsaSha256Oid));
        }

        private static byte[] KeyUsage(byte unusedBits, byte[] bits)
        {
            return Extension(KeyUsageOid, Der(0x03, Concatenate(new byte[] { unusedBits }, bits)), true);
        }

        private static byte[] BasicConstraints(bool isCertificateAuthority)
        {
            byte[] constraints = isCertificateAuthority
                ? Der(0x30, Der(0x01, new byte[] { 0xFF }), Der(0x02, new byte[] { 0x00 }))
                : Der(0x30);
            return Extension(BasicConstraintsOid, constraints, true);
        }

        private static byte[] SubjectKeyIdentifier(byte[] publicKey)
        {
            return Extension(SubjectKeyIdentifierOid, Der(0x04, ComputeKeyIdentifier(publicKey)));
        }

        private static byte[] AuthorityKeyIdentifier(byte[] keyIdentifier)
        {
            byte[] encodedKeyIdentifier = Der(0x30, Der(0x80, keyIdentifier));
            return Extension(
                AuthorityKeyIdentifierOid,
                encodedKeyIdentifier);
        }

        private static byte[] DirectoryName(byte[] serialNumber)
        {
            byte[] serialNumberAttribute = Der(
                0x30,
                Der(0x06, SerialNumberOid),
                Der(0x13, serialNumber));
            byte[] relativeName = Der(0x31, serialNumberAttribute);
            byte[] name = Der(0x30, relativeName);

            return Der(
                0x30,
                Der(0xA4, name));
        }

        private static byte[] Extension(byte[] oid, byte[] value)
        {
            return Extension(oid, value, false);
        }

        private static byte[] Extension(byte[] oid, byte[] value, bool critical)
        {
            return critical
                ? Der(0x30, Der(0x06, oid), Der(0x01, new byte[] { 0xFF }), Der(0x04, value))
                : Der(0x30, Der(0x06, oid), Der(0x04, value));
        }

        private static byte[] ComputeKeyIdentifier(byte[] publicKey)
        {
            return Sha1(Concatenate(new byte[] { 0x04 }, publicKey));
        }

        private static byte[] Sha1(byte[] input)
        {
            int messageLength = input.Length;
            int paddedLength = ((messageLength + 9 + 63) / 64) * 64;
            byte[] padded = new byte[paddedLength];
            Array.Copy(input, padded, messageLength);
            padded[messageLength] = 0x80;
            ulong bitLength = (ulong)messageLength * 8;
            for (int i = 0; i < 8; i++)
            {
                padded[padded.Length - 1 - i] = (byte)(bitLength >> (i * 8));
            }

            uint h0 = 0x67452301;
            uint h1 = 0xEFCDAB89;
            uint h2 = 0x98BADCFE;
            uint h3 = 0x10325476;
            uint h4 = 0xC3D2E1F0;
            uint[] words = new uint[80];

            for (int block = 0; block < padded.Length; block += 64)
            {
                for (int i = 0; i < 16; i++)
                {
                    int offset = block + (i * 4);
                    words[i] = (uint)((padded[offset] << 24) | (padded[offset + 1] << 16) |
                        (padded[offset + 2] << 8) | padded[offset + 3]);
                }

                for (int i = 16; i < 80; i++)
                {
                    words[i] = RotateLeft(words[i - 3] ^ words[i - 8] ^ words[i - 14] ^ words[i - 16], 1);
                }

                uint a = h0;
                uint b = h1;
                uint c = h2;
                uint d = h3;
                uint e = h4;
                for (int i = 0; i < 80; i++)
                {
                    uint f;
                    uint k;
                    if (i < 20)
                    {
                        f = (b & c) | (~b & d);
                        k = 0x5A827999;
                    }
                    else if (i < 40)
                    {
                        f = b ^ c ^ d;
                        k = 0x6ED9EBA1;
                    }
                    else if (i < 60)
                    {
                        f = (b & c) | (b & d) | (c & d);
                        k = 0x8F1BBCDC;
                    }
                    else
                    {
                        f = b ^ c ^ d;
                        k = 0xCA62C1D6;
                    }

                    uint temp = RotateLeft(a, 5) + f + e + k + words[i];
                    e = d;
                    d = c;
                    c = RotateLeft(b, 30);
                    b = a;
                    a = temp;
                }

                h0 += a;
                h1 += b;
                h2 += c;
                h3 += d;
                h4 += e;
            }

            byte[] digest = new byte[20];
            WriteUInt32(digest, 0, h0);
            WriteUInt32(digest, 4, h1);
            WriteUInt32(digest, 8, h2);
            WriteUInt32(digest, 12, h3);
            WriteUInt32(digest, 16, h4);
            return digest;
        }

        private static uint RotateLeft(uint value, int count)
        {
            return (value << count) | (value >> (32 - count));
        }

        private static void WriteUInt32(byte[] destination, int offset, uint value)
        {
            destination[offset] = (byte)(value >> 24);
            destination[offset + 1] = (byte)(value >> 16);
            destination[offset + 2] = (byte)(value >> 8);
            destination[offset + 3] = (byte)value;
        }

        private static byte[] Integer(byte[] value)
        {
            int first = 0;
            while (first < value.Length - 1 && value[first] == 0)
            {
                first++;
            }

            bool addZero = (value[first] & 0x80) != 0;
            byte[] encoded = new byte[value.Length - first + (addZero ? 1 : 0)];
            Array.Copy(value, first, encoded, addZero ? 1 : 0, value.Length - first);
            return Der(0x02, encoded);
        }

        private static byte[] Der(byte tag, params byte[][] values)
        {
            byte[] content = Concatenate(values);
            byte[] length = Length(content.Length);
            byte[] result = new byte[1 + length.Length + content.Length];
            result[0] = tag;
            Array.Copy(length, 0, result, 1, length.Length);
            Array.Copy(content, 0, result, 1 + length.Length, content.Length);
            return result;
        }

        private static byte[] Length(int length)
        {
            if (length < 128)
            {
                return new byte[] { (byte)length };
            }

            if (length < 256)
            {
                return new byte[] { 0x81, (byte)length };
            }

            return new byte[] { 0x82, (byte)(length >> 8), (byte)length };
        }

        private static byte[] Concatenate(params byte[][] values)
        {
            int length = 0;
            for (int i = 0; i < values.Length; i++)
            {
                length += values[i].Length;
            }

            byte[] result = new byte[length];
            int offset = 0;
            for (int i = 0; i < values.Length; i++)
            {
                Array.Copy(values[i], 0, result, offset, values[i].Length);
                offset += values[i].Length;
            }

            return result;
        }

        private static byte[] Copy(byte[] source, int offset, int count)
        {
            byte[] result = new byte[count];
            Array.Copy(source, offset, result, 0, count);
            return result;
        }

        private static byte[] Ascii(string value)
        {
            byte[] result = new byte[value.Length];
            for (int i = 0; i < value.Length; i++)
            {
                result[i] = (byte)value[i];
            }

            return result;
        }

        private static string ToAscii(byte[] value)
        {
            char[] result = new char[value.Length];
            for (int i = 0; i < value.Length; i++)
            {
                result[i] = (char)value[i];
            }

            return new string(result);
        }

        private static string ToUpperHex(byte[] value, int offset, int count)
        {
            const string Hex = "0123456789ABCDEF";
            char[] result = new char[count * 2];
            for (int i = 0; i < count; i++)
            {
                result[i * 2] = Hex[value[offset + i] >> 4];
                result[(i * 2) + 1] = Hex[value[offset + i] & 0x0F];
            }

            return new string(result);
        }
    }
}
