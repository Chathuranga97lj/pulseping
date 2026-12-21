// Gaming-oriented stability statistics: percentiles, spike count, queue verdict, and router-vs-ISP diagnosis.

using System;
using System.Collections.Generic;

namespace PulsePing
{
    enum QueueVerdict
    {
        None,
        Stable,
        Spiky,
        Unstable
    }

    struct StabilityStats
    {
        public int OkCount;
        public int FailCount;
        public int TotalCount;
        public int SpikeCount;
        public double Avg;
        public double Min;
        public double Max;
        public double Median;
        public double P95;
        public double Jitter;
        public double LossPercent;
        public double SpikeLimitMs;
        public QueueVerdict Verdict;
    }

    static class StatsCalculator
    {
        /// <summary>Target loss at or above this, with a healthy router, means the target isn't answering.</summary>
        public const double TargetNotAnsweringLossPercent = 80.0;

        public static StabilityStats Compute(IList<double> samples, double spikeThresholdMs)
        {
            StabilityStats s = new StabilityStats();
            if (samples == null || samples.Count == 0)
            {
                s.SpikeLimitMs = spikeThresholdMs;
                return s;
            }

            s.TotalCount = samples.Count;
            List<double> valid = new List<double>();
            double sum = 0, min = double.MaxValue, max = 0, jitterSum = 0, prev = double.NaN;
            int jitterN = 0;

            for (int i = 0; i < samples.Count; i++)
            {
                double v = samples[i];
                if (double.IsNaN(v))
                {
                    s.FailCount++;
                    prev = double.NaN;
                    continue;
                }
                s.OkCount++;
                valid.Add(v);
                sum += v;
                if (v < min) min = v;
                if (v > max) max = v;
                if (!double.IsNaN(prev))
                {
                    jitterSum += Math.Abs(v - prev);
                    jitterN++;
                }
                prev = v;
            }

            s.LossPercent = s.FailCount * 100.0 / s.TotalCount;
            if (s.OkCount > 0)
            {
                s.Avg = sum / s.OkCount;
                s.Min = min;
                s.Max = max;
                if (jitterN > 0) s.Jitter = jitterSum / jitterN;

                valid.Sort();
                s.Median = Percentile(valid, 0.50);
                s.P95 = Percentile(valid, 0.95);
                s.SpikeLimitMs = Math.Max(spikeThresholdMs, s.Median + 30.0);

                for (int i = 0; i < valid.Count; i++)
                    if (valid[i] > s.SpikeLimitMs) s.SpikeCount++;
            }
            else
            {
                s.SpikeLimitMs = spikeThresholdMs;
            }

            if (s.TotalCount < 5)
            {
                s.Verdict = QueueVerdict.None;
            }
            else if (s.OkCount == 0 || s.LossPercent >= 2.0 || s.Jitter >= 20.0 ||
                     (s.SpikeCount * 100.0 / s.OkCount) >= 15.0 || s.P95 >= 150.0)
            {
                s.Verdict = QueueVerdict.Unstable;
            }
            else if (s.LossPercent > 0 || s.Jitter >= 10.0 || s.SpikeCount >= 2 || s.P95 >= 90.0)
            {
                s.Verdict = QueueVerdict.Spiky;
            }
            else
            {
                s.Verdict = QueueVerdict.Stable;
            }

            return s;
        }

        /// <summary>True when the router probe itself shows loss, jitter or slow replies (so the trouble is local).</summary>
        public static bool GatewayUnstable(StabilityStats gateway)
        {
            return gateway.OkCount == 0 || gateway.LossPercent >= 2.0 || gateway.Jitter >= 8.0 || gateway.P95 >= 25.0;
        }

        public static string Diagnose(StabilityStats target, StabilityStats gateway, bool hasGateway, string connType)
        {
            if (target.TotalCount < 5) return "";
            string link = string.IsNullOrEmpty(connType) ? "Network" : connType;

            if (hasGateway && gateway.TotalCount >= 5)
            {
                if (GatewayUnstable(gateway))
                {
                    string gwDetail = gateway.OkCount == 0
                        ? "router unreachable"
                        : "router P95 " + FormatMs(gateway.P95);
                    return "Local " + link + " / router instability detected (" + gwDetail + ")";
                }

                // Nothing (or almost nothing) gets through to the target while the router answers:
                // there are no spikes to blame. Most often the internet behind the router is down
                // (mobile data used up, ISP outage); otherwise the target doesn't answer this mode.
                if (target.OkCount == 0 || target.LossPercent >= TargetNotAnsweringLossPercent)
                {
                    return "Target not answering, router is fine (" + FormatMs(gateway.Avg) +
                           ") \u2014 ISP or mobile data down, or the target blocks this mode";
                }

                if ((target.Verdict == QueueVerdict.Spiky || target.Verdict == QueueVerdict.Unstable) &&
                    gateway.LossPercent == 0 && gateway.P95 < 15.0)
                {
                    return "Router is clean (" + FormatMs(gateway.Avg) + ") \u2014 spikes are on your ISP or game route";
                }
            }

            if (target.Verdict == QueueVerdict.Stable) return "Connection looks stable for gaming";
            if (target.Verdict == QueueVerdict.Spiky) return "Noticeable jitter/spikes \u2014 may stutter in-game";
            return "Unstable connection \u2014 high loss or latency spikes";
        }

        static double Percentile(List<double> sorted, double p)
        {
            if (sorted.Count == 0) return 0;
            if (sorted.Count == 1) return sorted[0];
            double idx = p * (sorted.Count - 1);
            int lo = (int)Math.Floor(idx);
            int hi = (int)Math.Ceiling(idx);
            if (lo == hi) return sorted[lo];
            return sorted[lo] + (sorted[hi] - sorted[lo]) * (idx - lo);
        }

        static string FormatMs(double ms)
        {
            return (ms < 10 ? ms.ToString("0.0") : ms.ToString("0")) + " ms";
        }
    }
}
