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
    #region 原生二进制补丁引擎 (Native Binary Patcher) — AOB 特征码版 v3

    /// <summary>
    /// AOB（Array-Of-Bytes）特征码补丁点。
    /// 与旧版「硬编码文件偏移」的根本区别：补丁位置由特征码扫描动态确定，
    /// 因此天然支持同一补丁逻辑在不同 IDM 版本上的自动迁移，且带唯一性校验。
    /// </summary>
    public class AobPoint
    {
        public string Name;
        public byte[] SigOriginal;     // 原始态特征码
        public bool[] SigOriginalMask; // 原始态掩码（true=精确匹配, false=?? 通配符）
        public byte[] SigPatched;      // 已补丁态特征码
        public bool[] SigPatchedMask;  // 已补丁态掩码
        public int    PatchOffset;     // 补丁字节在特征码内的偏移
        public byte[] Expected;        // 期望的原始字节（冗余校验，双保险；支持 ?? 通配符）
        public bool[] ExpectedMask;    // 期望字节掩码
        public byte[] Patch;           // 写入的补丁字节
        public bool   Optional;        // 可选位点：未命中时跳过，不阻断整体写入

        public AobPoint(string name, string sigOriginalHex, string sigPatchedHex,
                        int patchOffset, string expectedHex, string patchHex)
            : this(name, sigOriginalHex, sigPatchedHex, patchOffset, expectedHex, patchHex, false)
        {
        }

        public AobPoint(string name, string sigOriginalHex, string sigPatchedHex,
                        int patchOffset, string expectedHex, string patchHex, bool optional)
        {
            this.Name        = name;
            this.SigOriginal = HexToBytesWithMask(sigOriginalHex, out this.SigOriginalMask);
            this.SigPatched  = HexToBytesWithMask(sigPatchedHex, out this.SigPatchedMask);
            this.PatchOffset = patchOffset;
            this.Expected    = HexToBytesWithMask(expectedHex, out this.ExpectedMask);
            this.Patch       = HexToBytes(patchHex);
            this.Optional    = optional;
        }

        internal static byte[] HexToBytes(string hex)
        {
            bool[] ignored;
            return HexToBytesWithMask(hex, out ignored);
        }

        internal static byte[] HexToBytesWithMask(string hex, out bool[] mask)
        {
            string clean = hex.Replace(" ", "").Replace("\t", "").Replace("\r", "").Replace("\n", "");
            int count = clean.Length / 2;
            byte[] bytes = new byte[count];
            mask = new bool[count];
            for (int i = 0; i < count; i++)
            {
                string pair = clean.Substring(i * 2, 2);
                if (pair == "??" || pair == "**")
                {
                    bytes[i] = 0;
                    mask[i] = false;
                }
                else
                {
                    bytes[i] = Convert.ToByte(pair, 16);
                    mask[i] = true;
                }
            }
            return bytes;
        }
    }



    public static class NativeBinaryPatcher
    {
                // ===== 支持范围 =====
        public const string SupportedVersions = "IDM 6.43 build 10 / build 11 (6.43.11.2) / build 11 (6.43.11.3) / build 12 (6.43.12.3) / build 15 (6.43.15.3) / build 16 (6.43.16.3) / build 18 (6.43.18.3) / build 19 (6.43.19.3) / build 20 (6.43.20.2) / build 21 (6.43.21.9)";

        // ===== 工具自身版本与自更新目标 =====
        public const string AppVersion = "1.7.1";
        public const string ProjectRepo = "angusdevgo/IDM_Pro_Tool";
        public const string UpdateAssetName = "IDM_Pro_Tool.exe";
        public const string UpdateHashAssetName = "IDM_Pro_Tool.exe.sha256";
        public const string ReleaseApiUrl = "https://api.github.com/repos/" + ProjectRepo + "/releases/latest";

        // ===== SHA-256 完整性基线 =====
        // 三列：版本标签 / 官方原版 SHA-256 / 本工具补丁产物 SHA-256
        // 用途一：前置体检时识别「这是官方原版 / 已是补丁态 / 未知新版本」。
        // 用途二：落盘后自校验，确认位点组合写出的字节与基线完全一致。
        public static readonly string[,] HashBaseline = new string[,]
        {
            {"build 10 (6.43.10.2)", "03CC62E9ADB77A380F9DC12F67CCAAEE5106F12844AA73CE32C914DDD16D607C", "727E0AEE08292E6389E0B35996FB6978F6F31B869B7E4B8D77CB39081D3B6E72"},
            {"build 11 (6.43.11.2)", "E8B0459D59A3FBAD73805FD544CC80472C1A08AAEF5B3CDBB4088C9AB9DD4E69", "B332F9558430FE3AC867D89E278540FE7398BB9FD922D0D0463AD4569AF772AF"},
            {"build 11 (6.43.11.3)", "D0993EC0BE9983D76F956B3EAFB5612F3799F3DB20AE385253A92B7CDB194C6A", "02627D244F588C1E293CF8C06CC3D2D268FDE08C6DE44F0220A340BF3AE2B0B5"},
            {"build 12 (6.43.12.3)", "7B8D9ABAF9D6441C7125F8E103A954B66F196FA5B9669E66DE95C6FA099F214E", "51088CC0E5AEB4C30BE94D92315FE96EFC7B334069EB0A809949892ADBBB71A4"},
            {"build 15 (6.43.15.3)", "279CEED9AAA646650716EE326C0D996BE4CE5DB4B252CF5B2747F4938A7CE737", "5891512A646714CE49C1C229FCAEFB8BB186058AF38C9DFB038E57AC7780CF5D"},
            {"build 16 (6.43.16.3)", "75AC33A708ABD64BA72F8BC0672509544640E40ED275BD71B587EBCBC2145285", "8F77A3E8099F191C165E7733618B3DEAA702FFFC4D392696ECDDB555A029B5EE"},
            {"build 18 (6.43.18.3)", "67D2D6AAC3E5D0660C4F0E3204F61D1A46EEEE3C29E5C49EDEB74E8F25C7E686", "DED287E0043EF3BFA41D456BAD9E498E2B5775A3486F80C27FF5FDCAF03CE954"},
            {"build 19 (6.43.19.3)", "1FDD2B36DB30F63CCC7907E91A21F7FAE3B3D48642DD972E8D4FF1C55B52543A", "2C01E7D89E7E4B98A0AC19B1A4A2A61D37655C784DF36DE90DA99FAC2B75571E"},
            {"build 20 (6.43.20.2)", "8C7DD0642C2B8D5F3E12E762B718842ED54D26AE1567AD60A02C1B4FE7E8E099", "3A809618D23408EA29D339F235783ADEFE606658E2B102773E1B4A637E56691F"},
            {"build 21 (6.43.21.9)", "72611820AB223561F9341B3E5F281B8F8B1E0491DCBDDEEB8F640C8B4C743EB9", "DC5590DCDA3105D7FF6A6C613837B252BCB8B97105AB95F1D639EFA547CA573B"},
        };

        /// <summary>按官方原版 SHA-256 反查版本标签；未知返回 null</summary>
        public static string IdentifyStockVersion(string sha256)
        {
            if (string.IsNullOrEmpty(sha256)) return null;
            for (int i = 0; i < HashBaseline.GetLength(0); i++)
                if (string.Equals(HashBaseline[i, 1], sha256, StringComparison.OrdinalIgnoreCase))
                    return HashBaseline[i, 0];
            return null;
        }

        /// <summary>按补丁产物 SHA-256 反查版本标签；未知返回 null</summary>
        public static string IdentifyPatchedVersion(string sha256)
        {
            if (string.IsNullOrEmpty(sha256)) return null;
            for (int i = 0; i < HashBaseline.GetLength(0); i++)
                if (string.Equals(HashBaseline[i, 2], sha256, StringComparison.OrdinalIgnoreCase))
                    return HashBaseline[i, 0];
            return null;
        }

        /// <summary>取某官方原版对应的补丁产物期望 SHA-256；未知返回 null</summary>
        public static string ExpectedPatchedHashForStock(string stockSha256)
        {
            if (string.IsNullOrEmpty(stockSha256)) return null;
            for (int i = 0; i < HashBaseline.GetLength(0); i++)
                if (string.Equals(HashBaseline[i, 1], stockSha256, StringComparison.OrdinalIgnoreCase))
                    return HashBaseline[i, 2];
            return null;
        }

        // ===== AOB 特征码表 =====
        // 经 IDM 6.43 build 10 / build 11 (6.43.11.2) / build 11 (6.43.11.3) /
        //        build 12 (6.43.12.3) / build 15 (6.43.15.3) / build 16 (6.43.16.3) /
        //        build 18 (6.43.18.3) / build 19 (6.43.19.3)
        // 八个版本交叉验证：15 个必需位点 + 1 个可选位点在「原始态 / 已补丁态」下均唯一命中。
        //
        // build 19 相对 build 18：.text +20,992 B（ImageEnd 0x634800 -> 0x669A00），
        // 文件体积 6,517,104 -> 6,734,704。15 个位点仍精确命中；仅位点 11
        // （过期强退逻辑）失配 —— 其后续的 `call rel32` 与 `lea [ebp+disp32]` 位移量变化，
        // 原 62 B 签名被这两个版本相关字段截断。
        // 修复：把位点 11 的签名重建为跨八版本共同稳定区的最长窗口（29 B，
        // patchOffset 由 24 改为 22），刻意避开 call rel32 与 lea disp32。
        //
        // build 21 相对 build 20：.text +424,512 B（ImageEnd 0x66A400 -> 0x6E6000），
        // 文件体积 6,737,264 -> 7,244,144 B。16 位点精确命中；仅位点 11 失配 ——
        // 只差 1 字节：旧 29 B 签名起点 `1B` 骑在 lea eax,[ebp+disp32]
        //（8D 85 30 1B 02 00）的位移尾巴上，b21 栈帧 +0x100 把 disp32
        // 由 0x21B30 变 0x21C30 → 1B->1C。
        // 修复：左边界右移到指令边界 `8D 50 01`（lea edx,[eax+1]），
        // 右边界收在 0F85 操作码之前（不含 rel32）。签名 29 -> 21 B，
        // patchOffsetInSig 22 -> 19。十版本双态唯一。
        // 教训：签名起点也必须落在指令边界上 —— 不只是尾部。
        //
        // build 18 相对 build 16：.text +24,576 B / .rdata +1,536 B / .reloc +512 B，
        // .data 与 .rsrc 原始大小不变；全部节区 VA 后移 0x6000（.text 仍从 0x1000 起始），
        // 而段内代码位移为「负向紧凑」（-0x320 ~ -0x9A0），数据段正向位移 +0x6600。
        // 关键结论：16 个位点的原始态特征码在 build 18 上「零汉明距离精确命中」，
        // 无需重新收窄签名 —— 该版本只做了代码重排与体积调整，授权判定链语义未变。
        //
        // build 16 相对 build 15 的 .text 段增长 245 KB，代码整体位移 +0x1D0 ~ +0x5E0；
        // 部分位点周边地址常量亦随之变化（如位点 1 左侧 0x69 -> 0x6D），因此特征码在
        // 六版本共同稳定区内自动收窄。所有位点已用 capstone 验证指令语义与五版本完全一致。
        //
        // 特征码取自「多版本共同稳定区」——即只有在这些版本中字节完全一致的区域
        // 才被纳入特征码，从而天然排除编译器生成的重定位指针与版本相关常量。
        // 单条签名长度上限 48 字节：足够长以防误命中，足够短以抵御未来版本代码漂移。
        // 实测印证：build 18 的代码重排幅度（-0x9A0 ~ -0x320）大于 build 16，
        // 但 48 B 上限的签名依然 16/16 精确命中，无需重新生成。
        //
        // 反面案例（build 19）：位点 11 的旧签名尾部跨越了 `call rel32` 与
        // `lea [ebp+disp32]`，这两个字段随代码位移而变，导致该位点在新版本上失配。
        // 教训：签名边界应主动止于「不随位移变化的字节」，而非被动撞上第一个差异点。
        public static readonly AobPoint[] POINTS = new AobPoint[]
        {
            new AobPoint(
                "授权分支检测 (test eax->xor eax)",
                "0085C00F851B010000C6854FF5FFFF018D8D50F5FFFFE8",
                "0033C00F851B010000C6854FF5FFFF018D8D50F5FFFFE8",
                1, "85", "33"),

            new AobPoint(
                "试用期最大值 (->mov eax,7FFFFFFF+nop)",
                "00F7D81BC083E00F83C00FA3",
                "00F7D81BC0B8FFFFFF7F90A3",
                5, "83E00F83C00F", "B8FFFFFF7F90"),

            new AobPoint(
                "假序列号弹窗 A (jz->jmp)",
                "0E0084C0742A807C2407007523C7442414FFFFFFFF8D4C2408E8",
                "0E0084C0EB2A807C2407007523C7442414FFFFFFFF8D4C2408E8",
                4, "74", "EB"),

            new AobPoint(
                "守护线程 A",
                "000064890D00000000595F5E5D5B81C4EC000000C3CCCCCC6AFF68",
                "000064890D00000000595F5E5D5B81C4EC000000C3CCCCCCC3FF68",
                24, "6A", "C3"),

            new AobPoint(
                "守护线程 B",
                "0081C470010000C3CCCCCCCC6AFF68",
                "0081C470010000C3CCCCCCCCC3FF68",
                12, "6A", "C3"),

            new AobPoint(
                "守护线程 C",
                "00595F5E5D5B83C410C20400CCCCCCCCCCCCCCCCCCCCCCCC6AFF68",
                "00595F5E5D5B83C410C20400CCCCCCCCCCCCCCCCCCCCCCCCC3FF68",
                24, "6A", "C3"),

            new AobPoint(
                "守护线程 D",
                "00B801000000C3CCCCCCCCCCCCCCCCCCCCCCCCCC6AFF68",
                "00B801000000C3CCCCCCCCCCCCCCCCCCCCCCCCCCC3FF68",
                20, "6A", "C3"),

            new AobPoint(
                "看门狗关联函数",
                "0081C41C100000C3CCCC6AFF68",
                "0081C41C100000C3CCCCC3FF68",
                10, "6A", "C3"),

            new AobPoint(
                "守护线程 E (push ebp->ret)",
                "0081C4D0010000C3CCCCCCCCCCCCCCCCCC558BEC83E4F86AFF68",
                "0081C4D0010000C3CCCCCCCCCCCCCCCCCCC38BEC83E4F86AFF68",
                17, "55", "C3"),

            new AobPoint(
                "守护线程 F",
                "8B4C240864890D00000000595E83C40CC3CCCCCCCCCCCCCC6AFF68",
                "8B4C240864890D00000000595E83C40CC3CCCCCCCCCCCCCCC3FF68",
                24, "6A", "C3"),

            new AobPoint(
                "过期强退逻辑 (0F85->90E9)",
                "8D50018D6424008A084084C975F92BC283F8020F85",
                "8D50018D6424008A084084C975F92BC283F80290E9",
                19, "0F85", "90E9"),

            new AobPoint(
                "联网验证标志位",
                "FEFFB8010000009BE9D5000000B801000000A3",
                "FEFFB8010000009BE9D5000000B800000000A3",
                14, "01", "00"),

            new AobPoint(
                "假序列号弹窗 B (jz->jmp)",
                "030084C0742A807C2407007523C7442414FFFFFFFF8D4C2408E8",
                "030084C0EB2A807C2407007523C7442414FFFFFFFF8D4C2408E8",
                4, "74", "EB"),

            new AobPoint(
                "试用状态标志 + 天数限制常量",
                "00000001000000010000001E000000",
                "0000000100000000000000FFFFFF7F",
                7, "010000001E000000", "00000000FFFFFF7F"),

            new AobPoint(
                "注册对话框抑制 (Serial缺失分支, 可选)",
                "0085C0740C8BCBE8",
                "0085C0EB0C8BCBE8",
                3, "74", "EB", true),

            new AobPoint(
                "启动自动更新定时器切断 (jne->jmp, 彻底杜绝后台更新)",
                "1F8B562052FFD785C07407C6868B02000001389E8E02000075195368E86E03006A228B462050FFD785C07407C6868E" +
                "02",
                "1F8B562052FFD785C07407C6868B02000001389E8E020000EB195368E86E03006A228B462050FFD785C07407C6868E" +
                "02",
                24, "75", "EB"),

            // ---- build 20 / b10 / b11.2：位点 15 的近跳转等价形态（可选，rel32 已通配）----
            // b11.3~b19 里编译器把该分支编成 `test eax,eax ; je +0C`（位点 15 覆盖），
            // build 20 改成了 `test eax,eax ; jne rel32`，分支方向被取反且变成近跳转：
            //   b19 @0x8E3EE: 85 C0 | 74 0C              | 8B CB E8 ...
            //   b20 @0x8EBA8: 85 C0 | 0F 85 BD 00 00 00   | 89 7D E8 ...
            // 语义等价做法：把 `test+jne`（8 字节）整体 NOP 掉 —— 分支永不跳转，
            // 必然落进原本「eax==0」才走的那段（正是位点 15 想要的结果），
            // 且不改动 EAX 的值，下游逻辑不受影响。
            // 使用 ?? 通配 jne 的 4 字节 rel32，彻底解除版本钉死风险。
            new AobPoint(
                "注册对话框抑制 (b20 近跳转形态, 可选)",
                "85C00F85????????" +
                "897DE88D55E8528D85E001000050",
                "9090909090909090" +
                "897DE88D55E8528D85E001000050",
                0, "85C00F85????????", "9090909090909090", true),

        };

        // 向后兼容：旧代码引用的 RulesCount
        public static int RulesCount { get { return POINTS.Length; } }

        /// <summary>AOB 扫描命中结果</summary>
        public sealed class AobHit
        {
            public AobPoint Point;
            public int      SiteOffset;      // 补丁字节在文件中的绝对偏移
            public bool     AlreadyPatched;  // 是否已处于补丁状态
        }

        public static int IndexOf(byte[] hay, byte[] needle, bool[] mask, int start)
        {
            if (hay == null || needle == null) return -1;
            int n = hay.Length, m = needle.Length;
            if (m == 0 || m > n) return -1;
            int limit = n - m;

            // 找第一个非通配锚点字节用于快速剪枝
            int anchor = -1;
            if (mask == null) anchor = 0;
            else
            {
                for (int k = 0; k < m; k++)
                    if (mask[k]) { anchor = k; break; }
            }

            if (anchor < 0) return Math.Max(0, start) <= limit ? Math.Max(0, start) : -1;
            byte anchorByte = needle[anchor];

            for (int i = Math.Max(0, start); i <= limit; i++)
            {
                if (hay[i + anchor] != anchorByte) continue;
                int j = 0;
                while (j < m && ((mask != null && !mask[j]) || hay[i + j] == needle[j])) j++;
                if (j == m) return i;
            }
            return -1;
        }

        private static int IndexOf(byte[] hay, byte[] needle, bool[] mask) { return IndexOf(hay, needle, mask, 0); }

        /// <summary>
        /// AOB 全表扫描。返回 true 表示全部位点均已「唯一命中」。
        /// 定位策略：先找已补丁态特征码（幂等支持），再找原始态特征码并校验唯一性。
        /// </summary>
        public static bool ScanAll(byte[] data, Action<string> logFn, out AobHit[] hits)
        {
            hits = new AobHit[POINTS.Length];
            int resolved   = 0;   // 已处理位点数（含可选跳过）
            int required   = 0;   // 必需位点总数
            int requiredOk = 0;   // 必需位点已解决数

            for (int i = 0; i < POINTS.Length; i++)
                if (!POINTS[i].Optional) required++;

            for (int i = 0; i < POINTS.Length; i++)
            {
                AobPoint p = POINTS[i];
                int op = IndexOf(data, p.SigPatched, p.SigPatchedMask);
                int oo = IndexOf(data, p.SigOriginal, p.SigOriginalMask);

                // 情况 1：已是补丁状态（幂等）
                if (op >= 0 && oo < 0)
                {
                    AobHit h = new AobHit();
                    h.Point = p;
                    h.SiteOffset = op + p.PatchOffset;
                    h.AlreadyPatched = true;
                    hits[i] = h;
                    resolved++;
                    if (!p.Optional) requiredOk++;
                    continue;
                }

                // 情况 2：找不到原始特征码
                if (oo < 0)
                {
                    if (p.Optional)
                    {
                        // 可选位点：本版本不含此对抗逻辑，跳过即可，不阻断整体写入
                        if (logFn != null) logFn("  – 跳过可选位点（本版本无此逻辑）: " + p.Name);
                        resolved++;
                        continue;
                    }
                    if (logFn != null) logFn("  ✗ 未找到特征码: " + p.Name);
                    continue;
                }

                // 情况 3：特征码必须唯一
                if (IndexOf(data, p.SigOriginal, p.SigOriginalMask, oo + 1) >= 0)
                {
                    if (logFn != null) logFn("  ✗ 特征码非唯一命中: " + p.Name);
                    continue;
                }

                // 冗余校验：位点字节必须与期望一致（支持 ?? 通配掩码）
                int site = oo + p.PatchOffset;
                if (site < 0 || site + p.Expected.Length > data.Length)
                {
                    if (logFn != null) logFn("  ✗ 位点越界: " + p.Name);
                    continue;
                }
                bool ok = true;
                for (int k = 0; k < p.Expected.Length; k++)
                    if ((p.ExpectedMask == null || p.ExpectedMask[k]) && data[site + k] != p.Expected[k]) { ok = false; break; }
                if (!ok)
                {
                    if (logFn != null) logFn("  ✗ 位点字节与期望不符: " + p.Name);
                    continue;
                }

                AobHit h2 = new AobHit();
                h2.Point = p;
                h2.SiteOffset = site;
                h2.AlreadyPatched = false;
                hits[i] = h2;
                resolved++;
                if (!p.Optional) requiredOk++;
            }

            return requiredOk == required;
        }

        /// <summary>
        /// 补丁前置体检。返回 false 时严禁写入任何字节。
        /// 两道门禁：① PE 结构完整性  ② AOB 特征码全表唯一命中
        /// </summary>
        public static bool PreflightCheck(string targetExe, Action<string> logFn,
                                          out byte[] data, out PeInfo pe, out AobHit[] hits)
        {
            data = null; pe = null; hits = null;

            if (!File.Exists(targetExe)) { logFn("✗ 未找到目标文件: " + targetExe); return false; }

            try { data = File.ReadAllBytes(targetExe); }
            catch (Exception ex) { logFn("✗ 读取文件失败: " + ex.Message); return false; }

            if (data.Length == 0)
            {
                logFn("✗ 目标文件长度为 0 字节（极可能已被安全软件查杀/隔离）。");
                return false;
            }

            // ---- 门禁 1：PE 结构完整性 ----
            string peErr;
            if (!PeImageUtil.TryParse(data, out pe, out peErr))
            {
                logFn("✗ PE 结构校验失败：" + peErr);
                logFn("  该 IDMan.exe 当前已不是合法的可执行映像，严禁继续打补丁。");
                logFn("  ★ 请使用【一键还原官方原版】从 IDMan.exe.BAK 恢复后再重试。");
                return false;
            }
            logFn("✓ PE 结构校验通过（节区 " + pe.SectionCount + " 个，映像末尾 0x" + pe.ImageEnd.ToString("X") + "）");

            // ---- 门禁 0：SHA-256 指纹识别（先认清手里是什么，再谈补丁）----
            string fileSha = Sha256Hex(data);
            string stockVer = IdentifyStockVersion(fileSha);
            string patchedVer = IdentifyPatchedVersion(fileSha);
            if (stockVer != null)
                logFn("✓ SHA-256 指纹匹配官方原版：" + stockVer + "  [" + fileSha.Substring(0, 16) + "…]");
            else if (patchedVer != null)
                logFn("✓ SHA-256 指纹匹配本工具补丁态：" + patchedVer + "  [" + fileSha.Substring(0, 16) + "…]");
            else
                logFn("⚠ SHA-256 未收录（" + fileSha.Substring(0, 16) + "…）—— 可能是官方新版本，建议先做零级预检。");

            // ---- 门禁 2：AOB 特征码扫描 ----
            logFn("  正在执行 AOB 特征码扫描（支持版本：" + SupportedVersions + "）...");
            if (!ScanAll(data, logFn, out hits))
            {
                int got = 0;
                if (hits != null) foreach (AobHit h in hits) if (h != null) got++;
                logFn("✗ 特征码扫描未完全命中（" + got + "/" + POINTS.Length + "）。");
                logFn("  本工具特征码仅适配 " + SupportedVersions + "。");
                logFn("  ★ 为避免损坏程序，已中止二进制补丁，未写入任何字节。");
                logFn("  ★ 建议改用【模式二：永久冻结试用期】或【模式三：个性化授权登记】。");
                return false;
            }

            int already = 0, skipped = 0;
            foreach (AobHit h in hits)
            {
                if (h == null) { skipped++; continue; }   // 可选位点：本版本不含此逻辑
                if (h.AlreadyPatched) already++;
            }
            int total = POINTS.Length - skipped;
            logFn("✓ AOB 扫描全部命中 " + total + "/" + total
                + "（已补丁 " + already + " 处 / 待补丁 " + (total - already) + " 处）"
                + (skipped > 0 ? "，可选位点跳过 " + skipped + " 处（本版本无此逻辑）" : ""));
            return true;
        }

        public static bool ApplyPatch(string targetExe, bool backup, Action<string> logFn, out int appliedCount)
        {
            appliedCount = 0;
            byte[] data; PeInfo pe; AobHit[] hits;

            logFn("──────── 二进制补丁引擎 (AOB 特征码版 v3) ────────");

            if (!PreflightCheck(targetExe, logFn, out data, out pe, out hits))
                return false;

            // ---- 备份管理（版本感知：防止 IDM 升级后沿用旧版备份，导致回滚点错版）----
            string bakPath = targetExe + ".BAK";
            if (backup)
            {
                if (!EnsureFreshBackup(targetExe, hits, logFn, bakPath))
                    return false;
            }

            // ---- 本次运行的回滚点 ----
            string rollbackPath = targetExe + ".rollback.tmp";
            try { File.Copy(targetExe, rollbackPath, true); }
            catch (Exception ex) { logFn("✗ 无法创建回滚点，为安全起见中止补丁: " + ex.Message); return false; }

            try
            {
                // ---- 写入代码段补丁 ----
                foreach (AobHit h in hits)
                {
                    if (h == null) continue;   // 可选位点：本版本无此逻辑，直接跳过
                    AobPoint p = h.Point;
                    if (h.AlreadyPatched)
                    {
                        logFn("→ 已处于补丁状态，跳过: " + p.Name);
                        appliedCount++;
                        continue;
                    }
                    for (int i = 0; i < p.Patch.Length; i++) data[h.SiteOffset + i] = p.Patch[i];
                    appliedCount++;
                    logFn("✓ 补丁写入 [0x" + h.SiteOffset.ToString("X") + "]: " + p.Name);
                }

                // ---- PE 头修正：动态定位，版本无关 ----
                if (pe.SecurityDirOffset >= 0 && (pe.SecurityRva != 0 || pe.SecuritySize != 0))
                {
                    int so = pe.SecurityDirOffset;
                    for (int i = 0; i < 8; i++) data[so + i] = 0;
                    logFn("✓ 已清除 PE 数字签名目录（偏移 0x" + so.ToString("X") + "，原 RVA=0x" + pe.SecurityRva.ToString("X") + "）");
                }
                else
                {
                    logFn("→ PE 数字签名目录本就不存在，无需清除");
                }

                // ---- 安全截断：只剥离「超出节区表所描述映像末尾」的 Authenticode 尾部 ----
                long overlay = (long)data.Length - pe.ImageEnd;
                if (overlay > 0)
                {
                    long declaredSig = pe.SecuritySize;
                    if (declaredSig > 0 && overlay == declaredSig)
                    {
                        Array.Resize(ref data, (int)pe.ImageEnd);
                        logFn("✓ 已剥离 Authenticode 签名尾部 " + overlay.ToString("N0") + " 字节（动态计算，非硬编码）");
                    }
                    else if (overlay < 1024 * 1024)
                    {
                        Array.Resize(ref data, (int)pe.ImageEnd);
                        logFn("✓ 已剥离映像尾部冗余数据 " + overlay.ToString("N0") + " 字节");
                    }
                    else
                    {
                        logFn("→ 检测到 " + overlay.ToString("N0") + " 字节非签名尾部数据，为安全起见保留不截断");
                    }
                }

                // ---- 重算 PE 校验和（必须放在「全部补丁 + 截断」之后）----
                uint newSum = PeImageUtil.ComputeChecksum(data, pe.CheckSumOffset);
                uint oldSum = (uint)(data[pe.CheckSumOffset] | (data[pe.CheckSumOffset + 1] << 8)
                                   | (data[pe.CheckSumOffset + 2] << 16) | (data[pe.CheckSumOffset + 3] << 24));
                data[pe.CheckSumOffset]     = (byte)(newSum & 0xFF);
                data[pe.CheckSumOffset + 1] = (byte)((newSum >> 8) & 0xFF);
                data[pe.CheckSumOffset + 2] = (byte)((newSum >> 16) & 0xFF);
                data[pe.CheckSumOffset + 3] = (byte)((newSum >> 24) & 0xFF);
                logFn("✓ 已重算 PE 校验和：0x" + oldSum.ToString("X8") + " → 0x" + newSum.ToString("X8")
                    + "（标准算法动态计算）");

                // ---- 写入前 PE 终检 ----
                string vErr;
                if (!PeImageUtil.IsValidImage(data, out vErr))
                {
                    logFn("✗ 补丁后 PE 自检失败（" + vErr + "），已放弃写入。");
                    return false;
                }

                // ---- 原子写入 ----
                string tmpPath = targetExe + ".new.tmp";
                try
                {
                    File.WriteAllBytes(tmpPath, data);
                    File.Copy(tmpPath, targetExe, true);
                }
                catch (Exception ex)
                {
                    logFn("✗ 写入补丁文件失败（请确认以管理员身份运行）: " + ex.Message);
                    try { File.Copy(rollbackPath, targetExe, true); logFn("✓ 已自动回滚至补丁前状态"); } catch { }
                    return false;
                }
                finally
                {
                    try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                }

                // ---- 落盘后终检 + 失败自动回滚 ----
                byte[] verify;
                try { verify = File.ReadAllBytes(targetExe); }
                catch (Exception ex)
                {
                    logFn("✗ 落盘复读失败: " + ex.Message);
                    try { File.Copy(rollbackPath, targetExe, true); logFn("✓ 已自动回滚"); } catch { }
                    return false;
                }

                string postErr;
                if (!PeImageUtil.IsValidImage(verify, out postErr))
                {
                    logFn("✗ 落盘后 PE 校验失败（" + postErr + "），正在自动回滚...");
                    try { File.Copy(rollbackPath, targetExe, true); logFn("✓ 已自动回滚，IDMan.exe 恢复至补丁前状态"); }
                    catch (Exception ex) { logFn("✗ 回滚失败，请手动使用【一键还原官方原版】: " + ex.Message); }
                    return false;
                }

                string hashStr = Sha256Hex(verify);
                logFn("★ 底层二进制补丁写入完成！共 " + appliedCount + "/" + POINTS.Length + " 个位点生效。");
                logFn("  落盘 SHA256: " + hashStr);
                logFn("  落盘体积  : " + verify.Length.ToString("N0") + " 字节");

                // 与内置基线比对：位点组合写出的字节应当逐字节可复现
                string selfVer = IdentifyPatchedVersion(hashStr);
                if (selfVer != null)
                    logFn("  ✓ SHA-256 自校验通过：与 " + selfVer + " 基线逐字节一致。");
                else
                    logFn("  ⚠ SHA-256 自校验未命中内置基线（新版本或位点组合变化，可忽略）。");

                return true;
            }
            finally
            {
                try { if (File.Exists(rollbackPath)) File.Delete(rollbackPath); } catch { }
            }
        }

        public static string Sha256Hex(byte[] data)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        /// <summary>读取文件版本号（失败返回空串）</summary>
        public static string GetFileVersionSafe(string path)
        {
            try
            {
                if (!File.Exists(path)) return "";
                FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(path);
                return (fvi == null || string.IsNullOrEmpty(fvi.FileVersion)) ? "" : fvi.FileVersion.Trim();
            }
            catch { return ""; }
        }

        /// <summary>
        /// 备份管理（版本感知）。
        /// 关键场景：用户升级 IDM 后，旧的 IDMan.exe.BAK 仍是上一版本的官方原版。
        /// 若直接沿用，回滚点与「一键还原」都会指向错误的版本（b10 主程序 + b11 依赖库）。
        /// 策略：
        ///   1) BAK 不存在            -> 直接备份
        ///   2) BAK 版本 == 当前版本  -> 保持不变
        ///   3) BAK 版本 != 当前版本：
        ///        a) 当前文件为纯净原版（全部位点处于原始态）-> 归档旧备份，写入新备份
        ///        b) 当前文件已含补丁  -> 无法作为备份源，拒绝继续（避免污染备份）
        /// </summary>
        private static bool EnsureFreshBackup(string targetExe, AobHit[] hits,
                                              Action<string> logFn, string bakPath)
        {
            if (!File.Exists(bakPath))
            {
                try { File.Copy(targetExe, bakPath); logFn("✓ 已自动备份原版至: " + bakPath); }
                catch (Exception ex) { logFn("✗ 备份失败，为安全起见中止补丁: " + ex.Message); return false; }
                return true;
            }

            string curVer = GetFileVersionSafe(targetExe);
            string bakVer = GetFileVersionSafe(bakPath);

            if (!string.IsNullOrEmpty(curVer) && curVer == bakVer)
            {
                logFn("→ 已有同版本官方原版备份（v" + curVer + "），保持不动");
                return true;
            }

            logFn("⚠ 备份版本不一致：当前 IDMan.exe = v" + (curVer.Length == 0 ? "未知" : curVer)
                + "，现有 IDMan.exe.BAK = v" + (bakVer.Length == 0 ? "未知" : bakVer));

            bool pristine = true;
            foreach (AobHit h in hits) if (h != null && h.AlreadyPatched) { pristine = false; break; }

            if (!pristine)
            {
                logFn("✗ 当前 IDMan.exe 并非纯净原版（已含补丁），无法作为新备份源。");
                logFn("  ★ 若继续，回滚点将指向错误版本。为安全起见已中止。");
                logFn("  ★ 请先重新安装当前版本的 IDM，或手动将官方原版另存为: " + bakPath);
                return false;
            }

            // 归档旧备份，避免覆盖丢失
            string stamp = (bakVer.Length == 0) ? "unknown" : bakVer.Replace(", ", ".").Replace(" ", "");
            string archived = bakPath + "." + stamp;
            try
            {
                if (File.Exists(archived)) File.Delete(archived);
                File.Move(bakPath, archived);
                logFn("→ 旧版备份已归档为: " + Path.GetFileName(archived));
            }
            catch (Exception ex)
            {
                logFn("⚠ 旧备份归档失败（将继续覆盖）: " + ex.Message);
            }

            try
            {
                File.Copy(targetExe, bakPath, true);
                logFn("✓ 已更新官方原版备份至当前版本 v" + curVer + ": " + bakPath);
            }
            catch (Exception ex) { logFn("✗ 写入新备份失败，为安全起见中止补丁: " + ex.Message); return false; }

            return true;
        }

        /// <summary>启动前体检：返回 null 表示健康，否则返回人类可读的故障描述</summary>
        public static string DiagnoseExecutable(string exePath)
        {
            try
            {
                if (!File.Exists(exePath)) return I18n.T("Diag.NotFound");
                FileInfo fi = new FileInfo(exePath);
                if (fi.Length == 0) return I18n.T("Diag.ZeroBytes");
                byte[] d = File.ReadAllBytes(exePath);
                string err;
                if (!PeImageUtil.IsValidImage(d, out err)) return err;
                return null;
            }
            catch (Exception ex) { return I18n.T("Diag.ReadFailed", ex.Message); }
        }
    }

    #endregion
    }
}
