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
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Web.Script.Serialization;

namespace IDM_Toolkit_Wpf
{
    public partial class MainWindow : Window
    {
        /// <summary>
        /// 软件内自更新：检查 GitHub Release -> 下载 -> 强制校验 SHA-256 -> 替换自身并重启。
        /// 与 UI 解耦，CLI(-checkupdate / -selfupdate) 与 GUI 共用同一实现。
        /// </summary>
        public static class SelfUpdater
        {
            public sealed class ReleaseInfo
            {
                public string Tag;
                public string ExeUrl;
                public string HashUrl;
                public string Body;
                public bool Newer;
            }

            /// <summary>带超时的 WebClient（原生 WebClient 无法设置超时）</summary>
            private sealed class TimedWebClient : WebClient
            {
                public int TimeoutMs = 25000;
                protected override WebRequest GetWebRequest(Uri address)
                {
                    WebRequest r = base.GetWebRequest(address);
                    if (r != null) r.Timeout = TimeoutMs;
                    return r;
                }
            }

            private static void ConfigureTls()
            {
                try
                {
                    ServicePointManager.SecurityProtocol =
                        (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
                }
                catch { }
            }

            public static string HttpGetText(string url)
            {
                Exception last = null;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        ConfigureTls();
                        using (TimedWebClient wc = new TimedWebClient())
                        {
                            wc.Encoding = Encoding.UTF8;
                            wc.TimeoutMs = 20000;
                            wc.Headers.Add("User-Agent", "IDM-Pro-Tool/" + NativeBinaryPatcher.AppVersion);
                            wc.Headers.Add("Accept", "application/vnd.github+json");
                            if (attempt > 0) wc.Proxy = null;   // 二次尝试绕过本机代理
                            return wc.DownloadString(url).Trim();
                        }
                    }
                    catch (Exception ex) { last = ex; }
                }
                throw last;
            }

