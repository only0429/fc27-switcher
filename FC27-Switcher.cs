using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Switcher
{
    private const string Title = "FC27 版本切换";
    private static readonly Dictionary<string, string> StoreLabels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Origin", "EA 版" },
            { "Steam", "Steam 版" }
        };

    // 单字节映射保留 StoreName 以外的原始字节。
    private static readonly Encoding IniEncoding = Encoding.GetEncoding(28591);

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(CreateWindow());
    }

    private static Form CreateWindow()
    {
        var window = new Form
        {
            Text = ReadWindowTitle(),
            Font = new Font("Microsoft YaHei UI", 11F),
            AutoScaleMode = AutoScaleMode.Dpi,
            ClientSize = new Size(352, 96),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = SystemColors.Window,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowIcon = false
        };

        var buttons = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16)
        };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var ea = new Button { Text = StoreLabels["Origin"], Dock = DockStyle.Fill, TabIndex = 0 };
        var steam = new Button { Text = StoreLabels["Steam"], Dock = DockStyle.Fill, TabIndex = 1 };
        ea.Click += (sender, args) => SelectVersion(window, "Origin", ea.Text);
        steam.Click += (sender, args) => SelectVersion(window, "Steam", steam.Text);
        buttons.Controls.Add(ea, 0, 0);
        buttons.Controls.Add(steam, 1, 0);
        window.Controls.Add(buttons);
        return window;
    }

    private static void SelectVersion(Form window, string storeName, string label)
    {
        try
        {
            bool changed = WriteStoreName(storeName);
            window.Text = Title + " · " + (changed ? "已切换到 " : "当前为 ") + label;
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show(window, "游戏目录不可写入。请右键此程序，选择「以管理员身份运行」。",
                Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception error)
        {
            MessageBox.Show(window, error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string ReadWindowTitle()
    {
        try
        {
            string contents = IniEncoding.GetString(File.ReadAllBytes(FindIni()));
            return Title + " · 当前为 " + StoreLabels[FindStoreName(contents).Value];
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (InvalidDataException) { }

        return Title + " · 版本未知";
    }

    private static string FindIni()
    {
        string gameDir = AppDomain.CurrentDomain.BaseDirectory;
        if (!File.Exists(Path.Combine(gameDir, "FC27.exe")))
        {
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\EA Sports\EA SPORTS FC 27"))
            {
                gameDir = key == null ? null : key.GetValue("Install Dir") as string;
            }
        }
        if (String.IsNullOrEmpty(gameDir) || !File.Exists(Path.Combine(gameDir, "FC27.exe")))
        {
            throw new DirectoryNotFoundException("找不到 FC27。请把此程序放在 FC27.exe 旁边再打开。");
        }

        string ini = Path.Combine(gameDir, "EAStore.ini");
        if (!File.Exists(ini))
        {
            throw new FileNotFoundException("找不到配置文件 " + ini);
        }
        return ini;
    }

    private static Group FindStoreName(string contents)
    {
        MatchCollection lines = Regex.Matches(contents,
            @"(?im)^[ \t]*StoreName[ \t]*=[ \t]*(?<value>[^;#\r\n]*?)[ \t]*(?:[;#][^\r\n]*)?\r?$");
        if (lines.Count != 1)
        {
            throw new InvalidDataException("EAStore.ini 需要有且仅有一行 StoreName。");
        }

        Group current = lines[0].Groups["value"];
        if (!StoreLabels.ContainsKey(current.Value))
        {
            throw new InvalidDataException("无法识别当前 StoreName 值「" + current.Value + "」。");
        }
        return current;
    }

    private static bool WriteStoreName(string storeName)
    {
        string ini = FindIni();

        using (var mutex = new Mutex(false, @"Local\FC27-EAStore-Switcher"))
        {
            if (!mutex.WaitOne(0))
            {
                throw new InvalidOperationException("另一个切换程序正在处理配置，请稍后重试。");
            }

            try
            {
                foreach (string name in new[] { "FC27", "FC27_Trial", "FC27_Showcase" })
                {
                    Process[] games = Process.GetProcessesByName(name);
                    foreach (Process game in games)
                    {
                        game.Dispose();
                    }
                    if (games.Length != 0)
                    {
                        throw new InvalidOperationException("FC27 正在运行。请退出游戏后再切换。");
                    }
                }

                string contents = IniEncoding.GetString(File.ReadAllBytes(ini));
                Group current = FindStoreName(contents);
                if (String.Equals(current.Value, storeName, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string updated = contents.Remove(current.Index, current.Length).Insert(current.Index, storeName);
                string staging = ini + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(staging, IniEncoding.GetBytes(updated));
                    File.Replace(staging, ini, ini + ".fc27-switch.bak");
                }
                finally
                {
                    File.Delete(staging);
                }
                return true;
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }
}
