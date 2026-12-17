// One line in the activity log: either an event (started, stopped, network changed...) or a probe sample.
// Both carry a time, so the log's time column is always filled.

using System.Drawing;

namespace PulsePing
{
    class LogEntry
    {
        public readonly bool IsStructured;
        public readonly string Text;
        public readonly Color Color;

        public readonly string Time;
        public readonly string Metric;
        public readonly Color MetricColor;
        public readonly string Detail;
        public readonly Color DetailColor;
        public readonly string Gateway;
        public readonly Color GatewayColor;
        public readonly bool Failed;

        /// <summary>An event line: a time and a message.</summary>
        public LogEntry(string time, string message, Color color)
        {
            Time = time ?? "";
            Detail = message ?? "";
            Color = color;
            Text = Time.Length > 0 ? Time + "   " + Detail : Detail;
        }

        /// <summary>A probe sample: time, result, detail and (optionally) the router probe.</summary>
        public LogEntry(string time, string metric, Color metricColor, string detail, Color detailColor,
            string gateway, Color gatewayColor, bool failed)
        {
            IsStructured = true;
            Time = time;
            Metric = metric;
            MetricColor = metricColor;
            Detail = detail;
            DetailColor = detailColor;
            Gateway = gateway ?? "";
            GatewayColor = gatewayColor;
            Failed = failed;

            string gw = Gateway.Length > 0 ? "  |  " + Gateway : "";
            Text = time + "   " + metric.PadLeft(9) + "   " + detail + gw;
            Color = detailColor;
        }

        public override string ToString()
        {
            return Text;
        }
    }
}
