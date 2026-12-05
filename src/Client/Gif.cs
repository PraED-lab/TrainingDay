using System;
using UnityEngine;
namespace PraEDLab.TrainingDay
{
    static class GifDecoder
    {
        internal static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Color32[], float>> Decode(byte[] b, out int W, out int H)
        {
            var res = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Color32[], float>>();
            int p = 6; W = b[p] | b[p + 1] << 8; H = b[p + 2] | b[p + 3] << 8; int flags = b[p + 4]; int bgIdx = b[p + 5]; p += 7;
            Color32[] gct = null;
            if ((flags & 0x80) != 0) { int n = 1 << ((flags & 7) + 1); gct = ReadCT(b, p, n); p += n * 3; }
            var canvas = new Color32[W * H]; Color32[] saved = null;
            int delay = 10, trans = -1, disposal = 0;
            while (p < b.Length)
            {
                int blk = b[p++];
                if (blk == 0x3B) break;
                if (blk == 0x21)
                {
                    int lab = b[p++];
                    if (lab == 0xF9 && b[p] >= 4) { int pf = b[p + 1]; disposal = (pf >> 2) & 7; delay = b[p + 2] | b[p + 3] << 8; trans = (pf & 1) != 0 ? b[p + 4] : -1; }
                    while (p < b.Length) { int sz = b[p++]; if (sz == 0) break; p += sz; }
                    continue;
                }
                if (blk != 0x2C) break;
                int fx = b[p] | b[p + 1] << 8, fy = b[p + 2] | b[p + 3] << 8, fw = b[p + 4] | b[p + 5] << 8, fh = b[p + 6] | b[p + 7] << 8, ff = b[p + 8]; p += 9;
                var ct = gct;
                if ((ff & 0x80) != 0) { int n = 1 << ((ff & 7) + 1); ct = ReadCT(b, p, n); p += n * 3; }
                bool inter = (ff & 0x40) != 0;
                int minCode = b[p++];
                var data = new System.Collections.Generic.List<byte>();
                while (p < b.Length) { int sz = b[p++]; if (sz == 0) break; for (int k = 0; k < sz && p + k < b.Length; k++) data.Add(b[p + k]); p += sz; }
                var idx = Lzw(data, minCode, fw * fh);
                if (disposal == 3) saved = (Color32[])canvas.Clone();
                if (ct != null)
                {
                    int row = 0, pass = 0, inc = 8;
                    for (int y = 0; y < fh; y++)
                    {
                        int ry = y;
                        if (inter) { ry = row; row += inc; while (row >= fh && pass < 3) { pass++; row = pass == 1 ? 4 : pass == 2 ? 2 : 1; inc = pass == 1 ? 8 : pass == 2 ? 4 : 2; } }
                        int cy = fy + ry; if (cy < 0 || cy >= H) continue;
                        for (int x = 0; x < fw; x++)
                        {
                            int cx = fx + x; if (cx < 0 || cx >= W) continue;
                            int k = y * fw + x; if (k >= idx.Length) continue;
                            int ci = idx[k]; if (ci == trans || ci >= ct.Length) continue;
                            canvas[(H - 1 - cy) * W + cx] = ct[ci];   // GIF : haut en bas ; Unity : bas en haut
                        }
                    }
                }
                res.Add(new System.Collections.Generic.KeyValuePair<Color32[], float>((Color32[])canvas.Clone(), (delay <= 1 ? 10 : delay) / 100f));
                if (disposal == 2)
                {
                    var bg = trans >= 0 ? new Color32(0, 0, 0, 0) : gct != null && bgIdx < gct.Length ? gct[bgIdx] : new Color32(0, 0, 0, 255);
                    for (int y = fy; y < fy + fh && y < H; y++) for (int x = fx; x < fx + fw && x < W; x++) canvas[(H - 1 - y) * W + x] = bg;
                }
                else if (disposal == 3 && saved != null) canvas = saved;
                trans = -1; disposal = 0; delay = 10;
                if (res.Count >= 300) break;
            }
            return res;
        }
        static Color32[] ReadCT(byte[] b, int p, int n) { var c = new Color32[n]; for (int i = 0; i < n; i++) c[i] = new Color32(b[p + i * 3], b[p + i * 3 + 1], b[p + i * 3 + 2], 255); return c; }
        static int[] Lzw(System.Collections.Generic.List<byte> data, int minCode, int count)
        {
            var outp = new int[count]; int op = 0;
            int clear = 1 << minCode, eoi = clear + 1, size = minCode + 1, next = eoi + 1;
            var prefix = new int[4096]; var suffix = new byte[4096]; var stack = new byte[4097];
            for (int i = 0; i < clear; i++) { prefix[i] = -1; suffix[i] = (byte)i; }
            int old = -1, first = 0, bits = 0, acc = 0, dp = 0;
            while (op < count)
            {
                while (bits < size) { if (dp >= data.Count) return outp; acc |= data[dp++] << bits; bits += 8; }
                int code = acc & ((1 << size) - 1); acc >>= size; bits -= size;
                if (code == clear) { size = minCode + 1; next = eoi + 1; old = -1; continue; }
                if (code == eoi) break;
                if (old == -1) { if (code >= clear) break; outp[op++] = code; old = code; first = code; continue; }
                int c = code, sp = 0;
                if (code >= next) { stack[sp++] = (byte)first; c = old; }
                while (c >= clear && sp < 4096) { stack[sp++] = suffix[c]; c = prefix[c]; }
                first = c; stack[sp++] = (byte)c;
                while (sp > 0 && op < count) outp[op++] = stack[--sp];
                if (next < 4096) { prefix[next] = old; suffix[next] = (byte)first; next++; if (next == (1 << size) && size < 12) size++; }
                old = code;
            }
            return outp;
        }
    }
}
