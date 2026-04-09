// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Net;
using Iot.Device.MulticastDns.Enum;

namespace Iot.Device.MulticastDns.Entities
{
    /// <summary>
    /// The base class for Address resources.
    /// </summary>
    public abstract class AddressResource : Resource
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AddressResource" /> class.
        /// </summary>
        /// <param name="domain">The domain this Record points to.</param>
        /// <param name="type">The type of this resource.</param>
        /// <param name="ttl">The TTL of this resource.</param>
        /// <param name="resourceClass">The DNS class of this resource.</param>
        protected AddressResource(string domain, DnsResourceType type, int ttl, ushort resourceClass = ClassInternetCacheFlush) : base(domain, type, ttl, resourceClass)
        {
        }

        /// <summary>
        /// Gets or sets the address that points to the domain.
        /// </summary>
        public IPAddress Address { get; set; }

        /// <summary>
        /// Returns a <see cref="Span{T}"/> representation of this Resource.
        /// </summary>
        /// <returns>A <see cref="Span{T}"/> representation of this Resource.</returns>
        protected override Span<byte> GetBytesInternal() => Address.GetAddressBytes();
    }
}
