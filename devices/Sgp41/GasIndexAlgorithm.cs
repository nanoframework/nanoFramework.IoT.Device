// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Based on Sensirion's gas-index algorithm: https://github.com/Sensirion/gas-index-algorithm
// Copyright (c) 2022, Sensirion AG. All rights reserved.
// The upstream BSD-3-Clause notice is in LICENSE.Sensirion.txt.

using System;

namespace Iot.Device.Sgp41
{
    /// <summary>
    /// Identifies the raw signal channel used by the gas index algorithm.
    /// </summary>
    public enum GasIndexAlgorithmType
    {
        /// <summary>
        /// VOC channel.
        /// </summary>
        Voc,

        /// <summary>
        /// NOx channel.
        /// </summary>
        Nox
    }

    /// <summary>
    /// Calculates Sensirion VOC or NOx gas indices from SGP41 raw signals.
    /// </summary>
    public sealed class GasIndexAlgorithm
    {
        private const double InitialBlackout = 45.0;
        private const double VocRawMinimum = 20000.0;
        private const double NoxRawMinimum = 10000.0;
        private const double MeanVarianceGammaScaling = 64.0;
        private const double AdditionalMeanGammaScaling = 64.0;

        private readonly bool _isVoc;
        private readonly double _samplingInterval;
        private readonly double _rawMinimum;
        private readonly double _gatingThreshold;
        private readonly double _initialMeanDuration;
        private readonly double _initialVarianceDuration;

        private double _uptime;
        private double _sraw;
        private double _gasIndex;
        private bool _initialized;
        private double _mean;
        private double _srawOffset;
        private double _std;
        private double _uptimeGamma;
        private double _uptimeGating;
        private double _gatingDurationMinutes;
        private double _gammaMean;
        private double _gammaVariance;
        private double _gammaInitialMean;
        private double _gammaInitialVariance;
        private double _gammaMeanCurrent;
        private double _gammaVarianceCurrent;

        private bool _adaptiveInitialized;
        private double _fastFilter;
        private double _slowFilter;
        private double _outputFilter;
        private double _indexOffset;
        private double _tauMeanHours;
        private double _tauVarianceHours;
        private double _gatingMaxDurationMinutes;
        private double _stdInitial;
        private double _indexGain;

        /// <summary>
        /// Initializes a new instance of the <see cref="GasIndexAlgorithm"/> class with a one-second sampling interval.
        /// </summary>
        /// <param name="algorithmType">The channel to process.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="algorithmType"/> is not a supported channel.</exception>
        public GasIndexAlgorithm(GasIndexAlgorithmType algorithmType)
            : this(algorithmType, 1.0)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GasIndexAlgorithm"/> class.
        /// </summary>
        /// <param name="algorithmType">The channel to process.</param>
        /// <param name="samplingInterval">The fixed, finite, positive sampling interval in seconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="algorithmType"/> is not supported, or <paramref name="samplingInterval"/> is not finite and positive.
        /// </exception>
        public GasIndexAlgorithm(GasIndexAlgorithmType algorithmType, double samplingInterval)
        {
            if (double.IsNaN(samplingInterval) || double.IsInfinity(samplingInterval) || samplingInterval <= 0)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (algorithmType != GasIndexAlgorithmType.Voc && algorithmType != GasIndexAlgorithmType.Nox)
            {
                throw new ArgumentOutOfRangeException();
            }

            _isVoc = algorithmType == GasIndexAlgorithmType.Voc;
            _samplingInterval = samplingInterval;
            _rawMinimum = _isVoc ? VocRawMinimum : NoxRawMinimum;
            _gatingThreshold = _isVoc ? 340.0 : 30.0;
            _initialMeanDuration = _isVoc ? 3600.0 * 0.75 : 3600.0 * 4.75;
            _initialVarianceDuration = _isVoc ? 3600.0 * 1.45 : 3600.0 * 5.70;
            Reset();
            SetTuningParameters(
                _isVoc ? 100 : 1,
                12,
                12,
                _isVoc ? 180 : 720,
                50,
                230);
        }

        /// <summary>
        /// Gets the sampling interval in seconds.
        /// </summary>
        public double SamplingInterval => _samplingInterval;

        /// <summary>
        /// Gets the configured algorithm channel.
        /// </summary>
        public GasIndexAlgorithmType AlgorithmType => _isVoc ? GasIndexAlgorithmType.Voc : GasIndexAlgorithmType.Nox;

