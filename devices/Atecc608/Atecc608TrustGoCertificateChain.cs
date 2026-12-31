// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace Iot.Device.Atecc608
{
    /// <summary>
    /// Contains a DER-encoded certificate chain reconstructed from an ATECC608 Trust&amp;GO device.
    /// </summary>
    public sealed class Atecc608TrustGoCertificateChain
    {
        /// <summary>
        /// Gets the TNGTLS device certificate template identifier.
        /// </summary>
        public byte DeviceTemplateId { get; }

        /// <summary>
        /// Gets the DER-encoded device certificate.
        /// </summary>
        public byte[] DeviceCertificate { get; }

        /// <summary>
        /// Gets the 64-byte P-256 public point embedded in the device certificate.
        /// </summary>
        public byte[] DevicePublicKey { get; }

        /// <summary>
        /// Gets the DER-encoded Microchip signer certificate.
        /// </summary>
        public byte[] SignerCertificate { get; }

        /// <summary>
        /// Gets the DER-encoded Microchip root CA certificate.
        /// </summary>
        public byte[] RootCertificate { get; }

        internal Atecc608TrustGoCertificateChain(
            byte deviceTemplateId,
            byte[] deviceCertificate,
            byte[] devicePublicKey,
            byte[] signerCertificate,
            byte[] rootCertificate)
        {
            DeviceTemplateId = deviceTemplateId;
            DeviceCertificate = deviceCertificate;
            DevicePublicKey = devicePublicKey;
            SignerCertificate = signerCertificate;
            RootCertificate = rootCertificate;
        }
    }
}
