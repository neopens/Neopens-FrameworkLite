using Neopens.FrameworkLite.Logging.Abstractions;
using Neopens.FrameworkLite.Logging.LogEnrichers;
using System.Reflection;

namespace Neopens.FrameworkLite.Logging
{
    public static class LoggerFactory
    {
        public static ILogger Default { get; set; } = GetDefaultLogger();

        public static ILogger<T> CreateLogger<T>(LoggerOptions options) 
        {
            var engine = new LoggerEngine(GetDefaultOptions());

            engine.AddEnricher(new TypeNameEnricher(typeof(T).Name));

            return new Logger<T>(engine);
        }


        private static ILogger GetDefaultLogger() => new Logger(GetDefaultEngine());

        private static LoggerEngine GetDefaultEngine() 
        {
           var engine = new LoggerEngine(GetDefaultOptions());

            engine.AddEnricher(new TypeNameEnricher(string.Empty));

            return engine;
        }

        private static LoggerOptions GetDefaultOptions() 
        {
            var entryAssemblyPath = Assembly.GetEntryAssembly()?.Location ?? string.Empty;

            if (string.IsNullOrEmpty(entryAssemblyPath))
            {
               return new LoggerOptions()
                {
                    LogIsEnable = false,
                    SaveLog2File = false,
                    LevelRules = "WARN | ERROR"
                };
            }
            string xmlFilePath = $"{entryAssemblyPath}.config";

            return LoggerOptions.ReadOptionsFromXml(xmlFilePath);
        }

    }
}