        /// <summary>
        /// Resets runtime state and the initial blackout while retaining tuning.
        /// </summary>
        public void Reset()
        {
            _uptime = 0.0;
            _sraw = 0.0;
            _gasIndex = 0.0;
            InitializeEstimatorAndFilters();
        }

        /// <summary>
        /// Processes one raw VOC or NOx sample.
        /// </summary>
        /// <param name="raw">Raw sensor signal in ticks.</param>
        /// <returns>The filtered gas index from 0 to 500.</returns>
        public int Process(int raw)
        {
            Process(raw, out int index);
            return index;
        }

        /// <summary>
        /// Processes one raw VOC or NOx sample.
        /// </summary>
        /// <param name="raw">Raw sensor signal in ticks.</param>
        /// <param name="gasIndex">The filtered gas index from 0 to 500.</param>
        public void Process(int raw, out int gasIndex)
        {
            if (_uptime <= InitialBlackout)
            {
                _uptime += _samplingInterval;
            }
            else
            {
                if (raw > 0 && raw < 65000)
                {
                    if (raw < (int)(_rawMinimum + 1))
                    {
                        raw = (int)(_rawMinimum + 1);
                    }
                    else if (raw > (int)(_rawMinimum + 32767))
                    {
                        raw = (int)(_rawMinimum + 32767);
                    }

                    _sraw = raw - _rawMinimum;
                }

                if (_isVoc || _initialized)
                {
                    double response = _isVoc
                        ? (_indexGain * (_mean + _srawOffset - _sraw) / (_std + 220.0))
                        : (_indexGain * (_sraw - (_mean + _srawOffset)) / 2000.0);
                    _gasIndex = SigmoidScaled(response);
                }
                else
                {
                    _gasIndex = _indexOffset;
                }

                _gasIndex = AdaptiveLowPass(_gasIndex);
                if (_gasIndex < 0.5)
                {
                    _gasIndex = 0.5;
                }

                if (_sraw > 0)
                {
                    UpdateEstimator(_sraw);
                }
            }

            gasIndex = (int)(_gasIndex + 0.5);
        }

        /// <summary>
        /// Gets the learned mean and standard deviation.
        /// </summary>
        /// <remarks>
        /// Sensirion supports saving state for VOC only, after at least three hours of continuous operation.
        /// The caller is responsible for storing the values and checking these conditions; they are not enforced.
        /// </remarks>
        /// <param name="mean">Learned mean.</param>
        /// <param name="std">Learned standard deviation.</param>
        public void GetStates(out double mean, out double std)
        {
            mean = _mean + _srawOffset;
            std = _std;
        }

        /// <summary>
        /// Restores a learned mean and standard deviation.
        /// </summary>
        /// <remarks>
        /// Sensirion supports restoring VOC state only after interruptions of no more than ten minutes.
        /// Call once after construction or <see cref="Reset"/> and any optional
        /// <see cref="SetTuningParameters"/> call, before processing samples. The initial blackout still applies.
        /// The caller is responsible for checking the channel and interruption duration; they are not enforced.
        /// </remarks>
        /// <param name="mean">Finite learned mean.</param>
        /// <param name="std">Finite, positive learned standard deviation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="mean"/> is not finite, or <paramref name="std"/> is not finite and positive.
        /// </exception>
        public void SetStates(double mean, double std)
        {
            if (double.IsNaN(mean) || double.IsInfinity(mean))
            {
                throw new ArgumentOutOfRangeException();
            }

            if (double.IsNaN(std) || double.IsInfinity(std) || std <= 0)
            {
                throw new ArgumentOutOfRangeException();
            }

            _mean = mean;
            _srawOffset = 0.0;
            _std = std;
            _initialized = true;
            _uptimeGamma = 3.0 * 3600.0;
            _sraw = mean;
        }

