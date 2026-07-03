using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging
{
   internal class LogEvent
    {
        public int Id { get; set; }

        public int ThreadId { get; set; }

        public LogLevel Level { get; set; }

        public Exception Exception { get; set; }
        public DateTime Timestamp { get; }

        public Dictionary<string,object> Properties { get; set; }

        public string MessageTemplate { get; set; }

        public string FormattedMessage { get; set; }

        public LogEvent()
        {
            Id = GetHashCode();

            Timestamp = DateTime.UtcNow;

            Properties = new Dictionary<string,object>();
        }

        public override string ToString()
        {
            return $"[{Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff")}] [{ThreadId}] [{Id}] {Level} {FormattedMessage}";
        }
    }
}
