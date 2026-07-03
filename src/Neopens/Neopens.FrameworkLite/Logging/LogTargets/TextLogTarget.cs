using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Neopens.FrameworkLite.Logging.LogTargets
{
    internal sealed class TextLogTarget : ILogTarget
    {
        /// <summary>
        /// 最小log输入时间间隔
        /// </summary>
        private const int MIN_FLUSH_INTERVAL = 300;

        private const int MIN_CACHE_SIZE = 512;

        private const int MIN_PER_FILE_MAX_SIZE = 64;// _PerFileMaxSize

        private const int WRITE_BUFFER_SIZE = 8192;

        private const int CURRENT_LOG_STREAM_BUFFER = 65536;


        private readonly object _streamLocker = new object();

        private readonly object _bufferLocker = new object();

        /// <summary>
        /// 
        /// </summary>
        private readonly LoggerOptions options;

        /// <summary>
        /// 消息队列
        /// </summary>
        private readonly ConcurrentQueue<LogEvent> _msgQueue = new ConcurrentQueue<LogEvent>();


        private readonly Timer _flushTimer;

        private readonly int _flushInterval = 0;

        private readonly int _perFileMaxSize;

        private readonly byte[] _logBuffer = new byte[WRITE_BUFFER_SIZE];


        /// <summary>
        /// 上次日志落盘时间ms
        /// </summary>
        private long _lastFlushTimestamp = 0;

        private FileStream _currLogStream;

        private bool _disposed = false;

        /// <summary>
        /// 是否正在刷盘 标志 0：未刷盘 1：正在刷盘
        /// </summary>
        private int _isFlushingFlag = 0;

        private int _currentRollIdx = 0;

        public TextLogTarget(LoggerOptions options)
        {
            this.options = options;

            var cacheSize = options.MaxCacheSize < MIN_CACHE_SIZE? MIN_CACHE_SIZE : options.MaxCacheSize;

            _perFileMaxSize = options.PerFileMaxSize < MIN_PER_FILE_MAX_SIZE ? MIN_PER_FILE_MAX_SIZE : options.PerFileMaxSize;

            _flushInterval = options.FlushInterval < MIN_FLUSH_INTERVAL ? MIN_FLUSH_INTERVAL : options.FlushInterval;

            _flushTimer = new Timer((state) =>
            {
                try
                {
                    FlushQueueLogs();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Timer Callback Exception !! {ex.Message}");
                }
               
            }, null, _flushInterval, _flushInterval);

            UpdateLastFlushTimestamp();
        }
        

        public void Write(LogEvent message)
        {
            if (message is null) return;

            _msgQueue.Enqueue(message);
        }

        public void WriteRange(IEnumerable<LogEvent> messages)
        {
            if (messages is null) return;

            foreach (var item in messages)
            {
                if (item is null) continue;
                _msgQueue.Enqueue(item);
            }

            FlushQueueLogs(true);           
        }
       
        /// <summary>
        /// 释放到达最大输入间隔
        /// </summary>
        /// <returns></returns>
        private bool IsFlushIntervalOverflow()
        {
            return (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _lastFlushTimestamp) >= _flushInterval;
        }

        private void UpdateLastFlushTimestamp()
        {
             var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            Interlocked.Exchange(ref _lastFlushTimestamp, timestamp);
        }

        /// <summary>
        /// 获取当前文件流，如果文件大小超过限制则备份当前文件并创建新文件
        /// </summary>
        /// <returns></returns>
        private void UpdateCurrentFileStream()
        {
            string filePath = GetCurrentLogFilePath();

            if (_currLogStream != null)
            {
                bool isSameFile = string.Equals(_currLogStream.Name, filePath);

                if (isSameFile && _currLogStream.Length < _perFileMaxSize) return;

                CloseCurrentFileStream();
            }

            FileInfo fileInfo = GetFileInfo(filePath);

            _currLogStream = new FileStream(fileInfo.FullName,
                                                FileMode.Append,
                                                FileAccess.Write,
                                                FileShare.Read,
                                                CURRENT_LOG_STREAM_BUFFER);

        }

        private FileInfo GetFileInfo(string filePath)
        {
            FileInfo fileInfo = new FileInfo(filePath);

            SplitLog(fileInfo, _perFileMaxSize);

            return fileInfo;
        }


        private void SplitLog(FileInfo fileInfo, int backupSize)
        {
            if (!fileInfo.Exists) return;

            if (fileInfo.Length < backupSize) return;

            var logDirectory = fileInfo.DirectoryName;

            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileInfo.Name);

            var fileExt = fileInfo.Extension;

            var fileName = Path.GetFileName(fileInfo.Name);

            string backupFilePath = Path.Combine(logDirectory, $"{fileNameWithoutExt}.{_currentRollIdx + 1}{fileExt}");

            if (File.Exists(backupFilePath)) 
            {
                int count = Directory.GetFiles(logDirectory, $"{fileNameWithoutExt}.*.{fileExt}")?.Count(x => Path.GetFileNameWithoutExtension(x).StartsWith(fileNameWithoutExt)) ?? 0;

                _currentRollIdx = count + 1;

                backupFilePath = Path.Combine(logDirectory, $"{fileNameWithoutExt}.{_currentRollIdx}{fileExt}");
            }

            try
            {
                fileInfo.MoveTo(backupFilePath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine( $"Split Log Exception {ex.Message} {ex.StackTrace}");
                _currentRollIdx--;
            }
        }

        private void CloseCurrentFileStream()
        {
            if (_currLogStream is null) return;

            _currLogStream.Flush(true);
            _currLogStream.Close();
            _currLogStream = null;
        }

        
        /// <summary>
        /// 获取当前日志存储路径
        /// </summary>
        /// <returns></returns>
        private string GetCurrentLogDirectory()
        {
            string logdirPath = string.Empty;

            try
            {
                logdirPath = string.Format(options.LogDirectory, DateTime.UtcNow.ToLocalTime());
            }
            catch (Exception)
            {
                logdirPath = options.LogDirectory;
            }

            if (!Directory.Exists(logdirPath))
                Directory.CreateDirectory(logdirPath);

            return logdirPath;
        }

        /// <summary>
        /// 获取当前日志文件
        /// </summary>
        /// <returns></returns>
        private string GetCurrentLogFilePath()
        {
            var logDirectory = GetCurrentLogDirectory();
            string fileName = $"{string.Format(options.FileNameFormat, DateTime.UtcNow.ToLocalTime())}{options.FileExtension}";
            return Path.Combine(logDirectory, fileName);
        }


        /// <summary>
        /// 刷入日志队列中的日志到文件
        /// </summary>
        /// <param name="flushSize"></param>
        /// <param name="isFlush">true 不管任何条件 强行刷入</param>
        private void FlushQueueLogs(bool isFlush =false)
        {
            if ( !isFlush && !IsFlushIntervalOverflow()) return;   

            if (Interlocked.CompareExchange(ref _isFlushingFlag, 1, 0) == 1) return;

            try
            {
                WriteLogFromQueue();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Flush Queue Logs Exception !! {ex.Message}");
            }
            finally 
            {
                Interlocked.Exchange(ref _isFlushingFlag, 0);
            } 
        }

        private void WriteLogFromQueue()
        {
            if (_msgQueue.IsEmpty) return;

            try
            {
                lock (_bufferLocker) 
                {
                    long length = DequeueRange2Bytes(_logBuffer);

                    WriteLogBytes(_logBuffer, length);
                }             

                UpdateLastFlushTimestamp();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Write Log From Queue Exception !! {ex.Message}");
            }
        }

        private void WriteLogBytes(byte[] logBytes,long length)
        {
            if (length <= 0) return;
            lock (_streamLocker)
            {
                UpdateCurrentFileStream();

                WriteLogStream(logBytes, 0, (int)length);
            }    
        }

        private void WriteLogStream(byte[] buffer, int startIdx, int length)
        {
            if (_currLogStream is null) return;
            _currLogStream.Write(buffer, 0, (int)length);
            _currLogStream.Flush(true);
        }

        private void FlushAllLogsOnDispose() 
        {
            while (Interlocked.CompareExchange(ref _isFlushingFlag, 1, 0) == 1)
            {
                Thread.Sleep(10);
            }

            try
            {
                WriteLogFromQueue();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Flush Queue Logs Exception !! {ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref _isFlushingFlag, 0);
            }
        }


        private long DequeueRange2Bytes(byte[]  buffer)
        {
            long length = 0;

            using (StreamWriter writer = new StreamWriter(new MemoryStream(buffer), Encoding.UTF8)) 
            {
                writer.BaseStream.SetLength(0);
                writer.BaseStream.Position = 0;
                
                while (_msgQueue.TryDequeue(out LogEvent logMessage))
                {
                    writer.WriteLine(logMessage.ToString());                 
                }
                writer.Flush();
                length = writer.BaseStream.Length;
            }
           
           return length;
        }

        ~TextLogTarget() => Dispose(false);

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public void Dispose(bool isDisposing)
        {
            if (_disposed) return;

            if (isDisposing) 
            {
                DisposeTimer();

                FlushAllLogsOnDispose();

                DisposeFileStream();
            }
            _disposed = true;
        }

        private void DisposeFileStream()
        {
            lock (_streamLocker)
            {
                if (_currLogStream is null) return;            
                _currLogStream.Flush(true);
                _currLogStream.Close();
                _currLogStream = null;
            }           
        }

        private void DisposeTimer()
        {
            try
            {
                _flushTimer.Change(Timeout.Infinite, Timeout.Infinite);

                _flushTimer.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DisposeTimer Error: {ex}");
            }
        }
    }
}