        /// <summary>
        /// Configures all supported tuning parameters and reinitializes learning and filters.
        /// </summary>
        /// <param name="indexOffset">Index offset from 1 to 250.</param>
        /// <param name="learningTimeOffsetHours">Mean learning time in hours from 1 to 1000.</param>
        /// <param name="learningTimeGainHours">Variance learning time in hours from 1 to 1000.</param>
        /// <param name="gatingMaxDurationMinutes">Maximum gating duration in minutes from 0 to 3000.</param>
        /// <param name="stdInitial">Initial standard deviation from 10 to 5000.</param>
        /// <param name="gainFactor">Model gain from 1 to 1000.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A tuning parameter is outside its documented range.
        /// </exception>
        public void SetTuningParameters(
            int indexOffset,
            int learningTimeOffsetHours,
            int learningTimeGainHours,
            int gatingMaxDurationMinutes,
            int stdInitial,
            int gainFactor)
        {
            if (indexOffset < 1 || indexOffset > 250)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (learningTimeOffsetHours < 1 || learningTimeOffsetHours > 1000)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (learningTimeGainHours < 1 || learningTimeGainHours > 1000)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (gatingMaxDurationMinutes < 0 || gatingMaxDurationMinutes > 3000)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (stdInitial < 10 || stdInitial > 5000)
            {
                throw new ArgumentOutOfRangeException();
            }

            if (gainFactor < 1 || gainFactor > 1000)
            {
                throw new ArgumentOutOfRangeException();
            }

            _indexOffset = indexOffset;
            _tauMeanHours = learningTimeOffsetHours;
            _tauVarianceHours = learningTimeGainHours;
            _gatingMaxDurationMinutes = gatingMaxDurationMinutes;
            _stdInitial = stdInitial;
            _indexGain = gainFactor;
            InitializeEstimatorAndFilters();
        }

        /// <summary>
        /// Gets all current tuning parameters.
        /// </summary>
        /// <param name="indexOffset">Index offset.</param>
        /// <param name="learningTimeOffsetHours">Mean learning time in hours.</param>
        /// <param name="learningTimeGainHours">Variance learning time in hours.</param>
        /// <param name="gatingMaxDurationMinutes">Maximum gating duration in minutes.</param>
        /// <param name="stdInitial">Initial standard deviation.</param>
        /// <param name="gainFactor">Model gain.</param>
        public void GetTuningParameters(
            out int indexOffset,
            out int learningTimeOffsetHours,
            out int learningTimeGainHours,
            out int gatingMaxDurationMinutes,
            out int stdInitial,
            out int gainFactor)
        {
            indexOffset = (int)_indexOffset;
            learningTimeOffsetHours = (int)_tauMeanHours;
            learningTimeGainHours = (int)_tauVarianceHours;
            gatingMaxDurationMinutes = (int)_gatingMaxDurationMinutes;
            stdInitial = (int)_stdInitial;
            gainFactor = (int)_indexGain;
        }

        private static double Sigmoid(double sample, double center, double slope)
        {
            double argument = slope * (sample - center);
            if (argument < -50.0)
            {
                return 1.0;
            }

            if (argument > 50.0)
            {
                return 0.0;
            }

            return 1.0 / (1.0 + Math.Exp(argument));
        }

        private void InitializeEstimatorAndFilters()
        {
            _initialized = false;
            _mean = 0.0;
            _srawOffset = 0.0;
            _std = _stdInitial;
            _uptimeGamma = 0.0;
            _uptimeGating = 0.0;
            _gatingDurationMinutes = 0.0;

            _gammaMean = (AdditionalMeanGammaScaling * MeanVarianceGammaScaling * (_samplingInterval / 3600.0))
                / (_tauMeanHours + (_samplingInterval / 3600.0));
            _gammaVariance = (MeanVarianceGammaScaling * (_samplingInterval / 3600.0))
                / (_tauVarianceHours + (_samplingInterval / 3600.0));
            _gammaInitialMean = (AdditionalMeanGammaScaling * MeanVarianceGammaScaling * _samplingInterval)
                / ((_isVoc ? 20.0 : 1200.0) + _samplingInterval);
            _gammaInitialVariance = (MeanVarianceGammaScaling * _samplingInterval)
                / (2500.0 + _samplingInterval);
            _gammaMeanCurrent = 0.0;
            _gammaVarianceCurrent = 0.0;

            _adaptiveInitialized = false;
            _fastFilter = 0.0;
            _slowFilter = 0.0;
            _outputFilter = 0.0;
        }

        private double SigmoidScaled(double response)
        {
            double argument = (_isVoc ? -0.0065 : -0.0101) * (response - (_isVoc ? 213.0 : 614.0));
            if (argument < -50.0)
            {
                return 500.0;
            }

            if (argument > 50.0)
            {
                return 0.0;
            }

            double probability = 1.0 / (1.0 + Math.Exp(argument));
            if (response < 0.0)
            {
                double defaultOffset = _isVoc ? 100.0 : 1.0;
                return (_indexOffset / defaultOffset) * (500.0 / (1.0 + Math.Exp(argument)));
            }

            double shift = _isVoc
                ? (500.0 - (5.0 * _indexOffset)) / 4.0
                : (500.0 * (1.0 - _indexOffset)) / 499.0;
            return ((500.0 + shift) * probability) - shift;
        }

