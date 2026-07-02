using Neopens.FrameworkLite.Logging.LogEnrichers;
using Neopens.FrameworkLite.Logging.LogTargets;
using System;
using System.Collections.Generic;
using System.Text;

namespace Neopens.FrameworkLite.Logging
{
    internal class Logger : ILogger, IDisposable
    {
        private readonly LoggerEngine _engine;

        private readonly LogLevel _minLogLevel;

        public Logger(LoggerEngine engine) 
        {
            _engine = engine;

            _minLogLevel = _engine.MinLogLevel;
        }

        public void Debug(string message) => _engine.Debug(message);
        public void Debug(string format, params object[] args) => _engine.Debug(format, args);
        public void Info(string message) => _engine.Info(message);
        public void Info(string format, params object[] args) => _engine.Info(format, args);
        public void Warn(string message) => _engine.Warn(message);
        public void Warn(string message, Exception ex) => _engine.Warn(message,ex);
        public void Warn(string format, params object[] args) => _engine.Warn(format, args);
        public void Warn(string format, Exception ex, params object[] args) => _engine.Warn(format, ex, args);
        public void Error(string message) => _engine.Error(message);  
        public void Error(string message, Exception ex) => _engine.Error(message,ex);
        public void Error(string format, params object[] args) => _engine.Error(format, args);
        public void Error(string format, Exception ex, params object[] args) => _engine.Error(format, ex, args);


        public void Dispose()
        {
            _engine.Dispose();
        }
    }

    internal class Logger<T> : Logger, ILogger<T>
    {
        private readonly string typeName;

        public Logger(LoggerEngine engine):base(engine)
        {
            typeName = typeof(T).Name;

            engine.AddEnricher(new TypeNameEnricher(typeName));
        }             
    }
}
