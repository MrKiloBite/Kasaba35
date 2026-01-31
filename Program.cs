using System;
using System.Drawing;
using System.Threading;
using Oroboros.Core.Security;
using Oroboros.Core.Services;
using Oroboros.Core.Models;

// --- OROBOROS CLIENT (THE BODY) ---
// --- MAIN LOGIC LOOP ---

// 0. Configuration
string? apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("[CRITICAL] GEMINI_API_KEY not set in Environment Variables.");
    Console.WriteLine("[CRITICAL] Vision capabilities will be disabled.");
}

// 1. Initialize Safety Kernel (Watchdog)
Watchdog.InstallHook();

Console.WriteLine("::: OROBOROS CLIENT ONLINE (v2.0) :::");
Console.WriteLine("[SYSTEM] AMD E1 Optimization Mode: ACTIVE");
Console.WriteLine("[SYSTEM] Watchdog: F12 to Kill");

// 2. Bootloader Sequence
Bootloader.Init();

Console.WriteLine("[SYSTEM] Listening for Brain signals...");

// 3. Start Main Loop in STA Thread
Thread mainThread = new Thread(() =>
{
    while (true)
    {
        try
        {
            // STATE: IDLE -> READ_COMMAND
            Command? cmd = Bridge.Listen();

            if (cmd != null)
            {
                Console.WriteLine($"[RX] Command: {cmd.Action}");

                // STATE: RESOLVE TARGET (Cortex)
                if (!string.IsNullOrEmpty(cmd.Target) && !string.IsNullOrEmpty(apiKey))
                {
                    Console.WriteLine($"[CORTEX] Searching for target: {cmd.Target}...");

                    // Capture Screen
                    string b64 = Eye.CaptureScreen();

                    // Ask Gemini
                    // Blocking call .Result is acceptable here as we are in a linear state machine loop
                    Point? coords = Cortex.Resolve(b64, cmd.Target, apiKey).Result;

                    if (coords.HasValue)
                    {
                        Console.WriteLine($"[CORTEX] Target found at ({coords.Value.X}, {coords.Value.Y})");
                        cmd.X = coords.Value.X;
                        cmd.Y = coords.Value.Y;

                        // Execute
                        Hand.Execute(cmd);

                        // Report Success
                        Bridge.Report("STATUS: SUCCESS | TARGET_ACQUIRED");
                    }
                    else
                    {
                        Console.WriteLine("[FAIL] Target not seen.");
                        Bridge.Report("STATUS: FAIL | TARGET_MISSING");
                    }
                }
                else
                {
                    // Blind Mode / Direct Coordinates
                    Hand.Execute(cmd);

                    // Verify & Report
                    string visualSnapshot = Eye.CaptureScreen();
                    Bridge.Report($"STATUS: SUCCESS | VISUAL: {visualSnapshot}");
                }

                Console.WriteLine("[TX] Report Sent.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CRITICAL] Loop Error: {ex.Message}");
        }

        // Low CPU usage when idle
        Thread.Sleep(100);
    }
});

mainThread.SetApartmentState(ApartmentState.STA);
mainThread.Start();
mainThread.Join();