        private double AdaptiveLowPass(double sample)
        {
            if (!_adaptiveInitialized)
            {
                _fastFilter = sample;
                _slowFilter = sample;
                _outputFilter = sample;
                _adaptiveInitialized = true;
            }

            double fastCoefficient = _samplingInterval / (20.0 + _samplingInterval);
            double slowCoefficient = _samplingInterval / (500.0 + _samplingInterval);
            _fastFilter = ((1.0 - fastCoefficient) * _fastFilter) + (fastCoefficient * sample);
            _slowFilter = ((1.0 - slowCoefficient) * _slowFilter) + (slowCoefficient * sample);

            double difference = _fastFilter - _slowFilter;
            if (difference < 0)
            {
                difference = -difference;
            }

            double tau = ((500.0 - 20.0) * Math.Exp(-0.2 * difference)) + 20.0;
            double outputCoefficient = _samplingInterval / (_samplingInterval + tau);
            _outputFilter = ((1.0 - outputCoefficient) * _outputFilter) + (outputCoefficient * sample);
            return _outputFilter;
        }

        private void UpdateEstimator(double sraw)
        {
            if (!_initialized)
            {
                _initialized = true;
                _srawOffset = sraw;
                _mean = 0.0;
                return;
            }

            if (_mean >= 100.0 || _mean <= -100.0)
            {
                _srawOffset += _mean;
                _mean = 0.0;
            }

            sraw -= _srawOffset;
            CalculateGamma();

            double delta = (sraw - _mean) / MeanVarianceGammaScaling;
            double c = delta < 0.0 ? (_std - delta) : (_std + delta);
            double additionalScaling = 1.0;
            if (c > 1440.0)
            {
                additionalScaling = (c / 1440.0) * (c / 1440.0);
            }

            _std = Math.Sqrt(
                additionalScaling * (MeanVarianceGammaScaling - _gammaVarianceCurrent))
                * Math.Sqrt(
                    (_std * (_std / (MeanVarianceGammaScaling * additionalScaling)))
                    + ((_gammaVarianceCurrent * delta / additionalScaling) * delta));
            _mean += _gammaMeanCurrent * delta / AdditionalMeanGammaScaling;
        }

        private void CalculateGamma()
        {
            double uptimeLimit = 32767.0 - _samplingInterval;
            if (_uptimeGamma < uptimeLimit)
            {
                _uptimeGamma += _samplingInterval;
            }

            if (_uptimeGating < uptimeLimit)
            {
                _uptimeGating += _samplingInterval;
            }

            double sigmoidMeanTransition = Sigmoid(
                _uptimeGamma,
                _initialMeanDuration,
                0.01);
            double gammaMean = _gammaMean
                + ((_gammaInitialMean - _gammaMean) * sigmoidMeanTransition);

            double gatingThresholdMean = GatingThreshold(_initialMeanDuration);
            double sigmoidGatingMean = Sigmoid(_gasIndex, gatingThresholdMean, 0.09);
            _gammaMeanCurrent = sigmoidGatingMean * gammaMean;

            double sigmoidVarianceTransition = Sigmoid(
                _uptimeGamma,
                _initialVarianceDuration,
                0.01);
            double gammaVariance = _gammaVariance
                + ((_gammaInitialVariance - _gammaVariance)
                   * (sigmoidVarianceTransition - sigmoidMeanTransition));

            double gatingThresholdVariance = GatingThreshold(_initialVarianceDuration);
            double sigmoidGatingVariance = Sigmoid(_gasIndex, gatingThresholdVariance, 0.09);
            _gammaVarianceCurrent = sigmoidGatingVariance * gammaVariance;

            _gatingDurationMinutes += (_samplingInterval / 60.0)
                * (((1.0 - sigmoidGatingMean) * (1.0 + 0.3)) - 0.3);
            if (_gatingDurationMinutes < 0)
            {
                _gatingDurationMinutes = 0.0;
            }

            if (_gatingDurationMinutes > _gatingMaxDurationMinutes)
            {
                _uptimeGating = 0.0;
            }
        }

        private double GatingThreshold(double initialDuration)
        {
            return _gatingThreshold
                + ((510.0 - _gatingThreshold)
                   * Sigmoid(_uptimeGating, initialDuration, 0.01));
        }
    }
}
