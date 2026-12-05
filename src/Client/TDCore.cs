using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PraEDLab.TrainingDay
{
    // ---------- ressources livrees dans la dll (images, polices, GIF) ----------
    internal static class Res
    {
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> spr = new Dictionary<string, Sprite>();
        internal static byte[] Bytes(string name)
        {
            using (var s = typeof(Res).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) { PostersPlugin.Log.LogWarning("[res] introuvable : " + name); return null; }
                var ms = new MemoryStream(); s.CopyTo(ms); return ms.ToArray();
            }
        }
        internal static Texture2D Tex(string name)
        {
            Texture2D t; if (tex.TryGetValue(name, out t) && t != null) return t;
            var b = Bytes(name); t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (b != null) ImageConversion.LoadImage(t, b, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            tex[name] = t; return t;
        }
        internal static Sprite Spr(string name)
        {
            Sprite s; if (spr.TryGetValue(name, out s) && s != null) return s;
            var t = Tex(name); s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontUnloadUnusedAsset; spr[name] = s; return s;
        }
        internal static Sprite Make(Texture2D t, Vector4 border)
        {
            t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border); s.hideFlags = HideFlags.DontUnloadUnusedAsset; return s;
        }
        static readonly Dictionary<string, KeyValuePair<Texture2D[], float[]>> gifs = new Dictionary<string, KeyValuePair<Texture2D[], float[]>>();
        internal static KeyValuePair<Texture2D[], float[]> Gif(string name)
        {
            KeyValuePair<Texture2D[], float[]> g; if (gifs.TryGetValue(name, out g)) return g;
            int w, h; var fr = GifDecoder.Decode(Bytes(name), out w, out h);
            var t = new Texture2D[fr.Count]; var d = new float[fr.Count];
            for (int i = 0; i < fr.Count; i++)
            {
                var x = new Texture2D(w, h, TextureFormat.RGBA32, false); x.SetPixels32(fr[i].Key); x.Apply(false, true);
                x.wrapMode = TextureWrapMode.Clamp; x.hideFlags = HideFlags.DontUnloadUnusedAsset; t[i] = x; d[i] = Mathf.Max(0.02f, fr[i].Value);
            }
            g = new KeyValuePair<Texture2D[], float[]>(t, d); gifs[name] = g; return g;
        }
        // ---- formes dessinees une fois ----
        static Sprite white, round14, round8, soft, vign, circle, ringSoft;
        internal static Sprite White { get { if (white == null) { var t = new Texture2D(4, 4); var c = new Color[16]; for (int i = 0; i < 16; i++) c[i] = Color.white; t.SetPixels(c); t.Apply(); white = Make(t, Vector4.zero); } return white; } }
        internal static Sprite Round(int r)
        {
            int n = r * 2 + 4; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(r - d + 0.5f)));
            }
            t.SetPixels32(px); t.Apply(false); return Make(t, new Vector4(r + 1, r + 1, r + 1, r + 1));
        }
        internal static Sprite R14 { get { if (round14 == null) round14 = Round(14); return round14; } }
        internal static Sprite R8 { get { if (round8 == null) round8 = Round(8); return round8; } }
        // ombre douce (bords flous) pour les cartes
        internal static Sprite Soft { get { if (soft == null) { int n = 128, b = 40; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Max(b - x, x - (n - 1 - b))), dy = Mathf.Max(0, Mathf.Max(b - y, y - (n - 1 - b))); float d = Mathf.Sqrt(dx * dx + dy * dy) / b; float a = Mathf.Clamp01(1 - d); px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a * a)); } t.SetPixels32(px); t.Apply(false); soft = Make(t, new Vector4(b, b, b, b)); } return soft; } }
        // degrade radial transparent au centre -> opaque au bord (comme radial-gradient(ellipse ...))
        internal static Sprite Vignette { get { if (vign == null) { int W = 256, H = 152; var t = new Texture2D(W, H, TextureFormat.RGBA32, false); var px = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float u = (x + 0.5f) / W - 0.5f, v = (1 - (y + 0.5f) / H) - 0.42f; float d = Mathf.Sqrt(u * u / 0.25f + v * v / (0.58f * 0.58f)) / Mathf.Sqrt(2f); float k = Mathf.Clamp01(d / 0.72f); float a = Mathf.Lerp(0.15f, 1f, k); if (d > 0.72f) a = 1f; px[y * W + x] = new Color32(7, 7, 8, (byte)(255 * a)); } t.SetPixels32(px); t.Apply(false); vign = Make(t, Vector4.zero); } return vign; } }
        internal static Sprite Circle { get { if (circle == null) { int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n]; float R = n / 2f - 1; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Sqrt((x + 0.5f - n / 2f) * (x + 0.5f - n / 2f) + (y + 0.5f - n / 2f) * (y + 0.5f - n / 2f)); px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(R - d + 0.5f))); } t.SetPixels32(px); t.Apply(false); circle = Make(t, Vector4.zero); } return circle; } }
        // halo rond flou
        internal static Sprite Glow { get { if (ringSoft == null) { int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1, d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy)); px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(1 - d, 2f))); } t.SetPixels32(px); t.Apply(false); ringSoft = Make(t, Vector4.zero); } return ringSoft; } }
        // piece de medaille brillante : radial-gradient(circle at 35% 30%, #fff8 0, couleur 35%, #1a1a1a 120%)
        static readonly Dictionary<Color, Sprite> coins = new Dictionary<Color, Sprite>();
        // degrade lineaire (plusieurs couleurs), horizontal ou vertical
        internal static Sprite Grad(bool vertical, params Color[] cols)
        {
            int n = 64; var t = new Texture2D(vertical ? 2 : n, vertical ? n : 2, TextureFormat.RGBA32, false);
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f) * (cols.Length - 1); int a = Mathf.Min((int)k, cols.Length - 2); var c = Color.Lerp(cols[a], cols[a + 1], k - a);
                if (vertical) { t.SetPixel(0, n - 1 - i, c); t.SetPixel(1, n - 1 - i, c); } else { t.SetPixel(i, 0, c); t.SetPixel(i, 1, c); }
            }
            t.Apply(false); t.filterMode = FilterMode.Bilinear; return Make(t, Vector4.zero);
        }
        internal static Color C(string hex, float a = 1f) { Color c; ColorUtility.TryParseHtmlString(hex, out c); c.a = a; return c; }
    }

    // ---------- police EFF en TextMeshPro (SDF) : nette a toutes les tailles, comme le texte du jeu ----------
    // 0.1.61 : mesure d'un texte avec la police reellement affichee (Bender) ; -1 si indisponible
    internal static class TmpMeasure
    {
        static TMPro.TextMeshProUGUI t; static bool tried;
        internal static float W(string fontId, string text, float size, float ls)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            try
            {
                if (t == null) { if (tried) return -1f; tried = true; var fa = TmpFont.Get(fontId); if (fa == null) return -1f; var go = new GameObject("TD_mesure", typeof(RectTransform)); UnityEngine.Object.DontDestroyOnLoad(go); t = go.AddComponent<TMPro.TextMeshProUGUI>(); t.font = fa; t.enableWordWrapping = false; t.richText = false; t.raycastTarget = false; t.extraPadding = true; }
                t.fontSize = size; t.fontStyle = fontId == "rajb" || fontId == "russo" ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal; t.characterSpacing = size > 0 ? ls / size * 100f : 0f;
                return t.GetPreferredValues(text).x;
            }
            catch { return -1f; }
        }
    }
    internal static class TmpFont
    {
        static readonly Dictionary<string, TMPro.TMP_FontAsset> cache = new Dictionary<string, TMPro.TMP_FontAsset>(); static bool failed;
        // police du jeu « Bender », telle quelle : la meme que tous les menus de Tarkov, nette a toutes les tailles
        static TMPro.TMP_FontAsset bender;
        internal static TMPro.TMP_FontAsset Get(string bfontId)
        {
            if (bender != null) return bender; if (failed) return null;
            foreach (var f0 in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>()) if (f0 != null && f0.name == "Jovanny Lemonad - Bender Normal SDF") { bender = f0; break; }
            if (bender == null) foreach (var f0 in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>()) if (f0 != null && f0.name.Contains("Bender Normal")) { bender = f0; break; }
            if (bender == null) { failed = true; PostersPlugin.Log.LogWarning("[police] Bender introuvable, police image"); return null; }
            PostersPlugin.Log.LogInfo("[police] Bender du jeu : " + bender.name); return bender;
        }
        static void SetP(object o, string name, object v)
        {
            var t = o.GetType(); var pi = t.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var sm = pi != null ? pi.GetSetMethod(true) : null; if (sm != null) { sm.Invoke(o, new[] { v }); return; }
            var fi = t.GetField("m_" + char.ToUpperInvariant(name[0]) + name.Substring(1), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (fi == null) fi = t.GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (fi == null) throw new Exception("champ " + name); fi.SetValue(o, v);
        }
        static TMPro.TMP_FontAsset Build(string key)
        {
            var o = Newtonsoft.Json.Linq.JObject.Parse(System.Text.Encoding.UTF8.GetString(Res.Bytes(key + ".txt")));
            int P = (int)o["size"], pad = (int)o["pad"], W = (int)o["w"], H = (int)o["h"]; float asc = (float)o["asc"], desc = (float)o["desc"];
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false); ImageConversion.LoadImage(tex, Res.Bytes(key + ".png"), false);
            var a8 = new Texture2D(tex.width, tex.height, TextureFormat.Alpha8, false); a8.SetPixels32(tex.GetPixels32()); a8.Apply(false, false); a8.filterMode = FilterMode.Bilinear; a8.wrapMode = TextureWrapMode.Clamp; a8.hideFlags = HideFlags.DontUnloadUnusedAsset; a8.name = key;
            // on part d'une police TextMeshPro du jeu (Bender) qui fonctionne, et on y met les lettres EFF
            TMPro.TMP_FontAsset src = null;
            foreach (var f0 in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>()) if (f0 != null && f0.name.Contains("Bender Normal SDF") && f0.material != null) { src = f0; break; }
            if (src == null) foreach (var f0 in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>()) if (f0 != null && f0.material != null && f0.material.shader != null && f0.material.shader.name.Contains("Distance Field")) { src = f0; break; }
            if (src == null) throw new Exception("aucune police TextMeshPro du jeu a copier");
            var fa = UnityEngine.Object.Instantiate(src); fa.name = "EFF_" + key; fa.hideFlags = HideFlags.DontUnloadUnusedAsset;
            try { fa.fallbackFontAssetTable = new List<TMPro.TMP_FontAsset>(); } catch { }
            var fi = new UnityEngine.TextCore.FaceInfo(); fi.familyName = "EFFont"; fi.styleName = key; fi.pointSize = P; fi.scale = 1f;
            fi.lineHeight = asc + desc; fi.ascentLine = asc; fi.descentLine = -desc; fi.baseline = 0; fi.capLine = asc * 0.72f; fi.meanLine = asc * 0.5f;
            fi.underlineOffset = -desc * 0.5f; fi.underlineThickness = P * 0.05f; fi.strikethroughOffset = asc * 0.3f; fi.strikethroughThickness = P * 0.05f; fi.tabWidth = P * 0.5f;
            fi.superscriptOffset = asc * 0.5f; fi.superscriptSize = 0.5f; fi.subscriptOffset = -desc * 0.5f; fi.subscriptSize = 0.5f;
            SetP(fa, "faceInfo", fi);
            var glyphs = new List<UnityEngine.TextCore.Glyph>(); var chars = new List<TMPro.TMP_Character>(); uint idx = 1;
            foreach (Newtonsoft.Json.Linq.JObject g in (Newtonsoft.Json.Linq.JArray)o["g"])
            {
                var gm = new UnityEngine.TextCore.GlyphMetrics((float)g["w"], (float)g["h"], (float)g["bx"], (float)g["by"], (float)g["adv"]);
                var gr = new UnityEngine.TextCore.GlyphRect((int)g["x"], (int)g["y"], (int)g["w"], (int)g["h"]);
                var gl = new UnityEngine.TextCore.Glyph(idx, gm, gr, 1f, 0); glyphs.Add(gl); chars.Add(new TMPro.TMP_Character((uint)(int)g["c"], gl)); idx++;
            }
            SetP(fa, "glyphTable", glyphs); SetP(fa, "characterTable", chars);
            SetP(fa, "atlasTextures", new Texture2D[] { a8 }); SetP(fa, "atlasWidth", W); SetP(fa, "atlasHeight", H); SetP(fa, "atlasPadding", pad);
            try { SetP(fa, "atlasRenderMode", UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA); } catch { }
            try { SetP(fa, "atlasPopulationMode", TMPro.AtlasPopulationMode.Static); } catch { }
            var sh = src.material.shader; var mat = new Material(src.material); mat.SetTexture("_MainTex", a8); mat.SetFloat("_TextureWidth", W); mat.SetFloat("_TextureHeight", H); mat.SetFloat("_GradientScale", pad + 1);
            mat.SetFloat("_WeightNormal", 0f); if (mat.HasProperty("_Sharpness")) mat.SetFloat("_Sharpness", 0.6f);   // petits textes plus nets
             mat.SetFloat("_WeightBold", 0.75f); mat.hideFlags = HideFlags.DontUnloadUnusedAsset; fa.material = mat;
            fa.ReadFontAssetDefinition();
            PostersPlugin.Log.LogInfo("[police] EFF " + key + " chargee en TextMeshPro (" + glyphs.Count + " lettres, shader " + sh.name + ")");
            return fa;
        }
    }
    // ---------- police bitmap (Rajdhani, Share Tech Mono, Russo One) ----------
    internal class BFont
    {
        internal Texture2D Tex; internal float Px, Asc, Desc; internal readonly Dictionary<char, float[]> G = new Dictionary<char, float[]>();
        static readonly Dictionary<string, BFont> all = new Dictionary<string, BFont>();
        // la meme police generee a chaque taille en pixels (9-32, 36...64, 72) : on dessine avec celle de la taille exacte a l'ecran, 1 texel = 1 pixel
        static readonly int[] PxList = { 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 36, 40, 44, 48, 56, 64, 72 };
        internal string id0; readonly Dictionary<int, BFont> bySize = new Dictionary<int, BFont>();
        internal BFont For(float screenPx)
        {
            int best = 72; float bd = 999f; foreach (var p in PxList) { float d = Mathf.Abs(p - screenPx); if (d < bd) { bd = d; best = p; } }
            if (best == 72 || id0 == null) return this;
            BFont f; if (!bySize.TryGetValue(best, out f)) { try { f = Load(id0 + "_" + best); } catch { f = this; } bySize[best] = f; } return f;
        }
        internal static BFont Get(string id)
        {
            BFont f; if (all.TryGetValue(id, out f)) return f;
            f = Load(id); f.id0 = id; all[id] = f; return f;
        }
        static BFont Load(string id)
        {
            BFont f;
            f = new BFont();
            // texture avec mipmaps : sans ca, les lettres de 72 px reduites a 10-14 px crenelent et « bavent »
            { var tb = Res.Bytes("f_" + id + ".png"); var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false); ImageConversion.LoadImage(tx, tb, false); tx.wrapMode = TextureWrapMode.Clamp; tx.filterMode = FilterMode.Bilinear; tx.hideFlags = HideFlags.DontUnloadUnusedAsset; f.Tex = tx; }
            var js = System.Text.Encoding.UTF8.GetString(Res.Bytes("f_" + id + ".txt"));
            var o = Newtonsoft.Json.Linq.JObject.Parse(js);
            f.Px = (float)o["size"]; f.Asc = (float)o["asc"]; f.Desc = (float)o["desc"];
            foreach (var p in (Newtonsoft.Json.Linq.JObject)o["g"]) { var a = (Newtonsoft.Json.Linq.JArray)p.Value; f.G[p.Key[0]] = a.Select(x => (float)x).ToArray(); }
            return f;
        }
        internal float Width(string s, float size, float ls)
        {
            // largeur mesuree avec Bender (la police reellement affichee), sinon avec l'image
            var fa = id0 != null ? TmpFont.Get(id0) : null;
            if (fa != null)
            {
                try
                {
                    bool bold = id0 == "rajb" || id0 == "russo"; float k2 = size / fa.faceInfo.pointSize * fa.faceInfo.scale, wb = 0; int nb = 0;
                    foreach (var ch in s)
                    {
                        TMPro.TMP_Character tc; if (!fa.characterLookupTable.TryGetValue(ch, out tc) || tc.glyph == null) continue;
                        wb += tc.glyph.metrics.horizontalAdvance * k2 + ls + (bold ? fa.boldSpacing * 0.01f * size : 0f); nb++;
                    }
                    return nb > 0 ? wb - ls : 0;
                }
                catch { }
            }
            float k = size / Px, w = 0; int n = 0;
            foreach (var ch in s) { float[] g; if (!G.TryGetValue(ch, out g) && !G.TryGetValue('?', out g)) continue; w += g[6] * k + ls; n++; }
            return n > 0 ? w - ls : 0;
        }
    }
    // texte dessine avec une police bitmap ; une seule maille, rapide
    public class BText : MaskableGraphic
    {
        internal BFont Font; internal string Text = ""; internal float Size = 16, Ls; internal int Align = 1;   // 0 gauche, 1 centre, 2 droite
        BFont cur;
        public override Texture mainTexture { get { var f = cur ?? Font; return f != null ? f.Tex : null; } }
        internal float Width { get { return Font != null ? Font.Width(Text ?? "", Size, Ls) : 0; } }
        // 0.1.61 : largeur reelle a l ecran (police Bender de TextMeshPro), pour la fenetre des defis
        internal float TW { get { if (Font == null) return 0; float w = TmpMeasure.W(Font.id0, Text ?? "", Size, Ls); return w >= 0 ? w : Width; } }
        internal void Set(string t) { if (t == Text) return; Text = t; SetVerticesDirty(); }
        float lastSc = -1f;
        void LateUpdate() { if (Font != null && (tmp != null || !tmpTried)) { if (string.IsNullOrEmpty(Text)) { if (tmp != null && tmp.text != "") tmp.text = ""; } else SyncTmp(); }  float sc = Sc(); if (Mathf.Abs(sc - lastSc) > 0.01f) { lastSc = sc; SetVerticesDirty(); } }   // carte qui grossit, fenetre qui apparait : on redessine a la bonne taille
        float Sc() { float sc = 1f; var cv = canvas; if (cv != null) { var rc = cv.rootCanvas; sc = rc.scaleFactor * (rc.transform.lossyScale.y > 0 ? transform.lossyScale.y / rc.transform.lossyScale.y : 1f); } return sc; }
        TMPro.TextMeshProUGUI tmp; bool tmpTried; string fitFor; float fitBase, fitW, fitSize;
        // texte en TextMeshPro (police EFF en SDF) : net ; la maille image ne sert plus qu'en secours
        bool SyncTmp()
        {
            if (Font == null) return false;
            if (tmp == null)
            {
                if (tmpTried) return false; tmpTried = true;
                var fa = TmpFont.Get(Font.id0); if (fa == null) return false;
                var go = new GameObject("tmp", typeof(RectTransform)); go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(-400, -50); rt.offsetMax = new Vector2(400, 50);
                tmp = go.AddComponent<TMPro.TextMeshProUGUI>(); tmp.font = fa; tmp.raycastTarget = false; tmp.enableWordWrapping = false; tmp.overflowMode = TMPro.TextOverflowModes.Overflow; tmp.richText = false; tmp.extraPadding = true;
            }
            /* 1.1.9 : traduction (16 langues) ; en langue etrangere, le texte retrecit tout seul s'il deborde de sa case */
            var shown = RDTranslate.En ? RDTranslate.Tr(Text ?? "") : (Text ?? "");
            if (RDTranslate.En) RDTranslate.CjkFor(tmp.font);
            if (tmp.text != shown) tmp.text = shown;
            tmp.fontSize = Size; tmp.fontStyle = Font.id0 == "rajb" || Font.id0 == "russo" ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal; tmp.characterSpacing = Size > 0 ? Ls / Size * 100f : 0f; tmp.color = color;
            // meme cadrage que la maille image : rectangle elargi de 400 px a gauche et a droite
            var rt2 = tmp.rectTransform; var r = rectTransform.rect;
            if (Align == 0) { tmp.alignment = TMPro.TextAlignmentOptions.MidlineLeft; rt2.offsetMin = new Vector2(0, -50); rt2.offsetMax = new Vector2(800, 50); }
            else if (Align == 2) { tmp.alignment = TMPro.TextAlignmentOptions.MidlineRight; rt2.offsetMin = new Vector2(-800, -50); rt2.offsetMax = new Vector2(0, 50); }
            else { tmp.alignment = TMPro.TextAlignmentOptions.Midline; rt2.offsetMin = new Vector2(-400, -50); rt2.offsetMax = new Vector2(400, 50); }
            if (RDTranslate.En && r.width > 4f && shown != (Text ?? ""))
            {
                if (shown != fitFor || Size != fitBase || Mathf.Abs(r.width - fitW) > 0.5f)
                {
                    fitFor = shown; fitBase = Size; fitW = r.width; fitSize = Size;
                    float fr = Width; float lim = (Align == 1 ? Mathf.Max(fr, r.width) : Mathf.Max(fr, Mathf.Min(r.width, fr * 1.1f))) + 2f;   /* 1.1.20 : texte centre = toute sa case (GOLD n est plus minuscule) ; texte aligne a gauche / droite = 10 % de plus que le francais */   // 1.1.18 : au plus 10 % de plus que la place du texte francais (les voisins sont poses d apres elle), jamais plus que la case
                    float pw = tmp.GetPreferredValues(shown, 9999f, 100f).x;
                    if (pw > lim && pw > 0f) fitSize = Mathf.Max(Size * 0.55f, Size * lim / pw);
                }
                tmp.fontSize = fitSize;
            }
            return true;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (Font == null || string.IsNullOrEmpty(Text)) return;
            // le texte TextMeshPro se cree et se met a jour hors du dessin (LateUpdate) : cree pendant le dessin, Unity l'ignorait
            if (tmp != null || (!tmpTried && TmpFont.Get(Font.id0) != null)) return;
            float sc = Mathf.Max(0.01f, Sc()); var F = Font.For(Size * sc); if (F != cur) { cur = F; SetMaterialDirty(); }
            // 1 texel = 1 pixel ecran quand on a la bonne taille, et chaque lettre posee sur la grille des pixels : net, pas flou
            bool exact = F != Font; float k = exact ? 1f / sc : Size / F.Px; float ls = Ls;
            var r = rectTransform.rect; float w = 0; int n = 0;
            foreach (var ch in Text) { float[] g; if (!F.G.TryGetValue(ch, out g) && !F.G.TryGetValue('?', out g)) continue; w += g[6] * k + ls; n++; }
            if (n > 0) w -= ls;
            float x = Align == 0 ? r.xMin : Align == 2 ? r.xMax - w : r.center.x - w / 2f;
            float cap = F.Asc * 0.72f * k, base0 = r.center.y - cap / 2f;
            System.Func<float, float> snap = v => exact ? Mathf.Round(v * sc) / sc : v;
            x = snap(x); base0 = snap(base0);
            float tw = F.Tex.width, th = F.Tex.height; int i = 0; var c32 = (Color32)color;
            foreach (var ch in Text)
            {
                float[] g; if (!F.G.TryGetValue(ch, out g) && !F.G.TryGetValue('?', out g)) continue;
                if (g[2] > 1 && ch != ' ')
                {
                    float x0 = snap(x + g[4] * k), y0 = snap(base0 + g[5] * k), x1 = x0 + g[2] * k, y1 = y0 + g[3] * k;
                    float u0 = g[0] / tw, v0 = g[1] / th, u1 = (g[0] + g[2]) / tw, v1 = (g[1] + g[3]) / th;
                    vh.AddVert(new Vector3(x0, y0), c32, new Vector2(u0, v0)); vh.AddVert(new Vector3(x0, y1), c32, new Vector2(u0, v1));
                    vh.AddVert(new Vector3(x1, y1), c32, new Vector2(u1, v1)); vh.AddVert(new Vector3(x1, y0), c32, new Vector2(u1, v0));
                    vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i); i += 4;
                }
                x += g[6] * k + ls;
            }
        }
    }
    // petit moteur d'animation : chaque element s'abonne avec sa fonction (temps depuis l'ouverture)
    public class Anim : MonoBehaviour
    {
        internal readonly List<Action<float>> Each = new List<Action<float>>(); internal float T0;
        void Awake() { T0 = Time.unscaledTime; }
        void Update() { float t = Time.unscaledTime - T0; for (int i = 0; i < Each.Count; i++) { try { Each[i](t); } catch { } } }
    }
    // bouton : survol + clic
    public class Hit : MonoBehaviour { internal Action Enter, Exit, Click; internal bool Over; }

    // le jeu ne transmet pas les clics a nos fenetres : on fait le survol et le clic nous-memes
    public class Pointer : MonoBehaviour
    {
        internal GraphicRaycaster Gr; Hit over; int lastFrame = -1;
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        void Update()
        {
            if (Gr == null) return; Hit now = null;
            try
            {
                var ped = new PointerEventData(EventSystem.current) { position = Input.mousePosition }; hits.Clear(); Gr.Raycast(ped, hits);
                foreach (var h in hits) { var c = h.gameObject != null ? h.gameObject.GetComponentInParent<Hit>() : null; if (c != null) { now = c; break; } }
            }
            catch { }
            if (now != over)
            {
                if (over != null) { over.Over = false; if (over.Exit != null) try { over.Exit(); } catch { } }
                over = now;
                if (over != null) { over.Over = true; try { RangeGame.Snd(EFT.UI.EUISoundType.ButtonOver); } catch { } if (over.Enter != null) try { over.Enter(); } catch { } }
            }
            if (Input.GetMouseButtonDown(0) && lastFrame != Time.frameCount && over != null && over.Click != null)
            {
                lastFrame = Time.frameCount; try { RangeGame.Snd(EFT.UI.EUISoundType.ButtonClick); } catch { }
                try { over.Click(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[clic] " + e.Message); }
            }
        }
    }
    // ---------- construction d'interface en pixels du maquettage (1280 x 760, origine en haut a gauche) ----------
    internal static class U
    {
        internal static RectTransform Box(string n, Transform p, float x, float y, float w, float h)
        {
            var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r;
        }
        // meme chose, mais avec un pivot au centre (pour tourner / zoomer)
        internal static RectTransform BoxC(string n, Transform p, float cx, float cy, float w, float h)
        {
            var r = Box(n, p, cx, cy, w, h); r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = new Vector2(cx, -cy); return r;
        }
        internal static Image Img(string n, Transform p, float x, float y, float w, float h, Sprite s, Color c)
        {
            var r = Box(n, p, x, y, w, h); var im = r.gameObject.AddComponent<Image>(); im.sprite = s ?? Res.White; im.color = c; im.raycastTarget = false; return im;
        }
        internal static Image Fill(string n, Transform p, Sprite s, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(p, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var im = go.AddComponent<Image>(); im.sprite = s ?? Res.White; im.color = c; im.raycastTarget = false; return im;
        }
        internal static BText Txt(string n, Transform p, float x, float y, float w, float h, string font, float size, float ls, Color c, string text, int align = 0)
        {
            var r = Box(n, p, x, y, w, h); var t = r.gameObject.AddComponent<BText>(); t.Font = BFont.Get(font); t.Size = size; t.Ls = ls; t.color = c; t.Text = text; t.Align = align; t.raycastTarget = false; return t;
        }
        // lueur (text-shadow / box-shadow) : un halo flou derriere
        internal static Image Halo(Transform p, float cx, float cy, float w, float h, Color c)
        {
            var r = BoxC("halo", p, cx, cy, w, h); var im = r.gameObject.AddComponent<Image>(); im.sprite = Res.Glow; im.color = c; im.raycastTarget = false; return im;
        }
        // cadre de 1 ou 2 px
        internal static void Border(Transform p, float w, float h, float th, Color c)
        {
            Img("bt", p, 0, 0, w, th, null, c); Img("bb", p, 0, h - th, w, th, null, c); Img("bl", p, 0, 0, th, h, null, c); Img("br", p, w - th, 0, th, h, null, c);
        }
        internal static Hit Click(RectTransform r, Action click)
        {
            var im = r.GetComponent<Image>(); if (im == null) { im = r.gameObject.AddComponent<Image>(); im.color = new Color(0, 0, 0, 0); }
            im.raycastTarget = true; var h = r.gameObject.AddComponent<Hit>(); h.Click = click; return h;
        }
        // relache la gachette : sinon, une fenetre ouverte pendant un tir laisse le jeu croire qu'on appuie encore
        internal static void ReleaseTrigger()
        {
            try { var gw = Comfort.Common.Singleton<EFT.GameWorld>.Instance; var pl = gw != null ? gw.MainPlayer : null; var fc = pl != null ? pl.HandsController as EFT.Player.FirearmController : null; if (fc != null) { if (fc.IsAiming) fc.SetAim(false); fc.SetTriggerPressed(false); } } catch { }
        }
        internal static float Ease(float k) { k = Mathf.Clamp01(k); return 1f - Mathf.Pow(1f - k, 3f); }
        internal static string N(int v) { return v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " "); }
    }
}
