using System;
using System.Threading;
using System.Collections.Generic;
using Oroboros.Core.Models;
using Oroboros.Core.Native;

namespace Oroboros.Core.Services
{
    public static class Hand
    {
        public static void Execute(Command cmd)
        {
            try
            {
                // Safety delay to prevent CPU flooding
                Thread.Sleep(10);

                switch (cmd.Action.ToUpperInvariant())
                {
                    case "CLICK":
                        Win32.SetCursorPos(cmd.X, cmd.Y);
                        Thread.Sleep(50); // Stabilization
                        Click();
                        break;

                    case "RIGHT_CLICK":
                        Win32.SetCursorPos(cmd.X, cmd.Y);
                        Thread.Sleep(50);
                        RightClick();
                        break;

                    case "DOUBLE_CLICK":
                        Win32.SetCursorPos(cmd.X, cmd.Y);
                        Thread.Sleep(50);
                        Click();
                        Thread.Sleep(100);
                        Click();
                        break;

                    case "TYPE":
                        if (!string.IsNullOrEmpty(cmd.Text))
                        {
                            foreach (char c in cmd.Text)
                            {
                                SendChar(c);
                                Thread.Sleep(15); // Human-like typing
                            }
                        }
                        break;

                    case "KEY_COMBO":
                        if (!string.IsNullOrEmpty(cmd.Text))
                        {
                            SendCombo(cmd.Text);
                        }
                        break;

                    case "WAIT":
                        if (cmd.Duration > 0) Thread.Sleep(cmd.Duration);
                        break;

                    case "MOVE":
                        Win32.SetCursorPos(cmd.X, cmd.Y);
                        break;
                }
            }
            catch (Exception ex)
            {
                // In production, log to file or console
                Console.WriteLine($"[HAND] Error: {ex.Message}");
            }
        }

        private static void Click()
        {
            Win32.mouse_event(Win32.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
            Win32.mouse_event(Win32.MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
        }

        private static void RightClick()
        {
             Win32.mouse_event(Win32.MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
             Win32.mouse_event(Win32.MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
        }

        private static void SendChar(char c)
        {
            short vkKeyScan = Win32.VkKeyScan(c);
            byte virtualKeyCode = (byte)(vkKeyScan & 0xff);
            byte shiftState = (byte)((vkKeyScan >> 8) & 0xff);

            bool shift = (shiftState & 1) != 0;
            bool ctrl = (shiftState & 2) != 0;
            bool alt = (shiftState & 4) != 0;

            if (shift) KeyDown(0x10); // VK_SHIFT
            if (ctrl) KeyDown(0x11); // VK_CONTROL
            if (alt) KeyDown(0x12); // VK_MENU

            TapKey(virtualKeyCode);

            if (alt) KeyUp(0x12);
            if (ctrl) KeyUp(0x11);
            if (shift) KeyUp(0x10);
        }

        private static void SendCombo(string combo)
        {
            string[] keys = combo.Split('+');
            List<byte> pressed = new List<byte>();

            foreach (string k in keys)
            {
                byte vk = ParseKey(k.Trim());
                if (vk != 0)
                {
                    KeyDown(vk);
                    pressed.Add(vk);
                    Thread.Sleep(20);
                }
            }

            // Reverse release
            pressed.Reverse();
            foreach (byte vk in pressed)
            {
                KeyUp(vk);
                Thread.Sleep(20);
            }
        }

        private static void KeyDown(byte vk)
        {
            Win32.keybd_event(vk, 0, 0, 0);
        }

        private static void KeyUp(byte vk)
        {
            Win32.keybd_event(vk, 0, 0x0002 /* KEYEVENTF_KEYUP */, 0);
        }

        private static void TapKey(byte vk)
        {
            KeyDown(vk);
            KeyUp(vk);
        }

        private static byte ParseKey(string keyName)
        {
            string u = keyName.ToUpperInvariant();
            switch (u)
            {
                case "CTRL": case "CONTROL": return 0x11;
                case "ALT": return 0x12;
                case "SHIFT": return 0x10;
                case "WIN": case "LWIN": return 0x5B;
                case "TAB": return 0x09;
                case "ENTER": case "RETURN": return 0x0D;
                case "ESC": case "ESCAPE": return 0x1B;
                case "SPACE": return 0x20;
                case "BACKSPACE": case "BS": return 0x08;
                case "DEL": case "DELETE": return 0x2E;
                case "UP": return 0x26;
                case "DOWN": return 0x28;
                case "LEFT": return 0x25;
                case "RIGHT": return 0x27;
                case "F1": return 0x70;
                case "F2": return 0x71;
                case "F3": return 0x72;
                case "F4": return 0x73;
                case "F5": return 0x74;
                case "F6": return 0x75;
                case "F7": return 0x76;
                case "F8": return 0x77;
                case "F9": return 0x78;
                case "F10": return 0x79;
                case "F11": return 0x7A;
                case "F12": return 0x7B;
                default:
                    // Single char
                    if (u.Length == 1)
                    {
                        return (byte)(Win32.VkKeyScan(u[0]) & 0xff);
                    }
                    return 0;
            }
        }
    }
}
