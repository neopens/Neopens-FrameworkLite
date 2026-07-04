using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Neopens.FrameworkLite.Logging.LogTargets
{
    internal class DebugLogTarget : ILogTarget
    {
        private object _lock = new object();

        private readonly StringBuilder stringBuilder = new StringBuilder();

        public void Write(LogEvent message)
        {
            Debug.WriteLine(message.ToString());
        }

        public void WriteRange(IEnumerable<LogEvent> messages)
        {
            if (messages is null || messages.Count() <= 0) return;

            lock (_lock) 
            {
                stringBuilder.Clear();

                foreach (var item in messages)
                {
                    stringBuilder.AppendLine(item.ToString());    
                }
                Debug.Write(stringBuilder.ToString());
            }
        }

        public void Dispose()
        {
            stringBuilder.Clear();
        }

    }
}
