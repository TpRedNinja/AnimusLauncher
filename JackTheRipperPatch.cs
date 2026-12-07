using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;

namespace AnimusLauncher
{
    // Makes Assassin's Creed Syndicate (v1.53) start straight into Jack the Ripper.
    // The game keeps a "Jack the Ripper mode" flag (one byte) in its main game object.
    // Normally the JACK THE RIPPER button in the base game menu sets it to 1.
    // We set it to 1 as soon as the game has created that object, before the menu is built.
    public static class JackTheRipperPatch
    {
        private const long GameObjectPointerAddress = 0x14715DE10;  // global pointer to the game object
        private const int FlagOffset = 0x23C;                       // the Jack the Ripper mode byte

        private const uint ProcessVmRead = 0x0010;
        private const uint ProcessVmWrite = 0x0020;
        private const uint ProcessVmOperation = 0x0008;
        private const uint ProcessQueryLimitedInformation = 0x1000;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out IntPtr bytesRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out IntPtr bytesWritten);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        // Runs in the background. Reports progress through "report" (called from a background thread).
        // The game is found by its exe name, because the process we started can be a short-lived
        // starter that hands over to the real game process.
        public static void Start(string exePath, Action<string> report)
        {
            string processName = Path.GetFileNameWithoutExtension(exePath);
            Task.Run(() =>
            {
                try { report(Run(processName)); }
                catch (Exception ex) { report($"JACK THE RIPPER PATCH ERROR: {ex.Message}"); }
            });
        }

        private static string Run(string processName)
        {
            IntPtr handle = IntPtr.Zero;
            int handlePid = 0;
            bool seenGame = false;
            string lastProblem = "GAME NOT FOUND";
            var deadline = DateTime.UtcNow.AddSeconds(180);

            var pointerBuffer = new byte[8];
            var flagBuffer = new byte[1];
            var one = new byte[] { 1 };

            try
            {
                while (DateTime.UtcNow < deadline)
                {
                    var game = Process.GetProcessesByName(processName).FirstOrDefault(p => !p.HasExited);
                    if (game == null)
                    {
                        // a starter process may have exited, keep waiting for the real game
                        if (seenGame) lastProblem = "GAME PROCESS EXITED";
                        Thread.Sleep(100);
                        continue;
                    }
                    seenGame = true;

                    // (re)open the game if this is a different process than last time
                    if (game.Id != handlePid)
                    {
                        if (handle != IntPtr.Zero) CloseHandle(handle);
                        handle = OpenProcess(ProcessVmRead | ProcessVmWrite | ProcessVmOperation | ProcessQueryLimitedInformation, false, game.Id);
                        handlePid = game.Id;
                        if (handle == IntPtr.Zero)
                        {
                            lastProblem = $"COULD NOT OPEN GAME ({new Win32Exception(Marshal.GetLastWin32Error()).Message})";
                            handlePid = 0;
                            Thread.Sleep(100);
                            continue;
                        }
                    }

                    if (ReadProcessMemory(handle, new IntPtr(GameObjectPointerAddress), pointerBuffer, 8, out _))
                    {
                        long gameObject = BitConverter.ToInt64(pointerBuffer, 0);
                        bool looksValid = gameObject > 0x10000 && gameObject < 0x7FFFFFFFFFFF;

                        if (looksValid && ReadProcessMemory(handle, new IntPtr(gameObject + FlagOffset), flagBuffer, 1, out _))
                        {
                            if (flagBuffer[0] == 1)
                                return "SIMULATION ACTIVE: ACS // JACK THE RIPPER";

                            // only touch the byte if it is 0 (off), otherwise this is probably a different game version
                            if (flagBuffer[0] != 0)
                                return "JACK THE RIPPER PATCH: UNEXPECTED GAME VERSION (NOT PATCHED)";

                            if (WriteProcessMemory(handle, new IntPtr(gameObject + FlagOffset), one, 1, out _))
                            {
                                // check that it stuck, the game might reset it while it is still starting
                                Thread.Sleep(500);
                                if (ReadProcessMemory(handle, new IntPtr(gameObject + FlagOffset), flagBuffer, 1, out _) && flagBuffer[0] == 1)
                                    return "SIMULATION ACTIVE: ACS // JACK THE RIPPER";
                            }
                            else
                            {
                                lastProblem = $"COULD NOT WRITE ({new Win32Exception(Marshal.GetLastWin32Error()).Message})";
                            }
                        }
                    }
                    Thread.Sleep(50);
                }

                return $"JACK THE RIPPER PATCH: TIMED OUT, {lastProblem}";
            }
            finally
            {
                if (handle != IntPtr.Zero) CloseHandle(handle);
            }
        }
    }
}
