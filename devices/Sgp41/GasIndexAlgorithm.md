# Gas-index algorithm

The SGP41 provides separate raw VOC and NOx signals. Each needs its own algorithm instance and history. The resulting indices describe changes relative to learned conditions; they are not gas concentrations, a health assessment, or an absolute air-quality measurement.

This is the algorythm from [Sensirion](https://github.com/Sensirion/gas-index-algorithm) and its has been reimplemented in C# for .NET nanoFramework.

## 1. Initialize and sample

Choose VOC or NOx for each instance. Configure a fixed sampling interval `dt` in seconds; the default is 1 second. Feed the appropriate humidity- and temperature-compensated raw signal to each instance at that interval. The reference documents testing at 1 and 10 seconds. The sensor's conditioning and operating requirements still apply.

Each instance maintains a previous raw signal, a learned mean and standard deviation, learning and gating timers, and three low-pass filter values. These must persist between calls. Do not mix samples from different channels or sensors in the same instance.

The initial index is zero. While the algorithm's uptime at the **start** of a call is at most 45 seconds, it increments uptime by `dt` and returns zero without processing the sample. At a 1-second interval this is 46 calls; normal processing begins on call 47. This software blackout is separate from sensor conditioning.

## 2. Accept and normalize the raw signal

After blackout, a raw integer is accepted only when it is greater than 0 and less than 65000. Invalid inputs leave the previous normalized raw value unchanged; if none has been accepted, that value remains zero. The reference continues processing with that retained value rather than reporting an error.

For an accepted input, clamp the raw value to `[minimum + 1, minimum + 32767]` and subtract `minimum`:

| Channel | Raw minimum | Clamped raw range |
| --- | ---: | ---: |
| VOC | 20000 | 20001 to 52767 |
| NOx | 10000 | 10001 to 42767 |

Call the resulting value `x`. The raw minimum is an internal offset, not a concentration threshold.

## 3. Compare the sample with its learned baseline

Let `mean` and `std` be the estimator values from the **previous** processed sample, and let `gain` default to 230. The metal-oxide model computes an intermediate response:

- VOC: `gain * (mean - x) / (std + 220)`
- NOx: `gain * (x - mean) / 2000`

The channels have opposite response directions. VOC uses the learned variability; NOx uses a fixed denominator. Before the estimator has its first valid sample, NOx bypasses this model and uses its configured index offset instead. VOC does not have this bypass.

## 4. Map the response to an index

The response passes through a sigmoid, with separate shape parameters:

| Channel | Center | Slope | Default index offset |
| --- | ---: | ---: | ---: |
| VOC | 213 | -0.0065 | 100 |
| NOx | 614 | -0.0101 | 1 |

For response `r`, center `c`, and slope `k`, first form `p = 1 / (1 + exp(k * (r - c)))`. The output is scaled to a nominal maximum of 500 and adjusted for the configured index offset:

- For `r < 0`, use `500 * p * offset / defaultOffset`.
- For `r >= 0`, use `(500 + shift) * p - shift`. For VOC, `shift = (500 - 5 * offset) / 4`; for NOx, `shift = 500 * (1 - offset) / 499`.

The reference returns 500 or 0 directly if the exponential's argument is respectively below -50 or above 50, avoiding exponential overflow.

## 5. Smooth the index adaptively

The reference maintains fast and slow filters of the sigmoid output, with time constants of 20 and 500 seconds. An ordinary filter with time constant `tau` uses coefficient `a = dt / (tau + dt)` and updates its value toward the current input by the fraction `a`. On the first input all three filter values start at that input.

After updating the fast and slow filters, calculate their absolute difference `d`. The third, output filter uses the time constant `20 + 480 * exp(-0.2 * d)` seconds. A larger difference makes it respond more quickly; a small difference provides stronger smoothing.

The filtered value is floored at 0.5. After the estimator update below, the reference adds 0.5 and truncates to an integer. It documents 0 during blackout and indices from 1 to 500 afterward. Use the filtered, unrounded value for gating, not the returned integer.

## 6. Update the baseline for the next sample

Only a positive normalized raw value updates the estimator. Therefore, an invalid input after a valid reading repeats the previous normalized sample for estimation as well as index calculation.

On the first estimator update, store `x` as the raw baseline and initialize the mean's relative part to zero. The initial standard deviation is 50 by default. On later updates:

1. Keep the mean as a baseline plus a relative part. When the relative part reaches either 100 or -100, fold it into the baseline and reset that part to zero. This maintains numerical headroom without changing the mean.
2. Derive mean and variance learning rates from the configured interval and learning time constants. The default long-term time constant for each is 12 hours. Initial learning uses a 20-second VOC mean time constant or a 1200-second NOx mean time constant; the initial variance time constant is 2500 seconds.
3. Transition smoothly from initial to long-term learning using elapsed estimator time. The mean transition is centered at 0.75 hours for VOC and 4.75 hours for NOx; the variance transition is centered at 1.45 and 5.70 hours respectively. These are transition centers, not abrupt cutoffs.
4. Reduce the learning rates when the filtered index is high, as described in the next section. Then update the mean and standard deviation from the difference between `x` and the current mean.
5. Use the updated mean and standard deviation in the model on the **next** call. The reference uses scaled intermediate arithmetic and additional scaling for large deviations to preserve numerical headroom.

The NOx model does not use the learned standard deviation, so its initial standard deviation and variance learning time do not affect its index.

## 7. Gate learning during high-index events

Gating limits how quickly an event changes the baseline. Its normal threshold is 340 for VOC and 30 for NOx. During initial learning, the threshold starts near 510 and transitions toward the channel's normal threshold; the mean and variance use their respective transition times. The transition and the reduction of learning rates are sigmoid-shaped rather than hard switches.

A gating-duration accumulator grows while gating is strong and falls toward zero when gating is weak. Its default maximum is 180 minutes for VOC and 720 minutes for NOx. When exceeded, the gating-transition timer is reset, raising the threshold again so learning can resume. This is not a simple stopwatch that immediately disables gating at the limit.

## 8. Reset, persistence, and tuning

- Reset clears runtime state and restarts the blackout, while retaining tuning.
- VOC baseline state can be saved after at least three hours of continuous operation and restored after an interruption of no more than ten minutes. The stored values are the learned mean and standard deviation. Restore after initialization and any tuning; the reference still runs its initial blackout. State persistence is documented for VOC only. The caller must store the values and check these conditions; the binding does not enforce the channel or elapsed-time limits.
- Defaults and documented tuning ranges are:

  | Parameter | Default | Range |
  | --- | --- | --- |
  | Index offset | VOC 100; NOx 1 | 1 to 250 |
  | Mean learning time | 12 hours | 1 to 1000 hours |
  | Variance learning time | 12 hours | 1 to 1000 hours |
  | Maximum gating duration | VOC 180; NOx 720 minutes | 0 to 3000 minutes |
  | Initial standard deviation | 50 | 10 to 5000 |
  | Gain | 230 | 1 to 1000 |

  The documented meaning of a zero gating duration is to disable gating. The reference still calculates gating and resets its transition timer when the accumulated duration exceeds zero; it does not freeze baseline learning. Changing tuning reinitializes the estimator and filter in the reference; configure it before processing and before restoring VOC state.
