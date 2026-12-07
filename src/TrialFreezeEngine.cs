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
    public partial class MainWindow : Window
    {
        #region 原生 ACL 试用期永久冻结引擎 (Trial Freeze & ACL Engine)

    public static class TrialFreezeEngine
    {
        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int RtlAdjustPrivilege(int privilege, bool enable, bool currentThread, out bool enabled);

        private const int SE_TAKE_OWNERSHIP_PRIVILEGE = 9;
        private const int SE_BACKUP_PRIVILEGE = 17;
        private const int SE_RESTORE_PRIVILEGE = 18;

        public static void EnableTokenPrivileges()
        {
            try
            {
                bool prev;
                RtlAdjustPrivilege(SE_TAKE_OWNERSHIP_PRIVILEGE, true, false, out prev);
                RtlAdjustPrivilege(SE_BACKUP_PRIVILEGE, true, false, out prev);
                RtlAdjustPrivilege(SE_RESTORE_PRIVILEGE, true, false, out prev);
            }
            catch { }
        }

        private static readonly Regex GuidRegex = new Regex(
            @"^\{[A-F0-9]{8}-[A-F0-9]{4}-[A-F0-9]{4}-[A-F0-9]{4}-[A-F0-9]{12}\}$",
            RegexOptions.IgnoreCase);

        private static readonly string[] ExcludeSubKeys = new string[] {
            "LocalServer32", "InProcServer32", "InProcHandler32"
        };

        private static readonly string[] IdmValueNames = new string[] {
            "MData", "Model", "scansk", "Therad"
        };

        private static readonly SecurityIdentifier EveryoneSid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        private static readonly SecurityIdentifier AdminSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);

        private const RegistryRights DenyRights = RegistryRights.SetValue | RegistryRights.CreateSubKey | RegistryRights.Delete | RegistryRights.WriteKey;

        public static string[] GetClsidRoots()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                return new string[] {
                    @"Software\Classes\WOW6432Node\CLSID",
                    @"Software\Classes\CLSID"
                };
            }
            else
            {
                return new string[] {
                    @"Software\Classes\CLSID"
                };
            }
        }

        public static bool IsIdmClsidKey(RegistryKey parentKey, string subName)
        {
            if (string.IsNullOrEmpty(subName) || !GuidRegex.IsMatch(subName))
                return false;

            bool isLocked = false;
            try
            {
                using (RegistryKey testKey = parentKey.OpenSubKey(subName, false))
                {
                    if (testKey == null)
                    {
                        // 无法打开（已被 ACL 拒绝读取/写入），判定为锁定的试用项
                        return true;
                    }

                    string[] subKeys = testKey.GetSubKeyNames();
                    foreach (string exclude in ExcludeSubKeys)
                    {
                        if (Array.IndexOf(subKeys, exclude) >= 0)
                            return false; // 排除标准 COM 系统组件
                    }

                    // 检查 DACL 中是否已有针对 Everyone 的 Deny 规则
                    try
                    {
                        RegistrySecurity sec = testKey.GetAccessControl();
                        AuthorizationRuleCollection rules = sec.GetAccessRules(true, true, typeof(SecurityIdentifier));
                        foreach (RegistryAccessRule rule in rules)
                        {
                            if (rule.AccessControlType == AccessControlType.Deny)
                            {
                                isLocked = true;
                                break;
                            }
                        }
                    }
                    catch { }

                    if (isLocked) return true;

                    // 规则 A: 默认值为纯数字且无子项
                    object defVal = testKey.GetValue("");
                    string sDef = defVal != null ? defVal.ToString() : null;
                    if (sDef != null)
                    {
                        if (subKeys.Length == 0 && Regex.IsMatch(sDef, @"^\d+$"))
                            return true;
                        // 规则 B: 默认值含 '+' 或 '=' 且无子项
                        if (subKeys.Length == 0 && (sDef.Contains("+") || sDef.Contains("=")))
                            return true;
                    }

                    // 规则 C: 包含 Version 子项且其默认值为纯数字
                    if (subKeys.Length == 1 && string.Equals(subKeys[0], "Version", StringComparison.OrdinalIgnoreCase))
                    {
                        using (RegistryKey verKey = testKey.OpenSubKey("Version", false))
                        {
                            if (verKey != null)
                            {
                                object verVal = verKey.GetValue("");
                                if (verVal != null && Regex.IsMatch(verVal.ToString(), @"^\d+$"))
                                    return true;
                            }
                        }
                    }

                    // 规则 D: 包含 MData/Model/scansk/Therad 特征值
                    string[] valNames = testKey.GetValueNames();
                    foreach (string vn in valNames)
                    {
                        foreach (string idmVn in IdmValueNames)
                        {
                            if (string.Equals(vn, idmVn, StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                    }

                    // 规则 E: 0 值且 0 子项的幽灵空键
                    if (valNames.Length == 0 && subKeys.Length == 0)
                        return true;
                }
            }
            catch (SecurityException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
            catch { }

            return false;
        }

        public static bool LockKey(RegistryKey parentKey, string subName)
        {
            EnableTokenPrivileges();
            try
            {
                UnlockKey(parentKey, subName);

                using (RegistryKey key = parentKey.OpenSubKey(subName, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadKey))
                {
                    if (key == null) return false;
                    RegistrySecurity sec = key.GetAccessControl();
                    sec.AddAccessRule(new RegistryAccessRule(
                        EveryoneSid,
                        DenyRights,
                        InheritanceFlags.ContainerInherit,
                        PropagationFlags.None,
                        AccessControlType.Deny
                    ));
                    key.SetAccessControl(sec);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool UnlockKey(RegistryKey parentKey, string subName)
        {
            EnableTokenPrivileges();
            try
            {
                // 1. 尝试直接以 ChangePermissions 打开并移除 Deny 规则
                try
                {
                    using (RegistryKey key = parentKey.OpenSubKey(subName, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions | RegistryRights.ReadKey))
                    {
                        if (key != null)
                        {
                            RegistrySecurity sec = key.GetAccessControl();
                            sec.RemoveAccessRule(new RegistryAccessRule(
                                EveryoneSid,
                                DenyRights,
                                InheritanceFlags.ContainerInherit,
                                PropagationFlags.None,
                                AccessControlType.Deny
                            ));
                            AuthorizationRuleCollection rules = sec.GetAccessRules(true, true, typeof(SecurityIdentifier));
                            for (int i = rules.Count - 1; i >= 0; i--)
                            {
                                RegistryAccessRule r = rules[i] as RegistryAccessRule;
                                if (r != null && r.AccessControlType == AccessControlType.Deny)
                                {
                                    sec.RemoveAccessRuleSpecific(r);
                                }
                            }
                            key.SetAccessControl(sec);
                            return true;
                        }
                    }
                }
                catch { }

                // 2. 若直接打开被拒绝，尝试先获取所有权再重写 DACL
                try
                {
                    using (RegistryKey key = parentKey.OpenSubKey(subName, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.TakeOwnership))
                    {
                        if (key != null)
                        {
                            RegistrySecurity sec = new RegistrySecurity();
                            sec.SetOwner(AdminSid);
                            key.SetAccessControl(sec);
                        }
                    }
                }
                catch { }

                try
                {
                    using (RegistryKey key = parentKey.OpenSubKey(subName, RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions))
                    {
                        if (key != null)
                        {
                            RegistrySecurity sec = new RegistrySecurity();
                            sec.ResetAccessRule(new RegistryAccessRule(
                                EveryoneSid,
                                RegistryRights.FullControl,
                                InheritanceFlags.ContainerInherit,
                                PropagationFlags.None,
                                AccessControlType.Allow
                            ));
                            key.SetAccessControl(sec);
                            return true;
                        }
                    }
                }
                catch { }
            }
            catch { }
            return false;
        }

        public static void TriggerTrialInitialization(string idmDir, Action<string> logFn)
        {
            string idmExe = Path.Combine(idmDir, "IDMan.exe");
            if (!File.Exists(idmExe)) return;

            if (logFn != null) logFn("正在唤醒 IDM 初始化全新 30 天试用基线...");

            string tempFile = Path.Combine(Path.GetTempPath(), "idm_trial_probe.png");
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }

            bool probeSuccess = false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = idmExe;
                psi.Arguments = "/n /d \"https://www.internetdownloadmanager.com/images/idm_box_min.png\" /p \"" + Path.GetTempPath().TrimEnd('\\') + "\" /f idm_trial_probe.png";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;

                using (Process p = Process.Start(psi))
                {
                    for (int i = 0; i < 15; i++)
                    {
                        Thread.Sleep(200);
                        if (File.Exists(tempFile))
                        {
                            probeSuccess = true;
                            break;
                        }
                    }
                }
            }
            catch { }

            if (!probeSuccess)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = idmExe;
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    using (Process p = Process.Start(psi))
                    {
                        Thread.Sleep(1200);
                    }
                }
                catch { }
            }

            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            MainWindow.KillIDMDirect(null);
            Thread.Sleep(300);
        }

        public static int CleanAllTrialKeys(Action<string> logFn)
        {
            EnableTokenPrivileges();
            int cleanedCount = 0;
            string[] clsidRoots = GetClsidRoots();

            foreach (string rootPath in clsidRoots)
            {
                try
                {
                    using (RegistryKey clsidKey = Registry.CurrentUser.OpenSubKey(rootPath, true))
                    {
                        if (clsidKey == null) continue;
                        string[] subKeyNames = clsidKey.GetSubKeyNames();
                        foreach (string subName in subKeyNames)
                        {
                            if (IsIdmClsidKey(clsidKey, subName))
                            {
                                UnlockKey(clsidKey, subName);
                                try
                                {
                                    clsidKey.DeleteSubKeyTree(subName, false);
                                    cleanedCount++;
                                    if (logFn != null) logFn("已解除锁定并清除旧试用特征项: " + subName);
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
            }
            return cleanedCount;
        }

        public static int LockAllTrialKeys(Action<string> logFn)
        {
            EnableTokenPrivileges();
            int lockedCount = 0;
            string[] clsidRoots = GetClsidRoots();

            foreach (string rootPath in clsidRoots)
            {
                try
                {
                    using (RegistryKey clsidKey = Registry.CurrentUser.OpenSubKey(rootPath, true))
                    {
                        if (clsidKey == null) continue;
                        string[] subKeyNames = clsidKey.GetSubKeyNames();
                        foreach (string subName in subKeyNames)
                        {
                            if (IsIdmClsidKey(clsidKey, subName))
                            {
                                if (LockKey(clsidKey, subName))
                                {
                                    lockedCount++;
                                    if (logFn != null) logFn("✓ 已通过 ACL 权限锁定试用项: " + subName);
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            return lockedCount;
        }

        public static bool IsTrialFrozen()
        {
            try
            {
                string[] clsidRoots = GetClsidRoots();
                foreach (string rootPath in clsidRoots)
                {
                    using (RegistryKey clsidKey = Registry.CurrentUser.OpenSubKey(rootPath, false))
                    {
                        if (clsidKey == null) continue;
                        string[] subKeyNames = clsidKey.GetSubKeyNames();
                        foreach (string subName in subKeyNames)
                        {
                            if (GuidRegex.IsMatch(subName))
                            {
                                try
                                {
                                    using (RegistryKey testKey = clsidKey.OpenSubKey(subName, false))
                                    {
                                        if (testKey != null)
                                        {
                                            RegistrySecurity sec = testKey.GetAccessControl();
                                            AuthorizationRuleCollection rules = sec.GetAccessRules(true, true, typeof(SecurityIdentifier));
                                            foreach (RegistryAccessRule rule in rules)
                                            {
                                                if (rule.AccessControlType == AccessControlType.Deny)
                                                    return true;
                                            }
                                        }
                                    }
                                }
                                catch (SecurityException)
                                {
                                    return true;
                                }
                                catch (UnauthorizedAccessException)
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }

    #endregion
    }
}
