using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LipiProCommon
{
    internal static class FontInstaller
    {
        private const int WM_FONTCHANGE = 0x001D;
        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceW(string lpFileName);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool SendNotifyMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        public static void EnsureBundledFontsInstalled()
        {
            try
            {
                var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var col = new InstalledFontCollection())
                {
                    foreach (var fam in col.Families) installed.Add(fam.Name);
                }

                bool needSolaiman = !installed.Contains("SolaimanLipi");
                bool needSutonny = !installed.Contains("SutonnyMJ");
                if (!needSolaiman && !needSutonny) return;

                string userFontsDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Microsoft\Windows\Fonts");
                Directory.CreateDirectory(userFontsDir);

                bool addedAny = false;
                if (needSolaiman)
                {
                    addedAny |= InstallFontResource("SolaimanLipi.ttf.gz", "Solaiman Lipi.ttf", "SolaimanLipi (TrueType)", userFontsDir);
                    addedAny |= InstallFontResource("SolaimanLipiBold.ttf.gz", "Solaiman Lipi Bold.ttf", "SolaimanLipi Bold (TrueType)", userFontsDir);
                }
                if (needSutonny)
                {
                    addedAny |= InstallFontResource("SutonnyMJ.ttf.gz", "Sutonny MJ.ttf", "SutonnyMJ (TrueType)", userFontsDir);
                    addedAny |= InstallFontResource("SutonnyMJBold.ttf.gz", "Sutonny MJ Bold.ttf", "SutonnyMJ Bold (TrueType)", userFontsDir);
                }

                if (addedAny)
                {
                    SendNotifyMessage(HWND_BROADCAST, WM_FONTCHANGE, IntPtr.Zero, IntPtr.Zero);
                }
            }
            catch { }
        }

        private static bool InstallFontResource(string resName, string fileName, string regDisplayName, string userFontsDir)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (stream == null) return false;
                string destPath = Path.Combine(userFontsDir, fileName);
                if (!File.Exists(destPath))
                {
                    using (var gz = new GZipStream(stream, CompressionMode.Decompress))
                    using (var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        gz.CopyTo(fs);
                    }
                }
                using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"))
                {
                    if (key != null) key.SetValue(regDisplayName, destPath);
                }
                AddFontResourceW(destPath);
                return true;
            }
        }
    }
}
