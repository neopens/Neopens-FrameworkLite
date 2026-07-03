using Neopens.FrameworkLite.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Neopens.FrameworkLite.Logging
{
    internal class LogAsyncQueue:IDisposable
    {
        private const int DefaultLoopInterval = 10;

        private const int DefaultExceptionDelay = 1000;

        private const int DefaultMinFlushInterval = 100;

        private const int DefaultMaxFlushInterval = 10000;

        private const int DefaultMaxLogSize = 1024;

        private const int DefaultBatchFlushCount = 100;

        private const int MaxDropFailThreshold = 100;

        private const int DropYieldStep = 10;

        private const int DisposeWaitSeconds = 5;


        private readonly object _flushLock = new object();

        private readonly object _enqueueLock = new object();

        private readonly List<ILogTarget> _logTargets;

        private readonly ConcurrentQueue<LogEvent> _msgQueue = new ConcurrentQueue<LogEvent>();

        private readonly CancellationTokenSource _tokenSource = new CancellationTokenSource();

        private Task _consumeTask;

        private int _queueMaxSize;

        private int _logBatchCount;

        private long _lastConsumeTimestamp;

        private int _flushIntervalMs;

        private bool _isDisposed = false;

        private long _droppedCount;

        /// <summary>
        /// 丢弃日志总数
        /// </summary>
        public long DroppedCount => Interlocked.Read(ref _droppedCount);


        /// <summary>
        /// 
        /// </summary>
        /// <param name="logTargets"></param>
        /// <param name="flushIntervalMs">flush log interval （ms） defaultValue = 1000ms</param>
        /// <param name="logMaxSize">max log buffer size default = 1024</param>
        /// <param name="logBatchCount">flush log per-loop items count default = 100</param>
        public LogAsyncQueue(IEnumerable<ILogTarget> logTargets,
                            int flushIntervalMs = DefaultMinFlushInterval, 
                            int logMaxSize = DefaultMaxLogSize,
                            int logBatchCount= DefaultBatchFlushCount)
        {
            _logTargets = logTargets is null? new List<ILogTarget>(): new List<ILogTarget>(logTargets);

            var flushInterval = Math.Min(flushIntervalMs, DefaultMaxFlushInterval);

            _flushIntervalMs = flushInterval < DefaultMinFlushInterval? DefaultMinFlushInterval: flushInterval;

            _queueMaxSize = logMaxSize<=0? DefaultMaxLogSize: logMaxSize;

            _logBatchCount = logBatchCount <= 0 ? DefaultBatchFlushCount: logBatchCount;

            _consumeTask = Task.Factory.StartNew(ConsumeMessage, _tokenSource.Token, TaskCreationOptions.LongRunning,TaskScheduler.Default);

            _lastConsumeTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private async Task ConsumeMessage()
        {
            while (!_tokenSource.IsCancellationRequested) 
            {
                int delayMs = DefaultLoopInterval;

                try
                {
                    delayMs = !_msgQueue.IsEmpty ? DefaultLoopInterval : Math.Min(_flushIntervalMs / 2, 50);

                    if (!_msgQueue.IsEmpty && (IsQueueReachMaxCapacity() || IsFlushIntervalOverflow()))
                    {
                        Flush(_logBatchCount);
                    }
                }
                catch (OperationCanceledException) 
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"ConsumeMessage error: {ex}");

                    delayMs = DefaultExceptionDelay;
                }
                finally
                {
                    await Task.Delay(delayMs, _tokenSource.Token);
                }
            }

            FlushAll();
        }

        private void WriteMessages(List<LogEvent> messages)
        {
            if (messages is null || messages.Count <= 0 || _logTargets.Count <= 0) return;

            foreach (var logTarget in _logTargets) 
            {
                try
                {
                    logTarget.WriteRange(messages);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{logTarget.GetType().Name} Write Log Exceptions ! {ex.Message}");
                }
            }
        }

        private List<LogEvent> DequeueMessages(int size)
        {
            if(size<= 0) return new List<LogEvent>();

            List<LogEvent> messages = new List<LogEvent>(size);

            int dequeueCount = Math.Min(size, _queueMaxSize);

            while (_msgQueue.TryDequeue(out var msg) && messages.Count < dequeueCount) 
            {
                messages.Add(msg);
            }

            return messages;
        }

        public void Enqueue(LogEvent message)
        {
            if(_isDisposed || message is null) return;

            EnqueueWithAutoDropOverflow(message);
        }


        private void EnqueueWithAutoDropOverflow(LogEvent message) 
        {
            if(message is null) return;

            int dropFailedCount = 0;

            while (IsQueueReachMaxCapacity() && dropFailedCount < MaxDropFailThreshold)
            {
                if (!_msgQueue.TryDequeue(out var _))
                {
                    dropFailedCount++;
                }
                else 
                {
                    if (Interlocked.Increment(ref _droppedCount) % DropYieldStep == 0)
                    {
                        Thread.Yield();
                    }
                }
            }
            if (!IsQueueReachMaxCapacity())
            {
                _msgQueue.Enqueue(message);
            }
            else 
            {
                Interlocked.Increment(ref _droppedCount);
            }               
        }        

        public void EnqueueRange(IEnumerable<LogEvent> messages) 
        {
            if(_isDisposed || messages is null ) return;

            lock (_enqueueLock) 
            {
                foreach (var msg in messages)
                {
                    EnqueueWithAutoDropOverflow(msg);
                }
            }         
        }

        public  void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    
        private void Dispose(bool isDisposing)
        {
            if (_isDisposed) return;

            if (isDisposing)
            {
                DisposeConsumeTask();

                // 最后刷新剩余消息
                FlushAll();

                DisposeLogTargets();       

            }
            _isDisposed = true;
        }
       
        /// <summary>
        /// 日志队列达到最大容量
        /// </summary>
        /// <returns></returns>
        private bool IsQueueReachMaxCapacity() => _msgQueue.Count >= _queueMaxSize;

        /// <summary>
        /// 释放到达最大输入间隔
        /// </summary>
        /// <returns></returns>
        private bool IsFlushIntervalOverflow()
        {
            return (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _lastConsumeTimestamp) >= _flushIntervalMs;
        }

        private void Flush(int flushCount)
        {
            if (flushCount <= 0) return;

            lock (_flushLock)
            {
                var messages = DequeueMessages(flushCount);

                WriteMessages(messages);

                _lastConsumeTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }

        private void FlushAll() => Flush(_msgQueue.Count);
   
        private void DisposeConsumeTask() 
        {
            _tokenSource.Cancel();

            // 等待消费任务完成
            try
            {
                _consumeTask.Wait(TimeSpan.FromSeconds(DisposeWaitSeconds));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Dispose ConsumeTask Exception!! ({ex.Message})");
            }
            finally 
            {
                _tokenSource.Dispose();
            }
        }

        private void DisposeLogTargets()
        {
            if (_logTargets.Count <= 0) return;

            foreach (var target in _logTargets)
            {
                try
                {
                    target.Dispose();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{target.GetType().Name} Dispose Exception!! ({ex.Message})");
                }                
            }

            _logTargets.Clear();
        }
    }
}
