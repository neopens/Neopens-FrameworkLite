using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging
{
    internal interface ILogTarget:IDisposable
    {
        void Write(LogEvent message);

        void WriteRange(IEnumerable<LogEvent> messages);
    }
}
