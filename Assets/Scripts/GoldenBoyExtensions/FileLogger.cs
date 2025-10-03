using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GoldenBoy.FileLogger
{
    public class FileLogger : IDisposable
    {
        private readonly string m_logPath;
        private CancellationTokenSource m_cts;
        private readonly ConcurrentQueue<string> m_logQueue = new ConcurrentQueue<string>();

        public FileLogger()
        {
            m_logPath = Path.Combine(Application.persistentDataPath, "game_logs.html");
            File.WriteAllText(m_logPath, "=== Game Log Started ===\n");
            m_cts = new CancellationTokenSource();
            RunLogger(m_cts.Token).Forget();
        }

        private async UniTaskVoid RunLogger(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await UniTask.Delay(1000, cancellationToken: token);

                if (m_logQueue.TryDequeue(out string log))
                {
                    await File.AppendAllTextAsync(m_logPath, log, token);
                }
            }
        }
        
        private string LogToHtmlCode(string message, LogType logType)
        {
            string color = GetColorStrByType(logType);
            return $"<p style='color:{color}'>[{DateTime.Now}] {logType.ToString()}: {message}</p>\n";
        }

        private string GetColorStrByType(LogType logType)
        {
            switch (logType)
            {
                case LogType.Warning:
                    return "orange";
                case LogType.Error:
                    return "red";
                default:
                    return "black";
            }
        }

        public void Log(string message)
        {
            Debug.Log(message);
            string htmlCode = LogToHtmlCode(message, LogType.Log);
            m_logQueue.Enqueue(htmlCode);
        }

        public void LogWarning(string warning)
        {
            Debug.LogWarning(warning);
            string htmlCode = LogToHtmlCode(warning, LogType.Warning);
            m_logQueue.Enqueue(htmlCode);
        }

        public void LogError(string error)
        {
            Debug.LogError(error);
            string htmlCode = LogToHtmlCode(error, LogType.Error);
            m_logQueue.Enqueue(htmlCode);
        }
        
        public async UniTask Flush()
        {
            while (m_logQueue.TryDequeue(out var log))
            {
                await File.AppendAllTextAsync(m_logPath, log);
            }
        }
        
        public void Dispose()
        {
            m_cts.Cancel();
            m_cts.Dispose();
            Flush().Forget();
        }
    }
}
