using Neopens.FrameworkLite.Logging.Abstractions;
using Neopens.FrameworkLite.Logging.LogTargets;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Neopens.FrameworkLite.Logging
{
    internal class LoggerEngine: ILogger,IDisposable
    {
        private readonly ConcurrentDictionary<string,ILogEnricher> _enrichers = new ConcurrentDictionary<string,ILogEnricher>();

        private readonly LogAsyncQueue _asyncQueue;

        public  LogLevel MinLogLevel { get; private set; }

        public LoggerEngine(LoggerOptions options)
        {
            var targets = new List<ILogTarget>();

            if (IsConsoleWindow())
            {
                targets.Add(new ConsoleLogTarget());
            }
            else 
            {
                targets.Add(new DebugLogTarget());
            }

            if (options.LogIsEnable) 
            {
                targets.Add(new TextLogTarget(options));
            }

            _asyncQueue = new LogAsyncQueue(targets, options.FlushInterval);

            MinLogLevel = LogLevel.DEBUG;

            var levels = options.GetLevels();

            foreach (var level in levels)
            {
                MinLogLevel |= level;
            }
        }

        private static bool IsConsoleWindow() 
        {
            try
            {
               var height = Console.WindowHeight;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void Dispose()
        {
            _asyncQueue.Dispose();
            _enrichers.Clear();
        }

        internal void AddEnricher(ILogEnricher enricher) 
        {
            if (enricher is null) return;

            _enrichers.TryAdd(enricher.GetType().FullName, enricher);
        }
   
        internal void WriteLog(LogLevel level,string template,object[] args,Exception exception)
        {
            if ((MinLogLevel & level) != level) return;

           var logEvent = BuildLogEvent(level, template, args, exception);          

            _asyncQueue.Enqueue(logEvent);
        }

        private LogEvent BuildLogEvent(LogLevel level, string template, object[] args, Exception exception) 
        {
            var logEvent = new LogEvent
            {
                Level = level,
                MessageTemplate = template,
                Exception = exception
            };

            foreach (var enricher in _enrichers)
            {
                try
                {
                    enricher.Value.Enrich(logEvent);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.Write($"{enricher.GetType().Name} Exception !! {ex.Message}");
                }
            }

            logEvent.FormattedMessage = TemplateParser.ParseAndFill(template, args ?? Array.Empty<object>(), logEvent.Properties);            

            return logEvent;
        }


        public void Debug(string message) => WriteLog(LogLevel.DEBUG, message, null, null);   
        public void Debug(string format, params object[] args) => WriteLog(LogLevel.DEBUG, format, args, null);

        public void Info(string message) => WriteLog(LogLevel.INFO, message, null, null);
        public void Info(string format, params object[] args) => WriteLog(LogLevel.INFO, format, args, null);      

        public void Warn(string message) => WriteLog(LogLevel.WARN, message, null, null);
        public void Warn(string message, Exception ex) => WriteLog(LogLevel.WARN, message, null, ex);      

        public void Warn(string format, Exception ex, params object[] args) => WriteLog(LogLevel.WARN, format, args, ex);
        public void Warn(string format, params object[] args) => WriteLog(LogLevel.WARN, format, args, null);
      
        public void Error(string message) => WriteLog(LogLevel.ERROR, message, null, null);     
        public void Error(string format, params object[] args) => WriteLog(LogLevel.ERROR, format, args, null);
        public void Error(string message, Exception ex) => WriteLog(LogLevel.ERROR, message, null, ex);   
        public void Error(string format, Exception ex, params object[] args) => WriteLog(LogLevel.ERROR, format, args, ex);

    }
}
