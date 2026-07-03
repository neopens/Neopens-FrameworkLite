using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging.Abstractions
{
    internal  interface ILogEnricher
    {
        void Enrich(LogEvent message);
    }
}
