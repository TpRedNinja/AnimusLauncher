using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace AnimusLauncher
{
    /// Finds installed Assassin's Creed games by scanning Steam and Ubisoft Connect folders.
    public static class GameDetector
    {
        /// Returns: game exe file name (lowercase) -> full path found on disk.
        public static Dictionary<string, string> FindExes(IEnumerable<string> exeNames)
        {
            var wanted = new HashSet<string>(exeNames.Select(n => n.ToLowerInvariant()));
            var found = new Dictionary<string, string>();

            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MaxRecursionDepth = 4
            };

            foreach (var root in GetSearchRoots())
            {
                try
                {
                    foreach (var file in Directory.EnumerateFiles(root, "*.exe", options))
                    {
                        string name = Path.GetFileName(file).ToLowerInvariant();
                        if (wanted.Contains(name) && !found.ContainsKey(name))
                            found[name] = file;
                    }
                }
                catch { /* folder vanished or unreadable - skip it */ }

                if (found.Count == wanted.Count) break;
            }
            return found;
        }

        /// Backup search: finds install folders by name and returns their main .exe (the biggest one).
        /// Returns: folder name hint -> exe path.
        public static Dictionary<string, string> FindByFolder(IEnumerable<string> folderNames)
        {
            var wanted = folderNames.Distinct().ToDictionary(n => Normalize(n), n => n);
            var result = new Dictionary<string, string>();
            if (wanted.Count == 0) return result;

            string[] junk = { "unins", "crash", "setup", "redist", "vc_", "dxsetup", "uplay", "upc", "report", "easyanticheat" };
            var exeOptions = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 3 };

            foreach (var root in GetSearchRoots())
            {
                IEnumerable<string> dirs;
                try { dirs = Directory.GetDirectories(root); } catch { continue; }

                foreach (var dir in dirs)
                {
                    if (!wanted.TryGetValue(Normalize(Path.GetFileName(dir)), out var hint) || result.ContainsKey(hint))
                        continue;
                    try
                    {
                        var best = Directory.EnumerateFiles(dir, "*.exe", exeOptions)
                            .Where(f => !junk.Any(j => Path.GetFileName(f).ToLowerInvariant().Contains(j)))
                            .OrderByDescending(f => new FileInfo(f).Length)
                            .FirstOrDefault();
                        if (best != null) result[hint] = best;
                    }
                    catch { }
                }
            }
            return result;
        }

        // "Assassin's Creed: Unity" -> "assassinscreedunity"
        private static string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        private static List<string> GetSearchRoots()
        {
            var roots = new List<string>();

            // --- Steam: main install + every extra library in libraryfolders.vdf ---
            string? steamPath = ReadReg(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath")
                             ?? ReadReg(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
            if (steamPath != null)
            {
                steamPath = steamPath.Replace('/', '\\');
                roots.Add(Path.Combine(steamPath, "steamapps", "common"));

                string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"(.+?)\""))
                        roots.Add(Path.Combine(m.Groups[1].Value.Replace("\\\\", "\\"), "steamapps", "common"));
                }
            }

            // --- Ubisoft Connect: each installed game's folder + the default games folder ---
            using (var installs = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs"))
            {
                if (installs != null)
                {
                    foreach (var id in installs.GetSubKeyNames())
                    {
                        string? dir = ReadReg(Registry.LocalMachine, $@"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs\{id}", "InstallDir");
                        if (dir != null) roots.Add(dir.Replace('/', '\\'));
                    }
                }
            }
            string? ubiPath = ReadReg(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Ubisoft\Launcher", "InstallDir");
            if (ubiPath != null) roots.Add(Path.Combine(ubiPath.Replace('/', '\\'), "games"));

            // --- Common spots on every drive ---
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            {
                string d = drive.RootDirectory.FullName;
                roots.Add(Path.Combine(d, "SteamLibrary", "steamapps", "common"));
                roots.Add(Path.Combine(d, "Program Files (x86)", "Ubisoft", "Ubisoft Game Launcher", "games"));
                roots.Add(Path.Combine(d, "Program Files (x86)", "Steam", "steamapps", "common"));
                roots.Add(Path.Combine(d, "Games"));
            }

            return roots.Where(Directory.Exists)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
        }

        private static string? ReadReg(RegistryKey hive, string keyPath, string valueName)
        {
            try
            {
                using var key = hive.OpenSubKey(keyPath);
                return key?.GetValue(valueName) as string;
            }
            catch { return null; }
        }
    }
}
