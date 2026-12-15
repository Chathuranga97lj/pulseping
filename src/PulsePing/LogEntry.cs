// One colored line in the activity log.

using System.Drawing;

namespace PulsePing
{
    class LogEntry
    {
        public string Text;
        public Color Color;
        public LogEntry(string text, Color color) { Text = text; Color = color; }
        public override string ToString() { return Text; }
    }
}
