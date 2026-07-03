using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Neopens.FrameworkLite.Logging.LogTargets
{
    internal class ConsoleLogTarget : ILogTarget
    {
        public void Write(LogEvent message)
        {
            WriteLine(message.Level,message.ToString());
        }

        public void WriteRange(IEnumerable<LogEvent> messages)
        {
            foreach (var message in messages) 
            {
                Write(message);
            }
        }

        public void Dispose()
        {
            Console.ResetColor();
        }

        public static void WriteLine(LogLevel level, string message)
        {
            SetConsoleColor(level);

            Console.WriteLine(message);

            Console.ResetColor();
        }

        

        private static void SetConsoleColor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.WARN:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    break;
                case LogLevel.ERROR:
                    Console.ForegroundColor = ConsoleColor.Red;
                    break;
                case LogLevel.DEBUG:
                case LogLevel.INFO:
                default:
                    Console.ForegroundColor = ConsoleColor.White;
                    break;
            }
        }

       
    }
}
