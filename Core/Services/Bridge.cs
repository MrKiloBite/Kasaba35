using System;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using Oroboros.Core.Models;

namespace Oroboros.Core.Services
{
    public static class Bridge
    {
        private const string SIG_HEADER = "::: CORE_SIG_99 :::";
        private static DateTime _lastPoll = DateTime.MinValue;

        public static Command? Listen()
        {
            // Throttle polling to every 2000ms
            if ((DateTime.Now - _lastPoll).TotalMilliseconds < 2000)
            {
                return null;
            }
            _lastPoll = DateTime.Now;

            string? clipboardText = GetClipboardTextWithRetry();

            if (!string.IsNullOrEmpty(clipboardText) && clipboardText.StartsWith(SIG_HEADER))
            {
                try
                {
                    string json = clipboardText.Substring(SIG_HEADER.Length).Trim();

                    // Clear clipboard to avoid re-execution loop
                    SetClipboardTextWithRetry(string.Empty);

                    return JsonSerializer.Deserialize<Command>(json);
                }
                catch
                {
                    // JSON Parse error or other issue
                    return null;
                }
            }

            return null;
        }

        public static void Report(string message)
        {
            SetClipboardTextWithRetry(message);
        }

        private static string? GetClipboardTextWithRetry()
        {
            // Retry policy for clipboard locking issues
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        return Clipboard.GetText();
                    }
                    return null;
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    // Clipboard locked by another process
                    Thread.Sleep(50);
                }
                catch (Exception)
                {
                    // Other errors
                    Thread.Sleep(50);
                }
            }
            return null;
        }

        private static void SetClipboardTextWithRetry(string text)
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    if (string.IsNullOrEmpty(text))
                    {
                        Clipboard.Clear();
                    }
                    else
                    {
                        Clipboard.SetText(text);
                    }
                    return;
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    Thread.Sleep(50);
                }
                catch (Exception)
                {
                    Thread.Sleep(50);
                }
            }
        }
    }
}
