using System;
using System.Collections.Generic;

namespace PulsePing
{
    // Gaming stability metrics for a window of ping samples (milliseconds).
    // A negative sample means the probe was lost.
    static class StatsCalculator
    {
        public static double Average(IList<double> samples)
        {
            double total = 0;
            int count = 0;
            foreach (double sample in samples)
            {
                if (sample >= 0)
                {
                    total += sample;
                    count++;
                }
            }
            return count == 0 ? -1 : total / count;
        }

        public static double Jitter(IList<double> samples)
        {
            double total = 0;
            int count = 0;
            double previous = -1;
            foreach (double sample in samples)
            {
                if (sample < 0)
                {
                    continue;
                }
                if (previous >= 0)
                {
                    total += Math.Abs(sample - previous);
                    count++;
                }
                previous = sample;
            }
            return count == 0 ? 0 : total / count;
        }

        public static double LossPercent(IList<double> samples)
        {
            if (samples.Count == 0)
            {
                return 0;
            }
            int lost = 0;
            foreach (double sample in samples)
            {
                if (sample < 0)
                {
                    lost++;
                }
            }
            return 100.0 * lost / samples.Count;
        }

        // Plain verdict for queueing: stable, shaky or unstable.
        public static string QueueVerdict(IList<double> samples)
        {
            double average = Average(samples);
            if (average < 0)
            {
                return "unstable";
            }
            if (LossPercent(samples) > 5 || Jitter(samples) > 30)
            {
                return "unstable";
            }
            if (LossPercent(samples) > 1 || Jitter(samples) > 10 || average > 100)
            {
                return "shaky";
            }
            return "stable";
        }

        // Router vs ISP diagnosis from gateway and target averages.
        public static string Diagnose(double gatewayAverage, double targetAverage)
        {
            if (gatewayAverage < 0 && targetAverage < 0)
            {
                return "no connection";
            }
            if (gatewayAverage > 20)
            {
                return "router or Wi-Fi problem";
            }
            if (targetAverage > 100)
            {
                return "ISP or server problem";
            }
            return "connection looks healthy";
        }
    }
}
