using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Oroboros.Core.Native;

namespace Oroboros.Core.Services
{
    public static class Bootloader
    {
        public static void Init()
        {
            Console.WriteLine("[BOOTLOADER] Checking Environment...");

            // 1. Check if Supermium is running
            bool isRunning = false;
            foreach (Process p in Process.GetProcesses())
            {
                if (p.ProcessName.ToLower().Contains("supermium") || p.ProcessName.ToLower().Contains("chrome"))
                {
                    isRunning = true;
                    break;
                }
            }

            if (!isRunning)
            {
                Console.WriteLine("[BOOTLOADER] Starting Supermium...");
                try
                {
                    // Assumes supermium is in PATH or known location.
                    // Since specific path wasn't provided, we'll try a common one or just "chrome" as fallback/placeholder logic if actual binary name differs.
                    // Ideally we should look for it. For now, we attempt to launch it.
                    // The instruction said: Process.Start("path_to_supermium", ...)
                    // I will assume "chrome" alias or a relative path.
                    // Given the constraints, I will try to find it or just assume it is in the execution folder or PATH.

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "supermium", // Assuming it's in PATH
                        Arguments = "--new-window https://gemini.google.com/app",
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BOOTLOADER] Failed to start browser: {ex.Message}");
                    Console.WriteLine("[BOOTLOADER] Attempting fallback 'chrome'...");
                    try
                    {
                        Process.Start("chrome", "--new-window https://gemini.google.com/app");
                    }
                    catch { /* Ignore */ }
                }

                // Wait for browser to open
                Thread.Sleep(5000);
            }

            // 2. Window Management
            Console.WriteLine("[BOOTLOADER] Aligning Windows...");

            // Try to find the window.
            IntPtr hWnd = Win32.FindWindow(null, "Gemini - Google Chrome");
            if (hWnd == IntPtr.Zero) hWnd = Win32.FindWindow(null, "Gemini - Supermium");

            // If strictly looking for just the browser process, getting MainWindowHandle is safer if we just launched it,
            // but since we might attach to existing one, FindWindow is better if we know the title.
            // Let's try to find ANY chrome/supermium window if specific title fails.

            if (hWnd == IntPtr.Zero)
            {
                // Fallback: iterate processes
                foreach (Process p in Process.GetProcesses())
                {
                    if ((p.ProcessName.ToLower().Contains("supermium") || p.ProcessName.ToLower().Contains("chrome")) && p.MainWindowHandle != IntPtr.Zero)
                    {
                        hWnd = p.MainWindowHandle;
                        break;
                    }
                }
            }

            if (hWnd != IntPtr.Zero)
            {
                // Move to Left Half (0, 0, 960, 1080)
                Win32.MoveWindow(hWnd, 0, 0, 960, 1080, true);
                Win32.SetForegroundWindow(hWnd);
                Console.WriteLine("[BOOTLOADER] Window Aligned.");
            }
            else
            {
                Console.WriteLine("[BOOTLOADER] Warning: Browser window not found.");
            }
        }
    }
}
