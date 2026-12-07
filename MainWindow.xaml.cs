using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace AnimusLauncher
{
    public class GameEntry
    {
        public string Id = "";
        public string Title = "";
        public string Year = "";
        public string Era = "";
        public string Assassin = "";
        public string ExePath = "";
        public string[] ExeNames = Array.Empty<string>();   // file names used for auto-detect
        public string[] Folders = Array.Empty<string>();    // install folder names, backup for auto-detect
        public string Cover = "";                           // image file name inside the art folder
    }

    public partial class MainWindow : Window
    {
        // Saved next to the .exe as "games.ini" (one line per game: Id=C:\path\to\game.exe)
        private static readonly string ConfigFile = Path.Combine(AppContext.BaseDirectory, "games.ini");

        // Sorted by historical year, like a memory timeline
        private readonly List<GameEntry> _games = new()
        {
            new() { Id = "ACOD", Title = "ASSASSIN'S CREED ODYSSEY", Year = "431 BC", Era = "PELOPONNESIAN WAR", Assassin = "KASSANDRA / ALEXIOS", ExeNames = new[] { "ACOdyssey.exe" }, Folders = new[] { "Assassin's Creed Odyssey" }, Cover = "odyessy.png" },
            new() { Id = "ACO", Title = "ASSASSIN'S CREED ORIGINS", Year = "49 BC", Era = "PTOLEMAIC EGYPT", Assassin = "BAYEK OF SIWA", ExeNames = new[] { "ACOrigins.exe" }, Cover = "origins.jpg" },
            new() { Id = "ACM", Title = "ASSASSIN'S CREED MIRAGE", Year = "861 AD", Era = "ABBASID BAGHDAD", Assassin = "BASIM IBN ISHAQ", ExeNames = new[] { "ACMirage.exe" }, Folders = new[] { "Assassin's Creed Mirage" }, Cover = "mirage.png" },
            new() { Id = "ACV", Title = "ASSASSIN'S CREED VALHALLA", Year = "873 AD", Era = "VIKING AGE", Assassin = "EIVOR VARINSDOTTIR", ExeNames = new[] { "ACValhalla.exe" }, Folders = new[] { "Assassin's Creed Valhalla" }, Cover = "Valhalla.jpg" },
            new() { Id = "AC1", Title = "ASSASSIN'S CREED", Year = "1191 AD", Era = "THIRD CRUSADE", Assassin = "ALTAÏR IBN-LA'AHAD", ExeNames = new[] { "AssassinsCreed_Dx10.exe", "AssassinsCreed_Dx9.exe" }, Cover = "ac1.png" },
            new() { Id = "AC2", Title = "ASSASSIN'S CREED II", Year = "1476 AD", Era = "RENAISSANCE", Assassin = "EZIO AUDITORE", ExeNames = new[] { "AssassinsCreedIIGame.exe" }, Cover = "ac2.png" },
            new() { Id = "ACB", Title = "ASSASSIN'S CREED BROTHERHOOD", Year = "1499 AD", Era = "ROME", Assassin = "EZIO AUDITORE", ExeNames = new[] { "ACBSP.exe" }, Cover = "brotherhood.png" },
            new() { Id = "ACR", Title = "ASSASSIN'S CREED REVELATIONS", Year = "1511 AD", Era = "CONSTANTINOPLE", Assassin = "EZIO AUDITORE", ExeNames = new[] { "ACRSP.exe" }, Cover = "revelations.png" },
            new() { Id = "ACCC", Title = "AC CHRONICLES: CHINA", Year = "1526 AD", Era = "MING DYNASTY", Assassin = "SHAO JUN", ExeNames = new[] { "ACChinaGame.exe", "ACChina.exe" }, Folders = new[] { "Assassin's Creed Chronicles China", "Assassin's Creed Chronicles" }, Cover = "china.png" },
            new() { Id = "ACSH", Title = "ASSASSIN'S CREED SHADOWS", Year = "1579 AD", Era = "SENGOKU JAPAN", Assassin = "NAOE & YASUKE", ExeNames = new[] { "ACShadows.exe" }, Folders = new[] { "Assassin's Creed Shadows" }, Cover = "shadows.png" },
            new() { Id = "AC4", Title = "ASSASSIN'S CREED IV BLACK FLAG", Year = "1715 AD", Era = "GOLDEN AGE OF PIRACY", Assassin = "EDWARD KENWAY", ExeNames = new[] { "AC4BFSP.exe" }, Cover = "blackflag.png" },
            new() { Id = "AC4R", Title = "ASSASSIN'S CREED BLACK FLAG RESYNCED", Year = "1715 AD", Era = "GOLDEN AGE OF PIRACY", Assassin = "EDWARD KENWAY", ExeNames = new[] { "ACBlackFlagResynced.exe", "ACBFResynced.exe", "ACBFR.exe" }, Folders = new[] { "Assassin's Creed Black Flag Resynced" }, Cover = "BlackFlagResynced.png" },
            new() { Id = "ACFC", Title = "AC FREEDOM CRY", Year = "1735 AD", Era = "SAINT-DOMINGUE", Assassin = "ADÉWALÉ", ExeNames = new[] { "ACFC.exe" }, Folders = new[] { "Assassin's Creed Freedom Cry" }, Cover = "freedomcry.png" },
            new() { Id = "ACRG", Title = "ASSASSIN'S CREED ROGUE", Year = "1752 AD", Era = "SEVEN YEARS' WAR", Assassin = "SHAY CORMAC", ExeNames = new[] { "ACC.exe" }, Cover = "rogue.png" },
            new() { Id = "ACL", Title = "ASSASSIN'S CREED LIBERATION HD", Year = "1765 AD", Era = "LOUISIANA", Assassin = "AVELINE DE GRANDPRÉ", ExeNames = new[] { "AC3L.exe", "ACLiberation.exe", "AssassinsCreedLiberation.exe" }, Folders = new[] { "Assassin's Creed Liberation HD" }, Cover = "liberationHD.jpg" },
            new() { Id = "ACLR", Title = "ASSASSIN'S CREED LIBERATION REMASTERED", Year = "1765 AD", Era = "LOUISIANA", Assassin = "AVELINE DE GRANDPRÉ", ExeNames = new[] { "ACLiberation.exe", "ACLiberationRemastered.exe" }, Folders = new[] { "Assassin's Creed Liberation Remastered" }, Cover = "Liberation.png" },
            new() { Id = "AC3", Title = "ASSASSIN'S CREED III", Year = "1775 AD", Era = "AMERICAN REVOLUTION", Assassin = "CONNOR KENWAY", ExeNames = new[] { "AC3SP.exe" }, Cover = "ac3.png" },
            new() { Id = "AC3R", Title = "ASSASSIN'S CREED III REMASTERED", Year = "1775 AD", Era = "AMERICAN REVOLUTION", Assassin = "CONNOR KENWAY", ExeNames = new[] { "ACIII.exe" }, Folders = new[] { "Assassin's Creed III Remastered" }, Cover = "AC3R.jpg" },
            new() { Id = "ACU", Title = "ASSASSIN'S CREED UNITY", Year = "1789 AD", Era = "FRENCH REVOLUTION", Assassin = "ARNO DORIAN", ExeNames = new[] { "ACU.exe" }, Cover = "unity.jpg" },
            new() { Id = "ACCI", Title = "AC CHRONICLES: INDIA", Year = "1841 AD", Era = "SIKH EMPIRE", Assassin = "ARBAAZ MIR", ExeNames = new[] { "ACIndiaGame.exe", "ACIndia.exe" }, Folders = new[] { "Assassin's Creed Chronicles India" }, Cover = "india.png" },
            new() { Id = "ACS", Title = "ASSASSIN'S CREED SYNDICATE", Year = "1868 AD", Era = "VICTORIAN LONDON", Assassin = "JACOB & EVIE FRYE", ExeNames = new[] { "ACS.exe" }, Cover = "syndicate.png" },
            new() { Id = "ACCR", Title = "AC CHRONICLES: RUSSIA", Year = "1918 AD", Era = "RUSSIAN REVOLUTION", Assassin = "NIKOLAI ORELOV", ExeNames = new[] { "ACRussiaGame.exe", "ACRussia.exe" }, Folders = new[] { "Assassin's Creed Chronicles Russia" }, Cover = "russia.jpg" },
        };

        private GameEntry? _selected;

        public MainWindow()
        {
            InitializeComponent();
            LoadPaths();
            BuildTimeline();
            Select(_games[0]);
            Loaded += async (_, _) => await AutoDetect(onlyMissing: true);
        }

        // ---------- Auto-detect ----------

        private async void AutoDetectClick(object sender, RoutedEventArgs e) => await AutoDetect(onlyMissing: false);

        private async Task AutoDetect(bool onlyMissing)
        {
            var targets = _games.Where(g => !onlyMissing || !File.Exists(g.ExePath)).ToList();
            if (targets.Count == 0) return;

            TxtStatus.Text = "SCANNING FOR MEMORY SEGMENTS...";
            var found = await Task.Run(() => GameDetector.FindExes(targets.SelectMany(g => g.ExeNames)));
            var byFolder = await Task.Run(() => GameDetector.FindByFolder(targets.SelectMany(g => g.Folders)));

            int count = 0;
            foreach (var game in targets)
            {
                foreach (var exe in game.ExeNames)
                {
                    if (found.TryGetValue(exe.ToLowerInvariant(), out var path))
                    {
                        if (game.ExePath != path) count++;
                        game.ExePath = path;
                        break;
                    }
                }
                if (File.Exists(game.ExePath)) continue;

                // Backup: find the game's install folder by name and use its main .exe
                foreach (var folder in game.Folders)
                {
                    if (byFolder.TryGetValue(folder, out var path))
                    {
                        game.ExePath = path;
                        count++;
                        break;
                    }
                }
            }

            SavePaths();
            var keep = _selected ?? _games[0];
            BuildTimeline();
            Select(keep);
            TxtStatus.Text = count > 0 ? $"SCAN COMPLETE: {count} MEMORY SEGMENT(S) SYNCHRONIZED"
                                       : "SCAN COMPLETE: NO NEW MEMORY SEGMENTS FOUND";
        }

        // ---------- UI ----------

        private void BuildTimeline()
        {
            Timeline.Children.Clear();
            foreach (var game in _games)
            {
                bool installed = File.Exists(game.ExePath);

                var info = new StackPanel { Margin = new Thickness(12), VerticalAlignment = VerticalAlignment.Bottom };
                info.Children.Add(new TextBlock { Text = game.Year, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Hex("#8FB3C7") });
                info.Children.Add(new TextBlock { Text = game.Era, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 6), TextWrapping = TextWrapping.Wrap });
                info.Children.Add(new TextBlock { Text = game.Assassin, FontSize = 12, Style = (Style)FindResource("AnimusText"), TextWrapping = TextWrapping.Wrap });
                if (!installed)
                    info.Children.Add(new TextBlock { Text = "🔒 DESYNCHRONIZED", FontSize = 10, Foreground = Hex("#8FB3C7"), Margin = new Thickness(0, 8, 0, 0) });

                var layers = new Grid();
                var cover = LoadCover(game.Cover, grayscale: !installed);
                if (cover != null)
                {
                    layers.Children.Add(new Image { Source = cover, Stretch = Stretch.UniformToFill });
                    // dark fade at the bottom so the text stays readable
                    layers.Children.Add(new Border
                    {
                        Background = new LinearGradientBrush(
                            new GradientStopCollection
                            {
                                new GradientStop(Color.FromArgb(0, 11, 17, 22), 0.45),
                                new GradientStop(Color.FromArgb(235, 11, 17, 22), 1.0)
                            }, 90)
                    });
                }
                layers.Children.Add(info);

                var card = new Button
                {
                    Content = layers,
                    Tag = game,
                    Style = (Style)FindResource("GameCard"),
                    Opacity = installed ? 1.0 : 0.55
                };
                card.Click += (_, _) => Select(game);
                card.MouseEnter += (_, _) => ShowInfo(game);
                card.MouseLeave += (_, _) => { if (_selected != null) ShowInfo(_selected); };

                Timeline.Children.Add(card);
            }
        }

        private void Select(GameEntry game)
        {
            _selected = game;
            ShowInfo(game);
            TxtStatus.Text = $"TARGET ACQUIRED: MEMORY LINK {game.Id} STABLE";
        }

        private void ShowInfo(GameEntry game)
        {
            TxtSelectedTitle.Text = game.Title;
            TxtSelectedEra.Text = $"Target Era: {game.Year} // {game.Era}";
            TxtPath.Text = string.IsNullOrEmpty(game.ExePath) ? "(not set — click LOCATE GAME .EXE)" : game.ExePath;
            ChkJackTheRipper.Visibility = game.Id == "ACS" ? Visibility.Visible : Visibility.Collapsed;
        }

        // Loads art\<file> from next to the .exe; grey version for games that aren't installed
        private static BitmapSource? LoadCover(string fileName, bool grayscale)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            string path = Path.Combine(AppContext.BaseDirectory, "art", fileName);
            if (!File.Exists(path)) return null;
            try
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(path);
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.DecodePixelWidth = 400;
                img.EndInit();
                img.Freeze();
                if (!grayscale) return img;

                var gray = new FormatConvertedBitmap(img, PixelFormats.Gray8, null, 0);
                gray.Freeze();
                return gray;
            }
            catch { return null; }
        }

        private static SolidColorBrush Hex(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

        // ---------- Buttons ----------

        private void LocateGame(object sender, RoutedEventArgs e)
        {
            if (_selected == null) return;

            var dialog = new OpenFileDialog
            {
                Title = $"Locate {_selected.Title} executable",
                Filter = "Game executable (*.exe)|*.exe"
            };

            if (dialog.ShowDialog() == true)
            {
                _selected.ExePath = dialog.FileName;
                SavePaths();
                var keep = _selected;
                BuildTimeline();
                Select(keep);
                TxtStatus.Text = $"MEMORY SEGMENT {keep.Id} SYNCHRONIZED";
            }
        }

        private void ExecuteLaunch(object sender, RoutedEventArgs e)
        {
            if (_selected == null) return;

            if (!File.Exists(_selected.ExePath))
            {
                TxtStatus.Text = "ANIMUS LINK FAILURE: EXECUTABLE NOT FOUND";
                MessageBox.Show("Game executable not found. Click LOCATE GAME .EXE and pick the game's .exe file.",
                                "Animus Link Failure", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = _selected.ExePath,
                    WorkingDirectory = Path.GetDirectoryName(_selected.ExePath) ?? "",
                    UseShellExecute = true
                });
                TxtStatus.Text = $"SIMULATION ACTIVE: {_selected.Id}";

                // Syndicate: set the game's Jack the Ripper flag as soon as the game allows it
                if (_selected.Id == "ACS" && ChkJackTheRipper.IsChecked == true)
                {
                    TxtStatus.Text = "SYNCHRONIZING JACK THE RIPPER MEMORY...";
                    JackTheRipperPatch.Start(_selected.ExePath, message => Dispatcher.Invoke(() => TxtStatus.Text = message));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to launch: {ex.Message}", "Animus Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Mouse wheel scrolls the timeline sideways
        private void TimelineWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer sv)
            {
                sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
                e.Handled = true;
            }
        }

        private void CloseLauncher(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

        // Lets you drag the borderless window around
        private void DragWindow(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        // ---------- Saving game paths ----------

        private void LoadPaths()
        {
            if (!File.Exists(ConfigFile)) return;
            foreach (var line in File.ReadAllLines(ConfigFile))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string id = line[..eq].Trim();
                string path = line[(eq + 1)..].Trim();
                var game = _games.FirstOrDefault(g => g.Id == id);
                if (game != null) game.ExePath = path;
            }
        }

        private void SavePaths()
        {
            var lines = _games.Where(g => !string.IsNullOrEmpty(g.ExePath)).Select(g => $"{g.Id}={g.ExePath}");
            File.WriteAllLines(ConfigFile, lines);
        }
    }
}