            public static void HttpDownload(string url, string dest)
            {
                Exception last = null;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        ConfigureTls();
                        using (TimedWebClient wc = new TimedWebClient())
                        {
                            wc.TimeoutMs = 180000;
                            wc.Headers.Add("User-Agent", "IDM-Pro-Tool/" + NativeBinaryPatcher.AppVersion);
                            if (attempt > 0) wc.Proxy = null;   // 二次尝试绕过本机代理
                            wc.DownloadFile(url, dest);
                            return;
                        }
                    }
                    catch (Exception ex) { last = ex; }
                }
                throw last;
            }

            public static int[] ParseVersion(string tag)
            {
                int[] r = new int[] { 0, 0, 0 };
                if (string.IsNullOrEmpty(tag)) return r;
                string t = tag.Trim().TrimStart('v', 'V');
                string[] parts = t.Split('.');
                for (int i = 0; i < 3 && i < parts.Length; i++)
                {
                    int v = 0;
                    int.TryParse(parts[i], out v);
                    r[i] = v;
                }
                return r;
            }

            public static int CompareVersion(int[] a, int[] b)
            {
                for (int i = 0; i < 3; i++)
                    if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
                return 0;
            }

            /// <summary>使用标准 JSON 反序列化解析 GitHub Release 响应（便于单测与抗格式变化）</summary>
            public static ReleaseInfo ParseReleaseJson(string json)
            {
                if (string.IsNullOrEmpty(json)) throw new Exception("release JSON is empty");

                JavaScriptSerializer jss = new JavaScriptSerializer();
                jss.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> root = jss.Deserialize<Dictionary<string, object>>(json);
                if (root == null) throw new Exception("invalid release JSON");

                object tagObj;
                if (!root.TryGetValue("tag_name", out tagObj) || tagObj == null || string.IsNullOrEmpty(tagObj.ToString().Trim()))
                    throw new Exception("release JSON 中未找到 tag_name");

                ReleaseInfo info = new ReleaseInfo();
                info.Tag = tagObj.ToString().Trim();

                object bodyObj;
                if (root.TryGetValue("body", out bodyObj) && bodyObj != null)
                    info.Body = bodyObj.ToString();

                object assetsObj;
                if (root.TryGetValue("assets", out assetsObj) && assetsObj is System.Collections.IEnumerable && !(assetsObj is string))
                {
                    foreach (object item in (System.Collections.IEnumerable)assetsObj)
                    {
                        Dictionary<string, object> asset = item as Dictionary<string, object>;
                        if (asset == null) continue;
                        object nameObj, urlObj;
                        if (!asset.TryGetValue("name", out nameObj) || nameObj == null) continue;
                        if (!asset.TryGetValue("browser_download_url", out urlObj) || urlObj == null) continue;
                        string nm = nameObj.ToString();
                        string dlUrl = urlObj.ToString();
                        if (nm.Equals(NativeBinaryPatcher.UpdateAssetName, StringComparison.OrdinalIgnoreCase))
                            info.ExeUrl = dlUrl;
                        else if (nm.Equals(NativeBinaryPatcher.UpdateHashAssetName, StringComparison.OrdinalIgnoreCase))
                            info.HashUrl = dlUrl;
                    }
                }

                info.Newer = CompareVersion(ParseVersion(info.Tag),
                                            ParseVersion(NativeBinaryPatcher.AppVersion)) > 0;
                return info;
            }

            /// <summary>查询最新 Release；失败时返回 null 并写出 error</summary>
            public static ReleaseInfo Check(out string error)
            {
                error = null;
                try
                {
                    string json = HttpGetText(NativeBinaryPatcher.ReleaseApiUrl);
                    return ParseReleaseJson(json);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return null;
                }
            }

            /// <summary>
            /// 执行自更新：下载 -> 校验 SHA256 -> 校验 PE -> 生成带回滚保护的替换脚本 -> 启动脚本。
            /// 返回 true 时调用方应立即退出进程（脚本会等本进程退出后替换并重启）。
            /// </summary>
            public static bool Apply(ReleaseInfo info, Action<string> log, out string error)
            {
                return Apply(info, log, null, out error);
            }

            public static bool Apply(ReleaseInfo info, Action<string> log, Action<string> onStage, out string error)
            {
                error = null;
                if (info == null) { error = "release info is null"; return false; }
                if (string.IsNullOrEmpty(info.ExeUrl)) { error = "no self-update asset"; return false; }

                try
                {
                    string tmpDir = Path.Combine(Path.GetTempPath(), "IDMProToolUpdate");
                    if (Directory.Exists(tmpDir)) { try { Directory.Delete(tmpDir, true); } catch { } }
                    Directory.CreateDirectory(tmpDir);
                    string newExe = Path.Combine(tmpDir, "IDM_Pro_Tool.new.exe");

                    if (onStage != null) onStage("downloading");
                    if (log != null) log("下载: " + info.ExeUrl);
                    HttpDownload(info.ExeUrl, newExe);

                    if (onStage != null) onStage("verifying");
                    byte[] payload = File.ReadAllBytes(newExe);
                    string got = NativeBinaryPatcher.Sha256Hex(payload);
                    if (log != null) log("下载完成 " + payload.Length.ToString("N0") + " B  SHA256=" + got);

                    // ---- 强制 SHA-256 校验（fail-closed：提供 .sha256 时必须解析成功且精确一致）----
                    if (!string.IsNullOrEmpty(info.HashUrl))
                    {
                        string expectText = HttpGetText(info.HashUrl);
                        Match mh = Regex.Match(expectText, "([0-9A-Fa-f]{64})");
                        if (!mh.Success)
                        {
                            try { File.Delete(newExe); } catch { }
                            error = "invalid .sha256 asset format (no 64-hex digest found)";
                            return false;
                        }
                        string expect = mh.Groups[1].Value.ToUpperInvariant();
                        if (!string.Equals(expect, got, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(newExe); } catch { }
                            error = "SHA-256 mismatch: expected " + expect.Substring(0, 16)
                                  + " got " + got.Substring(0, 16);
                            return false;
                        }
                        if (log != null) log("✓ SHA-256 校验通过（与 .sha256 边车一致）");
                    }
                    else if (log != null)
                    {
                        log("⚠ Release 未提供 .sha256 边车文件，已跳过硬校验（请人工核对上面的 SHA256）。");
                    }

                    // 二次校验：确认是合法 PE
                    string peErr;
                    if (!PeImageUtil.IsValidImage(payload, out peErr))
                    {
                        try { File.Delete(newExe); } catch { }
                        error = "downloaded file is not a valid PE image: " + peErr;
                        return false;
                    }

                    string curExe = "";
                    try { curExe = Process.GetCurrentProcess().MainModule.FileName; } catch { }
                    if (string.IsNullOrEmpty(curExe) || !File.Exists(curExe))
                        curExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IDM_Pro_Tool.exe");

                    int pid = Process.GetCurrentProcess().Id;
                    string bat = Path.Combine(tmpDir, "apply_update.cmd");
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("@echo off");
                    sb.AppendLine("chcp 65001 >nul 2>&1");
                    sb.AppendLine("set \"TRIES=0\"");
                    sb.AppendLine(":waitloop");
                    sb.AppendLine("tasklist /FI \"PID eq " + pid + "\" /NH 2>nul | find \"" + pid + "\" >nul 2>&1");
                    sb.AppendLine("if not errorlevel 1 (");
                    sb.AppendLine("  set /a TRIES+=1");
                    sb.AppendLine("  if %TRIES% GEQ 30 exit /b 1");
                    sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
                    sb.AppendLine("  goto waitloop");
                    sb.AppendLine(")");
                    sb.AppendLine("move /y \"" + curExe + "\" \"" + curExe + ".old\" >nul 2>&1");
                    sb.AppendLine("copy /y \"" + newExe + "\" \"" + curExe + "\" >nul 2>&1");
                    sb.AppendLine("if errorlevel 1 (");
                    sb.AppendLine("  move /y \"" + curExe + ".old\" \"" + curExe + "\" >nul 2>&1");
                    sb.AppendLine("  exit /b 2");
                    sb.AppendLine(")");
                    sb.AppendLine("start \"\" \"" + curExe + "\"");
                    sb.AppendLine("ping -n 4 127.0.0.1 >nul");
                    sb.AppendLine("del /f /q \"" + curExe + ".old\" >nul 2>&1");
                    sb.AppendLine("del /f /q \"" + newExe + "\" >nul 2>&1");
                    sb.AppendLine("rmdir /s /q \"" + tmpDir + "\" >nul 2>&1");
                    sb.AppendLine("exit /b 0");
                    File.WriteAllText(bat, sb.ToString(), new UTF8Encoding(false));

                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    psi.UseShellExecute = false;
                    Process.Start(psi);

                    if (onStage != null) onStage("restart");
                    if (log != null) log("✓ 替换脚本已启动，本进程即将退出并自动重启新版本。");
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }
        }
    }
}
