using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging.Abstractions
{
    internal enum LogLevel
    {
        DEBUG = 1 << 0,
        INFO = 1 << 1,
        WARN = 1 << 2,
        ERROR = 1 << 3,
    }
}
