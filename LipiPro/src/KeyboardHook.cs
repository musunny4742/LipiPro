using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BanglaKeyboard
{
    internal sealed class LowLevelKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYUP = 0x0105;
        private const uint LLKHF_INJECTED = 0x00000010;

        public delegate bool KeyEventHandler(Keys key, bool shift, bool ctrl, bool alt);
        public event KeyEventHandler OnKeyDownIntercept;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private readonly LowLevelKeyboardProc _proc;
        private IntPtr _hookId = IntPtr.Zero;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        public LowLevelKeyboardHook()
        {
            _proc = HookCallback;
            using (var curProcess = Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                var info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                if ((info.flags & LLKHF_INJECTED) == 0)
                {
                    Keys key = (Keys)info.vkCode;
                    bool shift = (GetKeyState((int)Keys.ShiftKey) & 0x8000) != 0;
                    bool caps = (GetKeyState((int)Keys.CapsLock) & 0x0001) != 0;
                    bool ctrl = (GetKeyState((int)Keys.ControlKey) & 0x8000) != 0;
                    bool alt = (GetKeyState((int)Keys.Menu) & 0x8000) != 0;

                    if (key >= Keys.A && key <= Keys.Z)
                    {
                        shift = shift ^ caps;
                    }

                    if (OnKeyDownIntercept != null && OnKeyDownIntercept(key, shift, ctrl, alt))
                    {
                        return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public static void SendUnicodeString(string text, int backspaces = 0)
        {
            if (backspaces > 0)
            {
                var bsInputs = new List<INPUT>(backspaces * 2);
                for (int i = 0; i < backspaces; i++)
                {
                    bsInputs.Add(new INPUT
                    {
                        type = INPUT_KEYBOARD,
                        u = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)Keys.Back, dwFlags = 0 } }
                    });
                    bsInputs.Add(new INPUT
                    {
                        type = INPUT_KEYBOARD,
                        u = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)Keys.Back, dwFlags = KEYEVENTF_KEYUP } }
                    });
                }
                SendInput((uint)bsInputs.Count, bsInputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
                System.Threading.Thread.Sleep(12);
            }

            if (!string.IsNullOrEmpty(text))
            {
                var txtInputs = new List<INPUT>(text.Length * 2);
                for (int i = 0; i < text.Length; i++)
                {
                    ushort ch = text[i];
                    txtInputs.Add(new INPUT
                    {
                        type = INPUT_KEYBOARD,
                        u = new InputUnion { ki = new KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = KEYEVENTF_UNICODE } }
                    });
                    txtInputs.Add(new INPUT
                    {
                        type = INPUT_KEYBOARD,
                        u = new InputUnion { ki = new KEYBDINPUT { wVk = 0, wScan = ch, dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP } }
                    });
                }
                SendInput((uint)txtInputs.Count, txtInputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            }
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }
}
