using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Oroboros.Core.Native;

namespace Oroboros.Core.Security
{
    public static class Watchdog
    {
        private static Win32.LowLevelKeyboardProc _proc = HookCallback;
        private static IntPtr _hookID = IntPtr.Zero;

        public static void InstallHook()
        {
            // Run on a separate background thread as requested
            Thread watchdogThread = new Thread(() =>
            {
                try
                {
                    _hookID = SetHook(_proc);

                    // WH_KEYBOARD_LL requires a message pump
                    Application.Run();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[WATCHDOG] Failed to install hook: {ex.Message}");
                }
                finally
                {
                    if (_hookID != IntPtr.Zero)
                    {
                        Win32.UnhookWindowsHookEx(_hookID);
                    }
                }
            });

            watchdogThread.IsBackground = true;
            watchdogThread.Start();
        }

        private static IntPtr SetHook(Win32.LowLevelKeyboardProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule? curModule = curProcess.MainModule)
            {
                if (curModule == null) throw new InvalidOperationException("Process MainModule is null");

                return Win32.SetWindowsHookEx(Win32.WH_KEYBOARD_LL, proc,
                    Win32.GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)Win32.WM_KEYDOWN)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                if (vkCode == 0x7B) // F12
                {
                    // KILL SWITCH TRIGGERED
                    Environment.Exit(0);
                }
            }
            return Win32.CallNextHookEx(_hookID, nCode, wParam, lParam);
        }
    }
}
