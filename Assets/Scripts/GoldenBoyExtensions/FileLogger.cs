using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GoldenBoy.FileLogger
{
    public static class FileLogger
    {
        public static event Action<string> LastLog;
        private static string m_logPath;
        private static CancellationTokenSource m_cts;
        private static readonly ConcurrentQueue<string> m_logQueue = new ConcurrentQueue<string>();
        private static bool _isInitialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (!Application.isPlaying) return;

            m_logPath = Path.Combine(Application.persistentDataPath, "game_logs.html");
            File.WriteAllText(m_logPath, "=== Game Log Started ===\n");
            m_cts = new CancellationTokenSource();
            RunLogger(m_cts.Token).Forget();

            _isInitialized = true;

            Application.quitting += Dispose;
        }

        private static async UniTaskVoid RunLogger(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await UniTask.Delay(1000, cancellationToken: token);

                if (m_logQueue.TryDequeue(out string log))
                {
                    try
                    {
                        await File.AppendAllTextAsync(m_logPath, log, token);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"FileLogger error: {e}");
                    }
                }
            }
        }

        private static string LogToHtmlCode(string message, LogType logType)
        {
            string color = GetColorStrByType(logType);
            return $"<p style='color:{color}'>[{DateTime.Now}] {logType.ToString()}: {message}</p>\n";
        }

        private static string GetColorStrByType(LogType logType)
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

        public static void Log(string message, GameObject gameObject = null)
        {
            if (gameObject)
                Debug.Log(message, gameObject);
            else
                Debug.Log(message);

            ShowText(message, Color.white);

            if (_isInitialized)
            {
                string htmlCode = LogToHtmlCode(message, LogType.Log);
                m_logQueue.Enqueue(htmlCode);
            }
        }

        public static void LogWarning(string warning, GameObject gameObject = null)
        {
            if (gameObject)
                Debug.LogWarning(warning, gameObject);
            else
                Debug.LogWarning(warning);

            ShowText(warning, Color.yellow);

            if (_isInitialized)
            {
                string htmlCode = LogToHtmlCode(warning, LogType.Warning);
                m_logQueue.Enqueue(htmlCode);
            }
        }

        public static void LogError(string error, GameObject gameObject = null)
        {
            if (gameObject)
                Debug.LogError(error, gameObject);
            else
                Debug.LogError(error);

            ShowText(error, Color.red);

            if (_isInitialized)
            {
                string htmlCode = LogToHtmlCode(error, LogType.Error);
                m_logQueue.Enqueue(htmlCode);
            }
        }

        public static async UniTask Flush()
        {
            if (!_isInitialized) return;

            while (m_logQueue.TryDequeue(out var log))
            {
                try
                {
                    await File.AppendAllTextAsync(m_logPath, log);
                }
                catch (Exception e)
                {
                    Debug.LogError($"FileLogger flush error: {e}");
                }
            }
        }

        public static void Dispose()
        {
            if (!_isInitialized) return;

            m_cts?.Cancel();
            m_cts?.Dispose();
            Flush().Forget();
            _isInitialized = false;
        }

        private static void ShowText(string text, Color color)
        {
            if (LastLog == null)
                return;

            string hex = UnityEngine.ColorUtility.ToHtmlStringRGBA(color);
            LastLog.Invoke($"<color=#{hex}>{text}</color>");
        }
    }
}