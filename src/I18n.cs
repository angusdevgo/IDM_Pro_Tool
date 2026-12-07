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
    public enum AppLanguage
    {
        Zh, // 简体中文
        En  // English
    }

    public static class I18n
    {
        public static AppLanguage Current { get; private set; }

        private static readonly Dictionary<string, string> StringsZh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> StringsEn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static I18n()
        {
            InitStrings();
            Initialize();
        }

        public static void Initialize()
        {
            try
            {
                string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lang.cfg");
                if (File.Exists(cfgPath))
                {
                    string saved = File.ReadAllText(cfgPath, Encoding.UTF8).Trim().ToLowerInvariant();
                    if (saved == "en")
                    {
                        Current = AppLanguage.En;
                        return;
                    }
                    if (saved == "zh" || saved == "cn")
                    {
                        Current = AppLanguage.Zh;
                        return;
                    }
                }
            }
            catch { }

            try
            {
                string culture = CultureInfo.CurrentUICulture.Name.ToLowerInvariant();
                Current = culture.StartsWith("zh") ? AppLanguage.Zh : AppLanguage.En;
            }
            catch
            {
                Current = AppLanguage.Zh;
            }
        }

        public static void SetLanguage(AppLanguage lang)
        {
            Current = lang;
            try
            {
                string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lang.cfg");
                File.WriteAllText(cfgPath, lang == AppLanguage.En ? "en" : "zh", Encoding.UTF8);
            }
            catch { }
        }

        public static string T(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            string val = null;
            if (Current == AppLanguage.En)
            {
                if (!StringsEn.TryGetValue(key, out val))
                    StringsZh.TryGetValue(key, out val);
            }
            else
            {
                if (!StringsZh.TryGetValue(key, out val))
                    StringsEn.TryGetValue(key, out val);
            }

            if (val == null) return key;
            if (args != null && args.Length > 0)
            {
                try { return string.Format(val, args); }
                catch { return val; }
            }
            return val;
        }

        private static void Add(string key, string zh, string en)
        {
            StringsZh[key] = zh;
            StringsEn[key] = en;
        }

        private static void InitStrings()
        {
            // --- 基础框架与侧边栏 ---
            Add("App.Title", "IDM Pro Tool", "IDM Pro Tool");
            Add("Brand.Edition", "PRO EDITION · v2026.1", "PRO EDITION · v2026.1");
            Add("Brand.LangToggle", "🌐 EN", "🌐 简");
            Add("Brand.LangTooltip", "切换到英文界面 (Switch to English)", "Switch to Chinese (切换到中文界面)");
            Add("Stat.DashboardTitle", "🖥️ 系统状态仪表盘", "🖥️ System Status Dashboard");
            Add("Stat.RowInstall", "软件安装:", "Installation:");
            Add("Stat.InstallInstalled", "已安装 ✓", "Installed ✓");
            Add("Stat.InstallMissing", "未识别 (点击定位) ✗", "Not Found (Click to Locate) ✗");
            Add("Stat.RowVersion", "内核版本:", "Kernel Version:");
            Add("Stat.VersionUnknown", "未知", "Unknown");
            Add("Stat.RowAuth", "授权状态:", "License Status:");
            Add("Stat.AuthRegistered", "已登记 ({0})", "Registered ({0})");
            Add("Stat.AuthFrozen", "❄️ 试用已永久冻结 (30天)", "❄️ Trial Frozen (30 Days)");
            Add("Stat.AuthUnregistered", "未登记", "Unregistered");
            Add("Stat.AuthUndetected", "未检测到", "Not Detected");
            Add("Stat.RowProcess", "后台进程:", "Process Status:");
            Add("Stat.ProcessRunning", "运行中 ({0})", "Running ({0})");
            Add("Stat.ProcessStopped", "未运行 ⚪", "Stopped ⚪");
            Add("Stat.RowPath", "主控路径:", "Master Path:");
            Add("Stat.PathRegistry", "注册表已指引", "Registry Path");
            Add("Stat.PathCustom", "用户自定义", "Custom Path");
            Add("Stat.PathDefault", "默认标准路径", "Default Path");
            Add("Stat.PathAuto", "自动捕获 ✓", "Auto-Detected ✓");
            Add("Stat.PathNotFound", "未找到 ⚠", "Not Found ⚠");
            Add("Stat.PathUndetected", "未检测到", "Not Detected");

            Add("Ctrl.Title", "🛠️ 快捷进程控制", "🛠️ Process Controls");
            Add("Ctrl.BtnRefresh", "🔄 刷新运行状态", "🔄 Refresh Status");
            Add("Ctrl.BtnLocate", "📍 手动定位 IDM 路径", "📍 Custom IDM Path");
            Add("Ctrl.BtnKill", "⏹️ 强行终止 IDM 进程", "⏹️ Terminate IDM Process");
            Add("Ctrl.BtnStart", "▶️ 启动 / 重启 IDM", "▶️ Launch / Restart IDM");
            Add("Ctrl.BtnRestore", "♻️ 一键还原官方原版", "♻️ Revert to Stock Binary");
            Add("Admin.Badge", "🛡️ 管理员特权已就绪 (UAC Admin)", "🛡️ Elevated Token Active (UAC Admin)");

            // --- 主导航与状态栏 ---
            Add("Tab.Core", "⚡ 核心授权模式", "⚡ Core Activation Modes");
            Add("Tab.Adv", "🛡️ 高级安全与策略", "🛡️ Security Shields & Policies");
            Add("Tab.Log", "📝 实时操作控制台", "📝 Live Operation Console");
            Add("Bottom.Ready", "🟢 引擎就绪 · 所有模块加载正常", "🟢 Engine Ready · All Modules Loaded");

            // --- 模式一：极速深度解锁 ---
            Add("Mode1.Title", "🔥 模式一：极速深度解锁", "🔥 Mode 1: Rapid Deep Unlock");
            Add("Mode1.Badge", "全自动秒解 · 终身免弹窗", "Instant Auto-Unlock · Zero-Nag Lifetime");
            Add("Mode1.Desc", 
                "• 核心原理：优化主程序底层指令，彻底阻断看门狗拦截、过期强退与假序列号校验。\n• 智能点亮：一键修补底层指令并同步赋予合规终身授权身份，彻底告别未注册提示。\n• 安全可靠：自动备份原版为 IDMan.exe.BAK，随时支持一键无损还原官方原版。",
                "• Core Architecture: Patches underlying machine code across 16 critical sites, severing watchdog threads, expiration traps, and counterfeit serial validation.\n• Identity Sync: Neutralizes checks and applies valid lifetime entitlement in one click, eliminating all unactivated trial alerts.\n• Safety Gate: Archives stock executable to IDMan.exe.BAK automatically, ensuring full atomic restoration at any time.");
            Add("Mode1.Btn", "⚡ 一键执行极速深度解锁", "⚡ Execute Rapid Deep Unlock");

            // --- 模式二：永久冻结试用期 ---
            Add("Mode2.Title", "❄️ 模式二：一键永久冻结试用期", "❄️ Mode 2: Permanent Trial Freeze");
            Add("Mode2.Badge", "官方支持在线更新 · 零误报推荐", "Official Updates Supported · Zero False Positives");
            Add("Mode2.Desc",
                "• 核心原理：基于 Windows ACL 权限机制锁定时间戳与 CLSID，永久剩余 30 天试用。\n• 绝大优势：完全无需修改二进制文件，完美支持 IDM 官方无缝在线静默更新！",
                "• Core Architecture: Write-protects evaluation timestamps and CLSID registry keys via Windows ACLs, permanently holding trial duration at 30 days.\n• Key Advantage: Zero binary modifications required, seamlessly compatible with official in-app background updates!");
            Add("Mode2.Btn", "❄️ 立即永久冻结试用期 (30天)", "❄️ Freeze Evaluation Trial (30 Days)");

            // --- 模式三：个性化授权登记 ---
            Add("Mode3.Title", "💎 模式三：个性化授权登记", "💎 Mode 3: Custom Identity Registration");
            Add("Mode3.Badge", "自定义证书 · 随心定制姓名", "Custom Credentials · Personalized Name");
            Add("Mode3.Desc",
                "• 核心原理：个性化定制软件关于界面的已授权人姓名与邮箱，自动联动底层解锁修补。\n• 联动防御：写入自定义信息的同时全面清除假序列号残留与黑名单项，确保系统纯净。",
                "• Core Architecture: Injects personalized licensee credentials into the About dialog while coordinating underlying binary unlocking hooks.\n• Hardened Shield: Purges residual counterfeit serial records and telemetry keys upon registration to ensure complete system hygiene.");
            Add("Mode3.LblName", "登记姓名:", "Registered Name:");
            Add("Mode3.LblEmail", "绑定邮箱:", "Bound Email:");
            Add("Mode3.LblSerial", "授权证书:", "License Key:");
            Add("Mode3.BtnRandom", "🎲 随机生成", "🎲 Randomize");
            Add("Mode3.BtnSubmit", "✨ 一键写入个性化授权", "✨ Apply Custom Registration");

            // --- 模式四：全量清理出厂重置 ---
            Add("Mode4.Title", "🔄 模式四：全量清理残留与出厂重置", "🔄 Mode 4: Factory Reset & State Cleanup");
            Add("Mode4.Badge", "环境一键复原 · 消除黑名单", "One-Click Environment Purge · Clear Blacklists");
            Add("Mode4.Desc",
                "• 核心原理：申请特权接管系统锁死的全部关联项与 CLSID 试用键，消除封禁警告与拉黑记录。\n• 适用场景：遇到程序频繁弹窗报错、或需完全恢复刚安装时的纯净状态。",
                "• Core Architecture: Assumes elevated privileges to take ownership of locked CLSID trial keys and configuration state, clearing all blacklist flags.\n• Scenarios: Resolves anomalous error popups, corrupted application state, or restores a pristine post-installation baseline.");
            Add("Mode4.Btn", "🔄 彻底清理残留并恢复出厂状态", "🔄 Purge Leftovers & Reset to Factory State");

            // --- 高级安全与策略 ---
            Add("Sec.Header", "🛡️ 弹窗防御与反封锁策略中心", "🛡️ Security Shields & Policy Center");
            Add("Sec.Badge", "零弹窗骚扰 · 域名防拉黑 · 纯净防护", "Zero Popups · Anti-Blacklist · Clean Protection");
            Add("Sec.Desc", "通过底层策略切断 IDM 自动联网探测，并利用系统 Hosts 回环阻断官方封禁标记与假冒序列号弹窗。", "Eliminates background telemetry probes via binary patches and redirects validation endpoints to loopback addresses.");
            Add("Sec.UpdateTitle", "⚡ 启动更新策略", "⚡ Startup Auto-Update Policy");
            Add("Sec.UpdateChecking", "状态: 检测中...", "Status: Checking...");
            Add("Sec.UpdateBlocked", "● 自动更新已彻底屏蔽 (安全)", "● Auto-Updates Suppressed (Safe)");
            Add("Sec.UpdateAllowed", "○ 自动更新未屏蔽 (默认开启)", "○ Auto-Updates Active (Default)");
            Add("Sec.UpdateUnknown", "⚪ 状态未检测到", "⚪ Status Undetected");
            Add("Sec.UpdateDesc", "锁定注册表策略并切断更新定时器，彻底消灭升级弹窗。", "Cuts off update timers and configures registry policy to eliminate update prompts.");
            Add("Sec.BtnBlockUpdate", "🚫 一键屏蔽更新", "🚫 Suppress Updates");
            Add("Sec.BtnAllowUpdate", "🔔 恢复官方检测", "🔔 Restore Updates");

            Add("Sec.HostsTitle", "🌐 Hosts 域名盾牌", "🌐 Hosts Domain Shield");
            Add("Sec.HostsChecking", "状态: 检测中...", "Status: Checking...");
            Add("Sec.HostsActive", "● 8 组规则已就绪 (安全拦截)", "● 8 Rules Active (Blocked)");
            Add("Sec.HostsInactive", "○ Hosts 防护未启用", "○ Hosts Shield Inactive");
            Add("Sec.HostsUnknown", "⚪ 状态未知", "⚪ Status Unknown");
            Add("Sec.HostsDesc", "回环 tonec / registeridm 等 8 组服务器，断绝官方黑名单回传。", "Redirects tonec / registeridm verification endpoints to 127.0.0.1.");
            Add("Sec.BtnBlockHosts", "🛡️ 启用域名拦截", "🛡️ Enable Shield");
            Add("Sec.BtnRestoreHosts", "🔓 恢复 Hosts", "🔓 Restore Hosts");

            // --- 工具更新与完整性校验 ---
            Add("Upd.Title", "🔄 工具自更新与完整性校验", "🔄 Tool Self-Update & Integrity");
            Add("Upd.Badge", "软件内直接升级 · SHA-256 校验", "In-App Upgrade · SHA-256 Verified");
            Add("Upd.CurVer", "当前版本: v{0}", "Current Version: v{0}");
            Add("Upd.Idle", "状态: 待检查", "Status: Idle");
            Add("Upd.Checking", "状态: 正在检查 GitHub Release...", "Status: Checking GitHub releases...");
            Add("Upd.UpToDate", "● 已是最新版本 (v{0})", "● Already up to date (v{0})");
            Add("Upd.Available", "● 发现新版本 {0}（当前 v{1}），点击【立即更新】在本机完成升级", "● New version {0} available (current v{1}); click Update Now");
            Add("Upd.Failed", "✗ 检查失败: {0}", "✗ Check failed: {0}");
            Add("Upd.BtnCheck", "🔍 检查更新", "🔍 Check Update");
            Add("Upd.BtnApply", "⬇️ 立即更新", "⬇️ Update Now");
            Add("Upd.BtnHash", "🧾 校验 SHA-256", "🧾 Verify SHA-256");
            Add("Upd.Downloading", "状态: 正在下载 {0} ...", "Status: Downloading {0} ...");
            Add("Upd.Verifying", "状态: 正在校验 SHA-256 ...", "Status: Verifying SHA-256 ...");
            Add("Upd.DownloadFailed", "✗ 下载失败: {0}", "✗ Download failed: {0}");
            Add("Upd.HashBad", "✗ SHA-256 不匹配，已中止更新（下载文件可能被篡改）。", "✗ SHA-256 mismatch; update aborted (download may be tampered).");
            Add("Upd.HashOk", "✓ SHA-256 校验通过，正在替换程序并重启...", "✓ SHA-256 verified; replacing binary and restarting...");
            Add("Upd.NoAsset", "✗ 该 Release 未提供自更新资产 ({0})。", "✗ This release has no self-update asset ({0}).");
            Add("Upd.Desc", "直接在本工具内下载最新版本并替换自身，无需手动解压；下载后强制校验 SHA-256。", "Downloads the latest build and replaces itself in-app; SHA-256 is enforced after download.");
            Add("Upd.HashTargetOk", "✓ 目标文件 SHA-256 = {0}\n   指纹匹配: {1}", "✓ Target SHA-256 = {0}\n   Matched: {1}");
            Add("Upd.HashTargetUnknown", "⚠ 目标文件 SHA-256 = {0}\n   未收录该指纹 —— 可能是官方新版本，或文件已被改动。", "⚠ Target SHA-256 = {0}\n   Fingerprint not in baseline - possibly a new official build or a modified file.");

            Add("Tool.Header", "📁 系统路径与注册表工具箱", "📁 System Paths & Registry Toolbox");
            Add("Tool.Badge", "快捷运维 · 一键直达", "Quick Maintenance · Instant Access");
            Add("Tool.BackupTitle", "💾 备份配置", "💾 Backup Config");
            Add("Tool.BackupSub", "导出 .reg 到桌面", "Export .reg to Desktop");
            Add("Tool.RegeditTitle", "🧭 注册表", "🧭 Registry Editor");
            Add("Tool.RegeditSub", "打开 regedit", "Open regedit");
            Add("Tool.DirTitle", "📂 安装目录", "📂 Install Directory");
            Add("Tool.DirSub", "打开 IDMan 目录", "Open IDM Folder");
            Add("Tool.LocateTitle", "📍 定位路径", "📍 Custom Path");
            Add("Tool.LocateSub", "自定义 IDMan.exe", "Custom IDMan.exe");

            // --- 控制台就绪说明 ---
            Add("Log.Greeting",
                "[系统初始化] C# WPF 原生矢量渲染引擎已就绪 (支持高分屏自适应)\r\n" +
                "[外观渲染] DWM 沉浸式深黑标题栏 (Immersive Dark Mode) 与微圆角已激活\r\n" +
                "[特权验证] UAC requireAdministrator 权限已激活\r\n" +
                "[环境就绪] 请在上方选项卡选择所需的操作模式。",
                "[System Init] Native C# WPF vector UI engine ready (Per-Monitor High-DPI scaling enabled)\r\n" +
                "[DWM Render] Windows Immersive Dark Mode titlebar and rounded corners active\r\n" +
                "[Privilege] UAC requireAdministrator elevated token verified\r\n" +
                "[Environment Ready] Select your desired operating mode from the tabs above.");

            // --- 现代化交互弹窗与按钮 ---
            Add("Dlg.BtnOk", "确定完成", "Done");
            Add("Dlg.BtnGotIt", "我知道了", "Got It");
            Add("Dlg.BtnCancel", "取消", "Cancel");
            Add("Dlg.BtnConfirm", "确认继续", "Confirm");

            Add("Dlg.Locate.DialogTitle", "手动定位 IDMan.exe 主程序", "Locate IDMan.exe Manually");
            Add("Dlg.Locate.Filter", "IDM 主程序 (IDMan.exe)|IDMan.exe|所有可执行程序 (*.exe)|*.exe", "IDM Executable (IDMan.exe)|IDMan.exe|All Executables (*.exe)|*.exe");
            Add("Dlg.Locate.Success.Title", "定位成功", "Path Located");
            Add("Dlg.Locate.Success.Msg", "IDM 主程序路径已成功更新并记忆：\n\n• 当前路径：{0}\n• 主程序：IDMan.exe\n\n所有核心解锁、备份与还原功能将即刻生效于此路径！", "IDM master executable path updated and saved:\n\n• Current Path: {0}\n• Executable: IDMan.exe\n\nAll unlocking, backup, and restoration features will take effect immediately!");
            Add("Dlg.Locate.Failed.Title", "定位失败", "Location Failed");
            Add("Dlg.Locate.Failed.Msg", "未能应用所选路径:\n\n{0}", "Failed to apply the selected path:\n\n{0}");
            Add("Dlg.Locate.NotFound.Title", "未找到程序", "Executable Not Found");
            Add("Dlg.Locate.NotFound.Msg", "未找到 IDMan.exe 主程序！\n\n如果您的 IDM 安装在其他盘符（如 D盘、E盘），请点击左侧或工具箱的【手动定位 IDM 路径】指定 IDMan.exe。", "IDMan.exe executable not found!\n\nIf IDM is installed on another drive (e.g. D:\\, E:\\), please click [Custom IDM Path] in the sidebar or toolbox to select IDMan.exe.");
            Add("Dlg.Locate.DirNotFound.Title", "未找到目录", "Directory Not Found");
            Add("Dlg.Locate.DirNotFound.Msg", "未检测到 IDM 安装目录，请点击【定位路径】手动指定 IDMan.exe 所在文件夹。", "IDM installation directory not detected. Please click [Custom Path] to select the folder containing IDMan.exe.");

            Add("Dlg.Update.Blocked.Title", "更新策略生效", "Update Policy Applied");
            Add("Dlg.Update.Blocked.Msg", "已成功屏蔽 IDM 启动自动检查更新！\n\n• 策略注册表 CheckUpdtVM 已锁死为 0\n• 彻底切断启动联网升级请求，不再弹出版本升级窗口。", "IDM startup update check suppressed successfully!\n\n• Registry CheckUpdtVM policy set to 0\n• Startup update network requests severed to eliminate upgrade popups.");
            Add("Dlg.Update.Restored.Title", "更新策略已恢复", "Update Policy Restored");
            Add("Dlg.Update.Restored.Msg", "已恢复 IDM 官方自动更新检查功能。\n\n• 策略注册表 CheckUpdtVM 已重置为 1。", "Official IDM update check policy restored.\n\n• Registry CheckUpdtVM policy reset to 1.");

            Add("Dlg.Hosts.Blocked.Title", "Hosts 防护已生效", "Hosts Shield Enabled");
            Add("Dlg.Hosts.Blocked.Msg", "Hosts 域名反封锁防护已成功启用！\n\n• 已将 tonec.com / registeridm.com 等 8 组验证服务器回环指向 127.0.0.1\n• 彻底切断序列号黑名单回传与虚假授权弹窗标记。", "Hosts domain shield enabled successfully!\n\n• 8 verification server groups (tonec.com / registeridm.com) redirected to 127.0.0.1\n• Blacklist reporting and fake registration warning triggers completely severed.");
            Add("Dlg.Hosts.Restored.Title", "Hosts 规则已重置", "Hosts Rules Restored");
            Add("Dlg.Hosts.Restored.Msg", "已从系统 Hosts 中移除 IDM 验证服务器拦截规则。", "IDM verification server intercept rules removed from system hosts.");
            Add("Dlg.Hosts.Failed.Title", "Hosts 配置失败", "Hosts Setup Failed");
            Add("Dlg.Hosts.Failed.Msg", "配置系统 Hosts 失败: {0}\n\n• 请确认是否已被第三方杀毒软件拦截。", "Failed to configure system hosts: {0}\n\n• Please verify whether third-party security software blocked access.");

            Add("Dlg.Corrupt.Title", "IDMan.exe 已损坏", "IDMan.exe Corrupted");
            Add("Dlg.Corrupt.Msg", "检测到 IDMan.exe 无法作为可执行程序加载：\n\n• {0}\n\n常见原因：\n  1) 补丁偏移与当前 IDM 版本不匹配，导致映像被写坏；\n  2) 杀毒软件查杀后残留了不完整文件；\n  3) 磁盘写入中断。\n\n是否立即从 IDMan.exe.BAK 备份还原官方原版？", "Detected that IDMan.exe cannot be loaded as a valid executable:\n\n• {0}\n\nCommon Causes:\n  1) Patch offsets misaligned with IDM version, corrupting the image;\n  2) Antivirus interception leaving an incomplete binary;\n  3) Disk write interrupted.\n\nRestore official stock binary from IDMan.exe.BAK now?");
            Add("Dlg.Start.Failed.Title", "启动失败", "Launch Failed");
            Add("Dlg.Start.Failed.Msg", "启动 IDM 失败：\n\n{0}\n\n若提示「不是有效的 Win32 应用程序」，说明 IDMan.exe 已被破坏，\n请使用左侧【一键还原官方原版】恢复后再重试。", "Failed to launch IDM:\n\n{0}\n\nIf error indicates 'not a valid Win32 application', IDMan.exe is corrupted.\nPlease use [Revert to Stock Binary] on the left to restore and retry.");

            Add("Dlg.RegBackup.Title", "注册表配置已备份", "Registry Config Exported");
            Add("Dlg.RegBackup.Msg", "IDM 当前注册表配置已成功导出保存至您的桌面！\n\n• 备份文件：IDM_Reg_Backup.reg\n• 存放路径：{0}", "Current IDM registry configuration exported to your desktop!\n\n• Backup File: IDM_Reg_Backup.reg\n• File Path: {0}");
            Add("Dlg.OpError.Title", "操作执行异常", "Execution Exception");
            Add("Dlg.OpError.Msg", "执行该工具时发生异常:\n\n{0}", "Exception occurred while executing tool:\n\n{0}");

            Add("Dlg.Patch.Success.Title", "深度解锁成功", "Deep Unlock Succeeded");
            Add("Dlg.Patch.Success.Msg", "IDM 极速深度解锁成功！\n\n• 已完成全部 {0}/{1} 处核心校验指令修补\n• 授权身份：已同步点亮（授权人：{2}）\n• 关于界面：已生效为终身完整许可\n• 假冒序列号弹窗与看门狗拦截已被彻底切断！", "IDM Rapid Deep Unlock Succeeded!\n\n• Successfully patched all {0}/{1} critical validation instruction sites\n• License Identity: Active & Verified (Licensed to: {2})\n• About Dialog: Permanent Full Registered License active\n• Counterfeit serial dialogs and watchdog traps completely neutralized!");
            Add("Dlg.Patch.Active.Title", "补丁已生效", "Patch Already Active");
            Add("Dlg.Patch.Active.Msg", "IDMan.exe 补丁与授权已处于激活状态！\n\n• 全部 {0} 处核心校验逻辑均已就绪\n• 授权身份：已登记 ({1})\n• 关于界面：终身许可，零弹窗骚扰\n\n如需更改显示的授权人姓名，请使用模式三（个性化授权登记）。", "IDMan.exe patch and license are already fully active!\n\n• All {0} critical validation sites verified in patched state\n• License Identity: Registered ({1})\n• About Dialog: Lifetime license with zero nag popups\n\nTo update the displayed licensee name, please use Mode 3 (Custom Registration).");
            Add("Dlg.Patch.Error.Title", "解锁异常", "Unlock Exception");
            Add("Dlg.Patch.Error.Msg", "底层指令优化未能完成，已自动放弃写入（IDMan.exe 未被修改）。\n\n最常见原因：当前 IDM 版本不在本工具补丁指纹支持范围内\n（本工具仅适配 IDM {0}）。\n\n请查看控制台日志确认具体原因。建议改用【模式二：永久冻结试用期】\n或【模式三：个性化授权登记】。\n\n若确为权限问题，请以管理员身份运行并暂时关闭安全防护软件。", "Underlying binary modification could not complete; write aborted with zero changes (IDMan.exe unaltered).\n\nMost common cause: Installed IDM build is outside supported signature matrix\n(Supported: IDM {0}).\n\nCheck console log for details. Recommended alternatives: [Mode 2: Permanent Trial Freeze] or [Mode 3: Custom Registration].\n\nIf caused by permission limits, run as Administrator and temporarily disable antivirus protection.");

            Add("Dlg.Trial.Success.Title", "试用期冻结成功", "Trial Frozen Successfully");
            Add("Dlg.Trial.Success.Msg", "IDM 试用期已成功永久冻结！\n\n• 已通过 Windows ACL 权限锁定 {0} 处试用策略键\n• 试用状态：永久锁定在剩余 30 天，零弹窗骚扰\n• 核心优势：完全未修改任何二进制，支持官方在线静默更新！\n\n若后续需出厂重置或改用其他激活模式，可随时使用模式四或还原功能。", "IDM Evaluation Trial Frozen Successfully!\n\n• Locked {0} evaluation CLSID registry keys via Windows ACL permissions\n• Evaluation Status: Fixed permanently at 30 days remaining\n• Key Advantage: Zero binary modifications, fully compatible with official in-app updates!\n\nTo revert or switch modes later, use Mode 4 or the Revert function at any time.");
            Add("Dlg.Trial.Warning.Title", "冻结提示", "Freeze Notice");
            Add("Dlg.Trial.Warning.Msg", "未能成功锁定试用策略键，详情请查看控制台日志。\n\n建议确保以管理员权限运行，并在退出安全防护软件拦截后重试。", "Failed to lock evaluation policy keys. Please review the console log.\n\nEnsure tool is running with Administrator privileges and security software is not blocking registry access.");

            Add("Dlg.Register.Success.Title", "授权与解锁成功", "Registration Succeeded");
            Add("Dlg.Register.Success.Msg", "IDM 个性化授权信息已成功写入！\n\n• 登记姓名：{0}\n• 绑定邮箱：{1}\n• 授权证书：{2}\n\n已自动联动应用底层深度解锁，彻底杜绝假冒序列号弹窗！", "Custom Registration Applied Successfully!\n\n• Licensee Name: {0}\n• Bound Email: {1}\n• License Key: {2}\n\nUnderlying deep unlocking hooks synchronized to eliminate all fake serial popups!");
            Add("Dlg.Register.Error.Title", "授权写入失败", "Registration Failed");
            Add("Dlg.Register.Error.Msg", "写入授权信息失败，请查看控制台详细日志！", "Failed to apply registration credentials. Please review the console log for details!");

            Add("Dlg.Reset.Confirm.Title", "出厂重置确认", "Factory Reset Confirmation");
            Add("Dlg.Reset.Confirm.Msg", "确定要彻底清理所有授权记录残留与历史试用标记吗？\n\n• 执行后 IDM 将恢复为全新出厂纯净试用状态\n• 抹除所有注册表黑名单标记与试用期锁定特征", "Are you sure you want to purge all registration state and evaluation markers?\n\n• IDM will be restored to a clean post-installation trial baseline\n• All registry blacklist markers and trial locks will be eliminated");
            Add("Dlg.Reset.Success.Title", "出厂重置完成", "Factory Reset Complete");
            Add("Dlg.Reset.Success.Msg", "IDM 已成功完成出厂纯净重置！\n\n• 已清除关联配置项: {0} 处\n• 已重置试用策略键: {1} 处\n\n所有封禁与过期弹窗记录已被彻底清除。", "IDM factory reset completed successfully!\n\n• Cleaned registry settings: {0} entries\n• Reset evaluation policy keys: {1} entries\n\nAll blacklist and expired evaluation markers purged.");
            Add("Dlg.Reset.Error.Title", "重置失败", "Reset Failed");
            Add("Dlg.Reset.Error.Msg", "执行出厂重置失败:\n\n{0}", "Factory reset failed:\n\n{0}");

            Add("Dlg.Restore.Confirm.Title", "还原确认", "Restoration Confirmation");
            Add("Dlg.Restore.Confirm.Msg", "确定要将 IDM 主程序还原为官方原版并清除全部授权信息吗？\n\n• 主程序将从 IDMan.exe.BAK 备份文件无损恢复\n• 注册表授权登记与策略将被彻底清空\n• 恢复后软件将回归官方未激活评估状态", "Are you sure you want to restore official stock binary and clear all registration data?\n\n• IDMan.exe will be reverted from IDMan.exe.BAK backup\n• Registration credentials and policies will be wiped\n• Application will return to official unactivated evaluation state");
            Add("Dlg.Restore.Success.Title", "一键还原成功", "Restoration Complete");
            Add("Dlg.Restore.Success.Msg", "已成功还原为官方原版与初始配置！\n\n• 主程序 IDMan.exe 已还原为官方未修改原版\n• 授权登记信息（姓名/邮箱/序列号）已全部清除\n• 运行状态已恢复为官方未注册/试用状态", "Official Stock Binary Restored Successfully!\n\n• Executable IDMan.exe reverted to clean unpatched binary\n• License registration credentials purged\n• Evaluation state restored to official stock trial baseline");
            Add("Dlg.Restore.Warning.Title", "还原提示", "Restoration Notice");
            Add("Dlg.Restore.Warning.Msg", "还原过程中发生异常，详情请查看控制台输出日志！", "An anomaly occurred during restoration. Please check console log for details!");

            // --- CLI 模式 ---
            Add("CLI.Title", "        IDM Pro Tool - Native Engine (CLI)        ", "        IDM Pro Tool - Native Engine (CLI)        ");
            Add("CLI.SupportedOpts", "支持命令行选项：", "Supported CLI options:");
            Add("CLI.OptPatch", "  -patch                执行模式一：底层深度解锁（AOB 特征码扫描 16 处校验点修补与签名剥离）", "  -patch                Execute Mode 1: Rapid Deep Unlock (AOB 16-site patching & cert strip)");
            Add("CLI.OptFreeze", "  -freeze               执行模式二：永久冻结试用期（Windows ACL 锁定时间戳与 CLSID）", "  -freeze               Execute Mode 2: Permanent Trial Freeze (Windows ACL evaluation lock)");
            Add("CLI.OptRegister", "  -register [name] [email] [serial]  执行模式三：个性化登记并联动解锁", "  -register [name] [email] [serial]  Execute Mode 3: Custom Registration & Unlock");
            Add("CLI.OptRestore", "  -restore              执行一键还原官方原版主程序与官方未注册配置", "  -restore              Execute One-Click Stock Binary Restoration");
            Add("CLI.OptSetPath", "  -setpath <dir/exe>    手动设定并持久化 IDM 安装目录或 IDMan.exe 绝对路径", "  -setpath <dir/exe>    Set and persist custom IDM installation directory or executable path");
            Add("Err.PathEmpty", "选择的路径为空。", "The selected path is empty.");
            Add("Err.NotIDMExe", "所选文件不是 IDMan.exe 主程序。", "Selected file is not IDMan.exe executable.");
            Add("Err.DirNotExist", "目标目录不存在: {0}", "Target directory does not exist: {0}");
            Add("Err.ExeNotFoundInDir", "在目录 [{0}] 下未找到 IDMan.exe 主程序文件！", "IDMan.exe not found in directory [{0}]!");
            Add("CLI.PathUsage", "Error: 请提供 IDM 目录或 IDMan.exe 路径，例如: -setpath \"D:\\Software\\IDM\"", "Error: Provide IDM directory or IDMan.exe path, e.g.: -setpath \"D:\\Software\\IDM\"");

            Add("Diag.NotFound", "目标文件不存在", "Target file does not exist");
            Add("Diag.ZeroBytes", "文件长度为 0 字节（极可能被杀毒软件查杀/隔离后残留空文件）", "File size is 0 bytes (likely quarantined by antivirus)");
            Add("Diag.ReadFailed", "读取失败: {0}", "Read failed: {0}");

            Add("Pe.TooSmall", "文件体积过小，不是有效的 PE 映像", "File size too small; not a valid PE image");
            Add("Pe.MissingMZ", "缺少 MZ 头，不是有效的 Win32 可执行文件", "Missing MZ header; not a valid Win32 executable");
            Add("Pe.BadLfanew", "DOS 头 e_lfanew 偏移越界", "DOS header e_lfanew offset out of bounds");
            Add("Pe.MissingPE", "缺少 PE 签名，映像已损坏", "Missing PE signature; image is corrupted");
            Add("Pe.BadCoff", "COFF 文件头越界", "COFF file header out of bounds");
            Add("Pe.BadNsec", "节区数量异常 ({0})", "Abnormal section count ({0})");
            Add("Pe.BadOptSz", "可选头长度异常 ({0})", "Optional header length abnormal ({0})");
            Add("Pe.BadMagic", "可选头 Magic 异常 (0x{0})，不是标准 PE 映像", "Optional header Magic abnormal (0x{0}); not a standard PE image");
            Add("Pe.BadSecTab", "节区表越界，映像已被截断损坏", "Section table out of bounds; image truncated or damaged");
            Add("Pe.BadSecHeader", "第 {0} 个节区头字段非法", "Section #{0} header fields invalid");
            Add("Pe.SecOutOfFile", "节区 [{0}] 原始数据超出文件末尾（需要 {1} 字节，实际 {2} 字节）—— 映像已被截断损坏", "Section [{0}] raw data exceeds end of file (needs {1} bytes, actual {2} bytes) - Image truncated and corrupted");
        }


        public static string TranslateLog(string msg)
        {
            if (string.IsNullOrEmpty(msg) || Current == AppLanguage.Zh) return msg;

            // 1. 横幅与主标题行
            if (msg.Contains("开始执行模式一：极速深度解锁")) return "================= Executing Mode 1: Rapid Deep Unlock =================";
            if (msg.Contains("开始执行模式二：一键永久冻结试用期")) return "================= Executing Mode 2: Permanent Trial Freeze =================";
            if (msg.Contains("开始执行模式三：个性化授权登记")) return "================= Executing Mode 3: Custom Identity Registration =================";
            if (msg.Contains("开始执行模式四：全量清理出厂重置")) return "================= Executing Mode 4: Factory Reset & State Cleanup =================";
            if (msg.Contains("开始执行：一键还原官方原版与初始配置")) return "================= Executing: One-Click Stock Binary Restoration =================";
            if (msg.Contains("二进制补丁引擎 (AOB 特征码版 v3)")) return "──────── Binary Patch Engine (AOB Pattern Scan v3) ────────";

            string s = msg;

            // 2. 补丁点名称
            s = s.Replace("授权分支检测 (test eax->xor eax)", "License branch check (test eax->xor eax)")
                 .Replace("试用期最大值 (->mov eax,7FFFFFFF+nop)", "Trial maximum value (->mov eax,7FFFFFFF+nop)")
                 .Replace("假序列号弹窗 A (jz->jmp)", "Counterfeit serial popup A (jz->jmp)")
                 .Replace("守护线程 A", "Watchdog thread A")
                 .Replace("守护线程 B", "Watchdog thread B")
                 .Replace("守护线程 C", "Watchdog thread C")
                 .Replace("守护线程 D", "Watchdog thread D")
                 .Replace("看门狗关联函数", "Watchdog helper function")
                 .Replace("守护线程 E (push ebp->ret)", "Watchdog thread E (push ebp->ret)")
                 .Replace("守护线程 F", "Watchdog thread F")
                 .Replace("过期强退逻辑 (0F85->90E9)", "Expiration termination logic (0F85->90E9)")
                 .Replace("联网验证标志位", "Online validation flag")
                 .Replace("假序列号弹窗 B (jz->jmp)", "Counterfeit serial popup B (jz->jmp)")
                 .Replace("试用状态标志 + 天数限制常量", "Trial flag + duration limit constants")
                 .Replace("注册对话框抑制 (Serial缺失分支, 可选)", "Registration dialog bypass (missing serial branch, optional)")
                 .Replace("启动自动更新定时器切断 (jne->jmp, 彻底杜绝后台更新)", "Startup auto-update timer cutoff (jne->jmp)");

            // 3. 诊断与前置校验日志
            s = s.Replace("✗ 启动前体检未通过：", "✗ Pre-launch diagnostic failed: ");
            s = s.Replace("✓ SHA-256 指纹匹配官方原版：", "✓ SHA-256 matches stock build: ");
            s = s.Replace("✓ SHA-256 指纹匹配本工具补丁态：", "✓ SHA-256 matches patched build: ");
            s = s.Replace("⚠ SHA-256 未收录（", "⚠ SHA-256 not in baseline (");
            s = s.Replace("）—— 可能是官方新版本，建议先做零级预检。", ") - possibly a new official build; run the zero-level precheck first.");
            s = s.Replace("  ✓ SHA-256 自校验通过：与 ", "  ✓ SHA-256 self-check passed: identical to ");
            s = s.Replace(" 基线逐字节一致。", " baseline.");
            s = s.Replace("  ⚠ SHA-256 自校验未命中内置基线（新版本或位点组合变化，可忽略）。", "  ⚠ SHA-256 self-check missed baseline (new build or changed site set; safe to ignore).");
            s = s.Replace("  目标路径: ", "  Target path: ");
            s = s.Replace("目标文件不存在", "Target file does not exist");
            s = s.Replace("文件长度为 0 字节（极可能被杀毒软件查杀/隔离后残留空文件）", "File size is 0 bytes (likely quarantined by antivirus)");
            s = s.Replace("文件体积过小，不是有效的 PE 映像", "File size too small; not a valid PE image");
            s = s.Replace("缺少 MZ 头，不是有效的 Win32 可执行文件", "Missing MZ header; not a valid Win32 executable");
            s = s.Replace("DOS 头 e_lfanew 偏移越界", "DOS header e_lfanew offset out of bounds");
            s = s.Replace("缺少 PE 签名，映像已损坏", "Missing PE signature; image is corrupted");
            s = s.Replace("COFF 文件头越界", "COFF file header out of bounds");
            s = s.Replace("可选头 Magic 异常 (0x", "Optional header Magic abnormal (0x");
            s = s.Replace("可选头长度异常 (", "Optional header length abnormal (");
            s = s.Replace("节区表越界，映像已被截断损坏", "Section table out of bounds; image truncated or damaged");
            s = s.Replace("节区数量异常 (", "Abnormal section count (");
            s = s.Replace(" 字节）—— 映像已被截断损坏", " bytes) - Image truncated and corrupted");
            s = s.Replace(" 字节，实际 ", " bytes, actual ");
            s = s.Replace("] 原始数据超出文件末尾（需要 ", "] Raw data exceeds end of file (requires ");

            // 4. 补丁引擎核心执行日志
            s = s.Replace("✓ 补丁写入 [", "✓ Applied patch [");
            s = s.Replace("→ 已处于补丁状态，跳过: ", "→ Already in patched state, skipping: ");
            s = s.Replace("  – 跳过可选位点（本版本无此逻辑）: ", "  – Skipping optional site (not present in this release): ");
            s = s.Replace("  ✗ 未找到特征码: ", "  ✗ Pattern signature not found: ");
            s = s.Replace("  ✗ 特征码非唯一命中: ", "  ✗ Pattern signature matched multiple locations: ");
            s = s.Replace("  ✗ 位点越界: ", "  ✗ Site out of bounds: ");
            s = s.Replace("  ✗ 位点字节与期望不符: ", "  ✗ Site bytes mismatch expected value: ");
            s = s.Replace("✓ PE 结构校验通过（节区 ", "✓ PE structural validation passed (Sections: ");
            s = s.Replace(" 个，映像末尾 ", ", Image End ");
            s = s.Replace("）", ")");
            s = s.Replace("  正在执行 AOB 特征码扫描（支持版本：", "  Scanning AOB pattern signatures (Supported: ");
            s = s.Replace("）...", ")...");
            s = s.Replace("✓ AOB 扫描全部命中 ", "✓ AOB scan matched all ");
            s = s.Replace("（已补丁 ", " (Patched: ");
            s = s.Replace(" 处 / 待补丁 ", ", Pending: ");
            s = s.Replace(" 处）", ")");
            s = s.Replace("✓ 已清除 PE 数字签名目录（偏移 ", "✓ Cleared PE security directory (Offset: ");
            s = s.Replace("，原 RVA=", ", Original RVA=");
            s = s.Replace("→ PE 数字签名目录本就不存在，无需清除", "→ PE security directory does not exist, no clearing needed");
            s = s.Replace("✓ 已剥离 Authenticode 签名尾部 ", "✓ Stripped Authenticode signature overlay: ");
            s = s.Replace(" 字节（动态计算，非硬编码）", " bytes (dynamically computed)");
            s = s.Replace("✓ 已剥离映像尾部冗余数据 ", "✓ Stripped redundant overlay data: ");
            s = s.Replace(" 字节", " bytes");
            s = s.Replace("✓ 已重算 PE 校验和：", "✓ Recomputed PE checksum: ");
            s = s.Replace("（标准算法动态计算）", " (Microsoft standard algorithm)");
            s = s.Replace("★ 底层二进制补丁写入完成！共 ", "★ Binary patching completed! Total ");
            s = s.Replace(" 个位点生效。", " sites active.");
            s = s.Replace("  落盘 SHA256: ", "  Output SHA256: ");
            s = s.Replace("  落盘体积  : ", "  Output size  : ");

            // 5. 备份与还原
            s = s.Replace("✓ 已自动备份原版至: ", "✓ Created clean stock backup: ");
            s = s.Replace("→ 已有同版本官方原版备份（v", "→ Clean stock backup already exists for version v");
            s = s.Replace("），保持不动", "), preserved without changes");
            s = s.Replace("⚠ 备份版本不一致：当前 IDMan.exe = v", "⚠ Backup version mismatch: Current IDMan.exe = v");
            s = s.Replace("，现有 IDMan.exe.BAK = v", ", Existing IDMan.exe.BAK = v");
            s = s.Replace("未知", "Unknown");
            s = s.Replace("✗ 当前 IDMan.exe 并非纯净原版（已含补丁），无法作为新备份源。", "✗ Current IDMan.exe is not clean stock (already patched); cannot be used as backup source.");
            s = s.Replace("  ★ 若继续，回滚点将指向错误版本。为安全起见已中止。", "  ★ Aborted to prevent rollback point pointing to mismatched version.");
            s = s.Replace("  ★ 请先重新安装当前版本的 IDM，或手动将官方原版另存为: ", "  ★ Reinstall official IDM or manually save clean stock binary to: ");
            s = s.Replace("→ 旧版备份已归档为: ", "→ Archived legacy backup to: ");
            s = s.Replace("⚠ 旧备份归档失败（将继续覆盖）: ", "⚠ Failed to archive legacy backup (will overwrite): ");
            s = s.Replace("✓ 已更新官方原版备份至当前版本 v", "✓ Updated official stock backup to current version v");
            s = s.Replace("✗ 写入新备份失败，为安全起见中止补丁: ", "✗ Failed to write new backup, patching aborted: ");
            s = s.Replace("✓ 已自动回滚至补丁前状态", "✓ Automatically rolled back to pre-patch state");
            s = s.Replace("✓ 已自动回滚，IDMan.exe 恢复至补丁前状态", "✓ Automatically rolled back; IDMan.exe restored to pre-patch state");
            s = s.Replace("✓ 已自动回滚", "✓ Automatically rolled back");

            s = s.Replace("正在检测并强行终止后台运行的 IDMan 进程...", "Detecting and terminating background IDMan processes...");
            s = s.Replace("已成功终止 ", "Successfully terminated ");
            s = s.Replace(" 个正在运行的 IDM 进程。", " running IDM processes.");
            s = s.Replace("✗ 拒绝还原：备份版本与当前安装版本不一致！", "✗ Restoration rejected: Backup version does not match current installation!");
            s = s.Replace("    当前 IDMan.exe   = v", "    Current IDMan.exe   = v");
            s = s.Replace("    现有 IDMan.exe.BAK = v", "    Existing IDMan.exe.BAK = v");
            s = s.Replace("  ★ 直接还原会把旧版主程序覆盖到新版安装上，导致程序异常。", "  ★ Restoring will overwrite newer installation with older binary, causing runtime mismatch.");
            s = s.Replace("  ★ 请重新安装当前版本的 IDM，或手动指定正确的官方原版备份。", "  ★ Please reinstall current IDM build or specify the correct clean stock backup.");
            s = s.Replace("✓ 官方原版主程序已成功无损还原！(IDMan.exe.BAK -> IDMan.exe, v", "✓ Official stock binary restored successfully! (IDMan.exe.BAK -> IDMan.exe, v");
            s = s.Replace("还原主程序文件失败 (请确认以管理员身份运行): ", "Failed to restore executable (ensure running as Administrator): ");
            s = s.Replace("提示：未检测到官方原版备份文件 (IDMan.exe.BAK)，跳过文件覆盖。", "Notice: Official stock backup (IDMan.exe.BAK) not detected, skipping file copy.");
            s = s.Replace("✓ 已彻底抹除注册表授权登记项 (FName/Email/Serial等共 ", "✓ Completely wiped registry registration entries (total ");
            s = s.Replace(" 项)", " entries)");
            s = s.Replace("✓ 已同步解除 ACL 权限锁定并清理试用特征项 ", "✓ Unlocked ACL permissions and purged evaluation markers: ");
            s = s.Replace("✓ 注册表授权配置已彻底重置为【官方未注册原版】状态！", "✓ Registry configuration restored to official unactivated stock baseline!");
            s = s.Replace("✓ 一键还原官方操作完成。", "✓ Stock restoration completed successfully.");

            // 6. 各模式详细操作流程日志
            s = s.Replace("错误：未找到 IDMan.exe，请先确认 IDM 是否已安装。", "Error: IDMan.exe not found. Please confirm IDM is installed.");
            s = s.Replace("✓ 已同步点亮终身授权登记：授权姓名 [", "✓ Synchronized lifetime license identity: Name [");
            s = s.Replace("]，绑定邮箱 [", "], Bound Email [");
            s = s.Replace("✓ 已同步清理注册表残留假序列号与黑名单字段，关闭自动更新", "✓ Cleaned residual counterfeit serials & blacklist telemetry; disabled auto-updates");
            s = s.Replace("✓ 模式一执行完成：已彻底消除假冒序列号弹窗与防逆向看门狗拦截！", "✓ Mode 1 completed: Counterfeit serial popups and anti-reversing watchdog neutralized!");
            s = s.Replace("  共完成 ", "  Completed ");
            s = s.Replace(" 处核心校验逻辑升级（共 ", " core validation upgrades (total ");
            s = s.Replace(" 个补丁位点）", " patch sites)");
            s = s.Replace("✓ 模式一检测：IDMan.exe 已包含全部优化特征，补丁已生效，已确保终身授权身份就绪。", "✓ Mode 1 verified: IDMan.exe contains all patch signatures; lifetime entitlement active.");
            s = s.Replace("模式一执行遇到异常，详情请查看上方日志。", "Mode 1 encountered an exception; check console log for details.");

            s = s.Replace("步骤 1/4: 正在安全终止后台运行的 IDM 监控与下载进程...", "Step 1/4: Safely terminating background IDM monitoring and download processes...");
            s = s.Replace("步骤 2/4: 正在清理历史授权追踪与黑名单遥测项，同步底层驱动策略...", "Step 2/4: Cleaning historical tracking and blacklist telemetry; synchronizing driver policies...");
            s = s.Replace("✓ 已清理旧试用与过期特征项共 ", "✓ Cleaned legacy trial and expired feature markers total ");
            s = s.Replace("步骤 3/4: 触发 IDM 引擎初始化全新 30 天官方评估基线...", "Step 3/4: Triggering IDM engine to initialize fresh 30-day official evaluation baseline...");
            s = s.Replace("正在唤醒 IDM 初始化全新 30 天试用基线...", "Waking IDM to initialize fresh 30-day evaluation baseline...");
            s = s.Replace("步骤 4/4: 正在通过 Windows ACL 权限机制锁定试用策略键...", "Step 4/4: Write-protecting trial policy keys via Windows ACL permissions...");
            s = s.Replace("已解除锁定并清除旧试用特征项: ", "Unlocked and purged legacy trial marker: ");
            s = s.Replace("✓ 已通过 ACL 权限锁定试用项: ", "✓ Write-protected trial key via ACL: ");
            s = s.Replace("★ 永久冻结试用期成功！共锁定 ", "★ Trial frozen successfully! Total ");
            s = s.Replace(" 处核心 CLSID 试用时间策略键。", " critical evaluation CLSID policy keys locked.");
            s = s.Replace("✓ 运行状态：试用倒计时永久停留在剩余 30 天，无任何弹窗骚扰。", "✓ Status: Evaluation countdown permanently held at 30 days remaining with zero popups.");
            s = s.Replace("✓ 升级兼容：未修改任何二进制文件，完全兼容 IDM 官方无缝在线静默更新！", "✓ Compatibility: Zero binary modifications, fully compatible with official in-app updates!");

            s = s.Replace("登记姓名: ", "Licensee Name: ");
            s = s.Replace("绑定邮箱: ", "Bound Email: ");
            s = s.Replace("授权证书: ", "License Key: ");
            s = s.Replace("正在自动联动执行【模式一：底层深度解锁】以杜绝假冒序列号弹窗...", "Automatically coordinating Mode 1 (Rapid Deep Unlock) to prevent counterfeit serial popups...");
            s = s.Replace("✓ 成功将登记信息写入注册表 (HKCU\\Software\\DownloadManager)", "✓ Successfully wrote registration credentials to registry (HKCU\\Software\\DownloadManager)");
            s = s.Replace("  授权姓名: ", "  Licensed Name: ");
            s = s.Replace("  绑定邮箱: ", "  Bound Email: ");
            s = s.Replace("✓ 模式三执行完毕：底层免弹窗补丁与关于窗口已同步点亮！", "✓ Mode 3 completed: Low-level patch active, About dialog displays full registration!");

            s = s.Replace("✓ 官方原版主程序已同步无损恢复 (IDMan.exe.BAK -> IDMan.exe)", "✓ Official stock binary restored (IDMan.exe.BAK -> IDMan.exe)");
            s = s.Replace("已抹除 DownloadManager 残留项: ", "Erased residual DownloadManager entry: ");
            s = s.Replace("✓ 第一阶段：已抹除 DownloadManager 配置关联项 ", "✓ Phase 1: Wiped DownloadManager configuration entries: ");
            s = s.Replace("✓ 第二阶段：已解除锁定并清理 CLSID 试用策略项 ", "✓ Phase 2: Unlocked and purged CLSID evaluation policy entries: ");
            s = s.Replace("✓ 模式四执行完毕：IDM 授权与黑名单数据已彻底消除，成功恢复出厂纯净状态！", "✓ Mode 4 completed: Registration and blacklist data wiped, restored to factory baseline!");

            // 7. 快捷工具与策略交互日志
            s = s.Replace("运行状态仪表盘与系统信息已刷新完成。当前路径: ", "Dashboard status and system information refreshed. Current path: ");
            s = s.Replace("✓ 已成功手动定位 IDM 路径: ", "✓ Custom IDM path located and saved: ");
            s = s.Replace("定位 IDM 路径失败: ", "Failed to locate IDM path: ");
            s = s.Replace("已启动 IDM 应用程序。", "Started IDM application.");
            s = s.Replace("✗ 启动 IDM 失败: ", "✗ Failed to start IDM: ");
            s = s.Replace("未找到 IDMan.exe 主程序，请尝试点击【手动定位 IDM 路径】。", "IDMan.exe not found; try clicking [Custom IDM Path].");
            s = s.Replace("已成功导出 IDM 注册表配置至桌面: ", "Exported IDM registry configuration to desktop: ");
            s = s.Replace("已启动 Windows 注册表编辑器。", "Launched Windows Registry Editor.");
            s = s.Replace("已在资源管理器中打开 IDM 安装目录: ", "Opened IDM installation directory in Explorer: ");
            s = s.Replace("操作异常: ", "Operation exception: ");
            s = s.Replace("✓ 已启用自动更新屏蔽策略：CheckUpdtVM = 0 (已阻断启动自动检测与升级弹窗)", "✓ Enabled auto-update suppression policy: CheckUpdtVM = 0");
            s = s.Replace("✓ 已添加系统防火墙出站拦截规则（阻断 IDMGrHlp.exe 后台静默更新）", "✓ Added Windows Firewall outbound block rule (blocks IDMGrHlp.exe background updates)");
            s = s.Replace("✓ 已移除系统防火墙更新拦截规则: ", "✓ Removed Windows Firewall update block rule: ");
            s = s.Replace("→ 未检测到 IDMGrHlp.exe，跳过防火墙辅助拦截规则", "→ IDMGrHlp.exe not found; skipped helper firewall rule");
            s = s.Replace("⚠ 添加防火墙规则失败（需管理员权限）: ", "⚠ Failed to add firewall rule (requires Administrator): ");
            s = s.Replace("✓ 已恢复 IDM 官方自动更新检查：CheckUpdtVM = 1", "✓ Restored official IDM auto-update check: CheckUpdtVM = 1");
            s = s.Replace("更新策略设置失败: ", "Failed to set update policy: ");
            s = s.Replace("错误: 未找到系统 hosts 文件: ", "Error: System hosts file not found: ");
            s = s.Replace("✓ 已成功将 IDM 官方黑名单与验证服务器重定向至 127.0.0.1 (系统 hosts 防护已生效)", "✓ Redirected IDM verification servers to 127.0.0.1 (Hosts shield active)");
            s = s.Replace("✓ 已成功从系统 hosts 中移除 IDM 验证服务器拦截规则", "✓ Removed IDM intercept rules from system hosts");
            s = s.Replace("配置 Hosts 失败: ", "Failed to configure hosts: ");
            s = s.Replace(" (请确认以管理员特权运行)", " (ensure running with Administrator privileges)");
            s = s.Replace(" 处", " entries");

            return s;
        }

    }

}
