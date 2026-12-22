// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using UnitsNet;

namespace Iot.Device.Ens160
{
    /// <summary>
    /// A set of ENS160 air quality readings.
    /// </summary>
    public struct AirQualityMeasurement
    {
        internal AirQualityMeasurement(SensorValidity validity, AirQualityIndex airQualityIndex, VolumeConcentration totalVolatileOrganicCompounds, VolumeConcentration equivalentCarbonDioxide)
        {
            Validity = validity;
            AirQualityIndex = airQualityIndex;
            TotalVolatileOrganicCompounds = totalVolatileOrganicCompounds;
            EquivalentCarbonDioxide = equivalentCarbonDioxide;
        }

        /// <summary>
        /// Gets the validity state reported with the measurement.
        /// </summary>
        public SensorValidity Validity { get; }

        /// <summary>
        /// Gets the UBA air quality index. Undefined numeric values may be reported when output is invalid.
        /// </summary>
        public AirQualityIndex AirQualityIndex { get; }

        /// <summary>
        /// Gets the estimated total volatile organic compounds concentration.
        /// </summary>
        public VolumeConcentration TotalVolatileOrganicCompounds { get; }

        /// <summary>
        /// Gets the equivalent CO2 concentration. This is an estimate, not a direct CO2 measurement.
        /// </summary>
        public VolumeConcentration EquivalentCarbonDioxide { get; }
    }
}
