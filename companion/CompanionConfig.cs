using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace KawaiiCompanion
{
    public enum DockSide
    {
        // Viewer's left = Character's right side (opposite the mouse)
        CharacterRight = 0,
        // Viewer's right = Character's left side (same side as default mouse)
        CharacterLeft = 1
    }

    public class CompanionConfig
    {
        public DockSide Side { get; set; }
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
        public double FreeX { get; set; }
        public double FreeY { get; set; }
        public int TreatsGiven { get; set; }
        public double BubbleDurationSeconds { get; set; }

        public CompanionConfig()
        {
            Side = DockSide.CharacterRight;
            OffsetX = 14.0;
            OffsetY = -8.0;
            FreeX = -1.0;
            FreeY = -1.0;
            TreatsGiven = 0;
            BubbleDurationSeconds = 10.0;
        }

        private static string GetConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "kawaii-desk-buddies");
            return Path.Combine(dir, "companion-settings.ini");
        }

        public static CompanionConfig Load()
        {
            CompanionConfig cfg = new CompanionConfig();
            try
            {
                string path = GetConfigPath();
                if (!File.Exists(path)) return cfg;

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    double dVal;
                    int iVal;
                    if (key == "Side")
                    {
                        if (val.Equals("CharacterLeft", StringComparison.OrdinalIgnoreCase))
                            cfg.Side = DockSide.CharacterLeft;
                        else
                            cfg.Side = DockSide.CharacterRight;
                    }
                    else if (key == "OffsetX" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
                    {
                        cfg.OffsetX = dVal;
                    }
                    else if (key == "OffsetY" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
                    {
                        cfg.OffsetY = dVal;
                    }
                    else if (key == "FreeX" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
                    {
                        cfg.FreeX = dVal;
                    }
                    else if (key == "FreeY" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
                    {
                        cfg.FreeY = dVal;
                    }
                    else if (key == "TreatsGiven" && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out iVal))
                    {
                        cfg.TreatsGiven = Math.Max(0, iVal);
                    }
                    else if (key == "BubbleDurationSeconds" && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
                    {
                        cfg.BubbleDurationSeconds = Math.Max(3.0, Math.Min(30.0, dVal));
                    }
                }
            }
            catch
            {
                // Ignore corrupt/unreadable config and fall back to defaults
            }
            return cfg;
        }

        public void Save()
        {
            try
            {
                string path = GetConfigPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Kawaii Desk Buddies Companion Settings");
                sb.AppendLine("Side=" + Side.ToString());
                sb.AppendLine("OffsetX=" + OffsetX.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("OffsetY=" + OffsetY.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("FreeX=" + FreeX.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("FreeY=" + FreeY.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("TreatsGiven=" + TreatsGiven.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("BubbleDurationSeconds=" + BubbleDurationSeconds.ToString("0.##", CultureInfo.InvariantCulture));

                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Non-fatal
            }
        }
    }
}
