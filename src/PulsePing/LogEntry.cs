// One line in the activity log (either a plain status message or a structured probe sample).

using System.Drawing;

namespace PulsePing
{
    class LogEntry
    {
        public readonly bool IsStructured;
        public readonly string Text;
        public Color Color;

        public readonly string Time;
        public readonly string Metric;
        public Color MetricColor;
        public readonly string Detail;
        public Color DetailColor;
        public readonly string Gateway;

        public LogEntry(string text, Color color)
        {
            Text = text;
            Color = color;
        }

        public LogEntry(string time, string metric, Color metricColor, string detail, Color detailColor, string gateway)
        {
            IsStructured = true;
            Time = time;
            Metric = metric;
            MetricColor = metricColor;
            Detail = detail;
            DetailColor = detailColor;
            Gateway = gateway ?? "";

            string gw = Gateway.Length > 0 ? "  |  " + Gateway : "";
            Text = time + "   " + metric.PadLeft(9) + "   " + detail + gw;
            Color = detailColor;
        }

        /// <summary>Moves the colors to the new palette after Theme.Apply.</summary>
        public void Retheme(Color[] old)
        {
            Color = Theme.Remap(Color, old);
            MetricColor = Theme.Remap(MetricColor, old);
            DetailColor = Theme.Remap(DetailColor, old);
        }

        public override string ToString()
        {
            return Text;
        }
    }
}
