// ============================================================================
//  IDM Pro Tool — IDM 授权流白盒审计与二进制补丁工具
//  Copyright (C) 2026  angusdevgo
//
//  This program is free software: you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
//
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY; without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//  GNU General Public License for more details.
//
//  You should have received a copy of the GNU General Public License
//  along with this program.  If not, see <https://www.gnu.org/licenses/>.
// ============================================================================

using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Security;
using System.Security.Principal;
using System.Security.AccessControl;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;


namespace IDM_Toolkit_Wpf
{
    public class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetStdHandle(int nStdHandle);
        private const int ATTACH_PARENT_PROCESS = -1;
        private const int STD_OUTPUT_HANDLE = -11;

        private static void InitConsoleOutput()
        {
            try
            {
                if (AttachConsole(ATTACH_PARENT_PROCESS))
                {
                    IntPtr stdHandle = GetStdHandle(STD_OUTPUT_HANDLE);
                    if (stdHandle != IntPtr.Zero && stdHandle != (IntPtr)(-1))
                    {
                        SafeFileHandle safeHandle = new SafeFileHandle(stdHandle, false);
                        FileStream fs = new FileStream(safeHandle, FileAccess.Write);
                        StreamWriter writer = new StreamWriter(fs, Encoding.GetEncoding(936)) { AutoFlush = true };
                        Console.SetOut(writer);
                        Console.SetError(writer);
                    }
                }
            }
            catch { }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            // 管理员身份检测与自提权请求（无论 GUI 还是 CLI 模式均保证具有系统管理员特权）
            if (!IsAdministrator())
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = Process.GetCurrentProcess().MainModule.FileName;
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    if (args != null && args.Length > 0)
                        psi.Arguments = string.Join(" ", args);
                    Process p = Process.Start(psi);
                    if (p != null)
                    {
                        p.WaitForExit();
                        Environment.ExitCode = p.ExitCode;
                    }
                    return;
                }
                catch
                {
                    // 若用户拒绝 UAC 提权，则尝试在受限环境下继续
                }
            }

            // 检查是否有命令行参数
            if (args != null && args.Length > 0)
            {
                string firstArg = args[0].ToLowerInvariant();
                if (firstArg == "-patch" || firstArg == "/patch" ||
                    firstArg == "-freeze" || firstArg == "/freeze" ||
                    firstArg == "-register" || firstArg == "/register" ||
                    firstArg == "-restore" || firstArg == "/restore" ||
                    firstArg == "-setpath" || firstArg == "/setpath" ||
                    firstArg == "-checkupdate" || firstArg == "/checkupdate" ||
                    firstArg == "-selfupdate" || firstArg == "/selfupdate" ||
                    firstArg == "-help" || firstArg == "/help" || firstArg == "/?")
                {
                    InitConsoleOutput();
                    Console.WriteLine();
                    Console.WriteLine("==================================================");
                    Console.WriteLine("        IDM Pro Tool - Native Engine (CLI)        ");
                    Console.WriteLine("==================================================");

                    if (firstArg == "-lang" || firstArg == "/lang")
                    {
                        if (args.Length > 1 && (args[1].ToLowerInvariant() == "en" || args[1].ToLowerInvariant() == "zh"))
                        {
                            I18n.SetLanguage(args[1].ToLowerInvariant() == "en" ? AppLanguage.En : AppLanguage.Zh);
                            Console.WriteLine("Language set to: " + (I18n.Current == AppLanguage.En ? "English" : "简体中文"));
                        }
                        else
                        {
                            Console.WriteLine("Usage: -lang <zh|en>");
                        }
                        return;
                    }

                    if (firstArg == "-help" || firstArg == "/help" || firstArg == "/?")
                    {
                        Console.WriteLine(I18n.T("CLI.SupportedOpts"));
                        Console.WriteLine(I18n.T("CLI.OptPatch"));
                        Console.WriteLine(I18n.T("CLI.OptFreeze"));
                        Console.WriteLine(I18n.T("CLI.OptRegister"));
                        Console.WriteLine(I18n.T("CLI.OptRestore"));
                        Console.WriteLine(I18n.T("CLI.OptSetPath"));
                        Console.WriteLine(I18n.T("CLI.OptLang"));
                        return;
                    }

                    if (firstArg == "-setpath" || firstArg == "/setpath")
                    {
                        if (args.Length > 1)
                        {
                            string errMsg;
                            bool ok = MainWindow.SetCustomIDMPath(args[1], out errMsg);
                            if (ok)
                                Console.WriteLine("Set IDM Path SUCCESS: " + MainWindow.GetIDMDir());
                            else
                                Console.WriteLine("Set IDM Path FAILED: " + errMsg);
                        }
                        else
                        {
                            Console.WriteLine(I18n.T("CLI.PathUsage"));
                        }
                        return;
                    }

                    if (firstArg == "-patch" || firstArg == "/patch")
                    {
                        int count = 0;
                        bool ok = MainWindow.ExecutePatchDirect(Console.WriteLine, out count);
                        Console.WriteLine("Patch finished: ok=" + ok + ", count=" + count);
                        return;
                    }

                    if (firstArg == "-freeze" || firstArg == "/freeze")
                    {
                        int count = 0;
                        bool ok = MainWindow.ExecuteTrialFreezeDirect(Console.WriteLine, out count);
                        Console.WriteLine("Freeze finished: ok=" + ok + ", count=" + count);
                        return;
                    }

                    if (firstArg == "-register" || firstArg == "/register")
                    {
                        string name = (args.Length > 1) ? args[1] : MainWindow.GetDefaultUserName();
                        string email = (args.Length > 2) ? args[2] : MainWindow.GetDefaultUserEmail(name);
                        string serial = (args.Length > 3) ? args[3] : null;
                        bool ok = MainWindow.ExecuteRegisterDirect(name, email, serial, Console.WriteLine);
                        Console.WriteLine("Register finished: ok=" + ok);
                        return;
                    }

                    if (firstArg == "-restore" || firstArg == "/restore")
                    {
                        bool ok = MainWindow.RestoreOriginalDirect(Console.WriteLine);
                        Console.WriteLine("Restore finished: ok=" + ok);
                        return;
                    }

                    if (firstArg == "-checkupdate" || firstArg == "/checkupdate")
                    {
                        string err;
                        MainWindow.SelfUpdater.ReleaseInfo info = MainWindow.SelfUpdater.Check(out err);
                        if (info == null) { Console.WriteLine("CHECK FAILED: " + err); Environment.ExitCode = 1; return; }
                        Console.WriteLine("CURRENT      = " + MainWindow.NativeBinaryPatcher.AppVersion);
                        Console.WriteLine("LATEST       = " + info.Tag);
                        Console.WriteLine("NEWER        = " + info.Newer);
                        Console.WriteLine("EXE_ASSET    = " + (info.ExeUrl == null ? "<none>" : info.ExeUrl));
                        Console.WriteLine("SHA_ASSET    = " + (info.HashUrl == null ? "<none>" : info.HashUrl));
                        return;
                    }

                    if (firstArg == "-selfupdate" || firstArg == "/selfupdate")
                    {
                        string err;
                        MainWindow.SelfUpdater.ReleaseInfo info = MainWindow.SelfUpdater.Check(out err);
                        if (info == null) { Console.WriteLine("CHECK FAILED: " + err); Environment.ExitCode = 1; return; }
                        Console.WriteLine("CURRENT = " + MainWindow.NativeBinaryPatcher.AppVersion + "   LATEST = " + info.Tag);
                        if (!info.Newer) { Console.WriteLine("UP-TO-DATE"); return; }
                        bool ok = MainWindow.SelfUpdater.Apply(info, Console.WriteLine, out err);
                        Console.WriteLine("SELFUPDATE = " + ok + (err == null ? "" : "  ERR=" + err));
                        if (!ok) Environment.ExitCode = 1;
                        return;
                    }
                }
            }

            int startTab = 0;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i].ToLowerInvariant();
                    if ((a == "-tab" || a == "/tab") && i + 1 < args.Length)
                    {
                        int.TryParse(args[i + 1], out startTab);
                    }
                    else if ((a == "-theme" || a == "/theme") && i + 1 < args.Length)
                    {
                        string tv = args[i + 1].ToLowerInvariant();
                        if (tv == "light" || tv == "day") AppleGlassTheme.SetTheme(AppThemeMode.Light, false);
                        else if (tv == "dark" || tv == "night") AppleGlassTheme.SetTheme(AppThemeMode.Dark, false);
                    }
                }
            }

            try
            {
                Application app = new Application();
                app.Run(new MainWindow(startTab));
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), ex.ToString()); }
                catch { }
                MessageBox.Show(ex.ToString(), "WPF Crash");
            }
        }

        public static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }

    
}
