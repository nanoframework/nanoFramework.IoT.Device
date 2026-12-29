// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using Iot.Device.MulticastDns.Enum;
using Iot.Device.MulticastDns.Package;

namespace Iot.Device.MulticastDns.Entities
{
    /// <summary>
    /// The base class for a Target Resource.
    /// </summary>
    public abstract class TargetResource : Resource
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TargetResource" /> class.
        /// </summary>
        /// <param name="domain">The domain this Record points to.</param>
        /// <param name="type">The type of this resource.</param>
        /// <param name="ttl">The TTL of this resource.</param>
        protected TargetResource(string domain, DnsResourceType type, int ttl, ushort resourceClass = ClassInternetCacheFlush) : base(domain, type, ttl, resourceClass)
        {
        }

        /// <summary>
        /// Gets or sets the target this resource points to.
        /// </summary>
        public string Target { get; set; }

        /// <summary>
        /// Returns a <see cref="Span{T}"/> representation of this Resource.
        /// </summary>
        /// <returns>A <see cref="Span{T}"/> representation of this Resource.</returns>
        protected override byte[] GetBytesInternal()
        {
            var packetBuilder = new PacketBuilder();
            packetBuilder.Add(Target);
            return packetBuilder.GetBytes().ToArray();
        }
    }
}
