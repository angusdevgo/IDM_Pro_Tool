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
using System.Diagnostics;
using System.Windows;

namespace IDM_Toolkit_Wpf
{
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 系统层后台更新拦截器（可逆）：
        /// 位点 16 仅切断 IDMan.exe 启动时的更新定时器，无法阻断后台调度触发的静默升级。
        /// 本模块通过 Windows 防火墙出站规则拦截 IDM 辅助更新进程（IDMGrHlp.exe），
        /// 不影响 IDMan.exe 的正常下载流量，且支持一键无损恢复。
        /// </summary>
        public static class UpdateBlocker
        {
            public const string FirewallRuleName = "IDM_Pro_Tool_Block_AutoUpdate";

            private static int RunNetsh(string args, out string output)
            {
                output = "";
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("netsh.exe", args);
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    using (Process p = Process.Start(psi))
                    {
                        output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                        p.WaitForExit(10000);
                        return p.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    output = ex.Message;
                    return -1;
                }
            }

            /// <summary>查询防火墙出站拦截规则是否已存在</summary>
            public static bool IsFirewallRuleActive()
            {
                string output;
                int code = RunNetsh("advfirewall firewall show rule name=\"" + FirewallRuleName + "\"", out output);
                return code == 0 && output.IndexOf(FirewallRuleName, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            /// <summary>添加或移除 IDMGrHlp.exe 防火墙出站拦截规则</summary>
            public static bool SetFirewallBlock(string idmDir, bool block, Action<string> logFn)
            {
                string outMsg;
                // 先清理旧规则，保证幂等
                RunNetsh("advfirewall firewall delete rule name=\"" + FirewallRuleName + "\"", out outMsg);

                if (!block)
                {
                    if (logFn != null) logFn("✓ 已移除系统防火墙更新拦截规则: " + FirewallRuleName);
                    return true;
                }

                string helperExe = Path.Combine(idmDir, "IDMGrHlp.exe");
                if (!File.Exists(helperExe))
                {
                    if (logFn != null) logFn("→ 未检测到 IDMGrHlp.exe，跳过防火墙辅助拦截规则");
                    return true;
                }

                int code = RunNetsh(
                    "advfirewall firewall add rule name=\"" + FirewallRuleName + "\" dir=out action=block program=\"" + helperExe + "\" enable=yes",
                    out outMsg);
                if (code == 0)
                {
                    if (logFn != null) logFn("✓ 已添加系统防火墙出站拦截规则（阻断 IDMGrHlp.exe 后台静默更新）");
                    return true;
                }
                if (logFn != null) logFn("⚠ 添加防火墙规则失败（需管理员权限）: " + outMsg.Trim());
                return false;
            }
        }
    }
}
