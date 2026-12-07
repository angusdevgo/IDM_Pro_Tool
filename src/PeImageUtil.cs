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
    public sealed class PeInfo
    {
        public int  OptionalHeaderOffset;
        public int  SectionTableOffset;
        public int  SectionCount;
        public int  CheckSumOffset;       // 可选头 + 0x40
        public int  SecurityDirOffset;    // 数据目录[4] 的文件偏移，-1 表示不存在
        public int  SecurityRva;
        public int  SecuritySize;
        public long ImageEnd;             // max(节区 RawPtr + RawSize) —— 真实映像末尾
        public bool IsPe32Plus;
    }

    /// <summary>PE 解析 / 完整性校验工具（版本无关，一切偏移动态计算）</summary>
    public static class PeImageUtil
    {
        private static int RdU16(byte[] d, int o) { return d[o] | (d[o + 1] << 8); }
        private static int RdI32(byte[] d, int o) { return d[o] | (d[o + 1] << 8) | (d[o + 2] << 16) | (d[o + 3] << 24); }

        public static bool TryParse(byte[] d, out PeInfo info, out string error)
        {
            info = null; error = null;

            if (d == null || d.Length < 0x200) { error = I18n.T("Pe.TooSmall"); return false; }
            if (d[0] != 0x4D || d[1] != 0x5A) { error = I18n.T("Pe.MissingMZ"); return false; }

            int lfanew = RdI32(d, 0x3C);
            if (lfanew <= 0 || lfanew + 0x18 > d.Length) { error = I18n.T("Pe.BadLfanew"); return false; }
            if (d[lfanew] != 0x50 || d[lfanew + 1] != 0x45 || d[lfanew + 2] != 0 || d[lfanew + 3] != 0)
            { error = I18n.T("Pe.MissingPE"); return false; }

            int coff = lfanew + 4;
            if (coff + 20 > d.Length) { error = I18n.T("Pe.BadCoff"); return false; }
            int nsec  = RdU16(d, coff + 2);
            int optsz = RdU16(d, coff + 16);
            int opt   = coff + 20;

            if (nsec <= 0 || nsec > 96) { error = I18n.T("Pe.BadNsec", nsec); return false; }
            if (optsz < 0xE0 || opt + optsz > d.Length) { error = I18n.T("Pe.BadOptSz", optsz); return false; }

            int magic = RdU16(d, opt);
            bool plus = (magic == 0x20B);
            if (magic != 0x10B && magic != 0x20B)
            { error = I18n.T("Pe.BadMagic", magic.ToString("X")); return false; }

            int secTab = opt + optsz;
            if ((long)secTab + (long)nsec * 40 > d.Length) { error = I18n.T("Pe.BadSecTab"); return false; }

            long imgEnd = 0;
            for (int i = 0; i < nsec; i++)
            {
                int o = secTab + i * 40;
                int rawSize = RdI32(d, o + 16);
                int rawPtr  = RdI32(d, o + 20);
                if (rawSize < 0 || rawPtr < 0) { error = I18n.T("Pe.BadSecHeader", i); return false; }
                long end = (long)rawPtr + (long)rawSize;
                if (end > d.Length)
                {
                    string nm = Encoding.ASCII.GetString(d, o, 8).TrimEnd('\0', ' ');
                    error = I18n.T("Pe.SecOutOfFile", nm, end.ToString("N0"), d.Length.ToString("N0"));
                    return false;
                }
                if (end > imgEnd) imgEnd = end;
            }

            PeInfo pi = new PeInfo();
            pi.OptionalHeaderOffset = opt;
            pi.SectionTableOffset   = secTab;
            pi.SectionCount         = nsec;
            pi.IsPe32Plus           = plus;
            pi.ImageEnd             = imgEnd;
            pi.CheckSumOffset       = opt + 0x40;

            int nddOff = opt + (plus ? 0x6C : 0x5C);
            int ddOff  = opt + (plus ? 0x70 : 0x60);
            int ndd    = RdI32(d, nddOff);
            if (ndd > 4 && ddOff + 5 * 8 <= opt + optsz)
            {
                pi.SecurityDirOffset = ddOff + 4 * 8;
                pi.SecurityRva       = RdI32(d, pi.SecurityDirOffset);
                pi.SecuritySize      = RdI32(d, pi.SecurityDirOffset + 4);
            }
            else
            {
                pi.SecurityDirOffset = -1;
                pi.SecurityRva       = 0;
                pi.SecuritySize      = 0;
            }

            info = pi;
            return true;
        }

        /// <summary>仅做合法性判定（用于打补丁前 / 启动前的快速体检）</summary>
        public static bool IsValidImage(byte[] d, out string error)
        {
            PeInfo pi;
            return TryParse(d, out pi, out error);
        }

        /// <summary>
        /// 标准 PE 映像校验和（与 MS CheckSumMappedFile 同款算法）。
        /// 计算时把校验和字段本身视为 0。
        /// </summary>
        public static uint ComputeChecksum(byte[] data, int checksumFieldOffset)
        {
            long sum = 0;
            int n = data.Length;

            for (int i = 0; i + 1 < n; i += 2)
            {
                int word;
                if (i >= checksumFieldOffset && i < checksumFieldOffset + 4) word = 0;
                else word = data[i] | (data[i + 1] << 8);

                sum += word;
                sum = (sum & 0xFFFF) + (sum >> 16);
            }

            if ((n & 1) != 0)
            {
                sum += data[n - 1];
                sum = (sum & 0xFFFF) + (sum >> 16);
            }

            while (sum > 0xFFFF) sum = (sum & 0xFFFF) + (sum >> 16);
            return (uint)((sum + n) & 0xFFFFFFFFL);
        }
    }
    }
}
