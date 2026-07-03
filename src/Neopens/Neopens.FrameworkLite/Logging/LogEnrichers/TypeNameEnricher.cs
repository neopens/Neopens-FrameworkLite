using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Neopens.FrameworkLite.Logging.LogEnrichers
{
    internal class TypeNameEnricher : ILogEnricher
    {
        private readonly string typeName;

        public TypeNameEnricher(string typeName)
        {
            this.typeName = typeName;
        }

        public void Enrich(LogEvent message)
        {
            if (message is null) return;

            message.Properties["TypeName"] = typeName;

            message.ThreadId = Thread.CurrentThread.ManagedThreadId;

            message.Properties["ThreadId"] = Thread.CurrentThread.ManagedThreadId;
        }
    }
}
