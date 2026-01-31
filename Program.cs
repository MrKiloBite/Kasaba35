using System;
using System.Threading;
using Oroboros.Core.Security;
using Oroboros.Core.Services;
using Oroboros.Core.Models;

// --- OROBOROS CLIENT (THE BODY) ---
// --- MAIN LOGIC LOOP ---

// 1. Initialize Safety Kernel (Watchdog)
// This installs a global keyboard hook on a background thread to listen for F12.
Watchdog.InstallHook();

Console.WriteLine("::: OROBOROS CLIENT ONLINE :::");
Console.WriteLine("[SYSTEM] AMD E1 Optimization Mode: ACTIVE");
Console.WriteLine("[SYSTEM] Watchdog: F12 to Kill");
Console.WriteLine("[SYSTEM] Listening for Brain signals...");

// 2. Start Main Loop in STA Thread
// STA is strictly required for Windows Clipboard interaction (The Bridge).
Thread mainThread = new Thread(() =>
{
    while (true)
    {
        try
        {
            // STATE: IDLE -> READ_COMMAND
            // Bridge handles the 2000ms polling interval internally.
            Command? cmd = Bridge.Listen();

            if (cmd != null)
            {
                Console.WriteLine($"[RX] Command: {cmd.Action} | Payload: {cmd.Text}");

                // STATE: EXECUTE
                Hand.Execute(cmd);

                // STATE: VERIFY (The Eye)
                // Capture current visual state to confirm execution
                string visualSnapshot = Eye.CaptureScreen();

                // STATE: REPORT
                // Send feedback to The Brain via Clipboard
                // "VISUAL_HASH" in requirements likely refers to the snapshot data or a hash of it.
                // sending full Base64 (resized) as requested.
                string report = $"STATUS: SUCCESS | VISUAL: {visualSnapshot}";

                Bridge.Report(report);
                Console.WriteLine("[TX] Report Sent.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CRITICAL] Loop Error: {ex.Message}");
        }

        // Low CPU usage when idle (State Machine Heartbeat)
        Thread.Sleep(100);
    }
});

mainThread.SetApartmentState(ApartmentState.STA);
mainThread.Start();
mainThread.Join();
