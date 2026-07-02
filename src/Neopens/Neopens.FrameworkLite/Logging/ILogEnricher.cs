using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging
{
    internal interface ILogEnricher
    {
        void Enrich(LogEvent message);
    }
}
