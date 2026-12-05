using System;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // 0.1.80 : icones des cartes = animations 3D pre-rendues (atlas 12 colonnes de 160 px, 20 images/s).
    // Leger : une seule texture compressee (DXT5) par mode, chargee a la premiere ouverture puis gardee ; a chaque image on ne change que les UV.
    internal class FilmIcon
    {
        const int Cols = 12, Fps = 20;
        static readonly int[] Frames = { 116, 96, 80, 108, 92, 90, 96 };
        static readonly Texture2D[] atlas = new Texture2D[7];
        static bool logged;

        static Texture2D Atlas(int m)
        {
            if (atlas[m] != null) return atlas[m];
            var c = new Texture2D(2, 2, TextureFormat.RGB24, false); ImageConversion.LoadImage(c, Res.Bytes("film" + m + "_c.jpg"), false);
            var a = new Texture2D(2, 2, TextureFormat.RGB24, false); ImageConversion.LoadImage(a, Res.Bytes("film" + m + "_a.jpg"), false);
            var pc = c.GetPixels32(); var pa = a.GetPixels32();
            for (int i = 0; i < pc.Length; i++) pc[i].a = pa[i].r;
            var t = new Texture2D(c.width, c.height, TextureFormat.RGBA32, false); t.SetPixels32(pc); t.Apply(false, false);
            t.Compress(false); t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 1; t.hideFlags = HideFlags.DontUnloadUnusedAsset; t.Apply(false, true);
            UnityEngine.Object.Destroy(c); UnityEngine.Object.Destroy(a);
            PostersPlugin.Log.LogInfo("[icones] film " + m + " charge " + t.width + "x" + t.height + " " + t.format);
            return atlas[m] = t;
        }

        readonly RawImage img; readonly Image sel; readonly int mode, rows; int lastF = -1; readonly float off;

        internal FilmIcon(Transform card, int md, Image selRef)
        {
            mode = Mathf.Clamp(md, 0, 6); sel = selRef; rows = (Frames[mode] + Cols - 1) / Cols; off = UnityEngine.Random.Range(0f, 10f);
            var r = U.Box("film", card, -4, 4, 188, 188); img = r.gameObject.AddComponent<RawImage>(); img.raycastTarget = false;   // 0.1.81 : +18 %
            try { img.texture = Atlas(mode); } catch (Exception e) { PostersPlugin.Log.LogError("[icones] " + e); img.enabled = false; }
            Tick(0f);
        }

        internal void Tick(float t)
        {
            try
            {
                if (!img.enabled) return;
                int f = (int)((t + off) * Fps) % Frames[mode];
                if (f != lastF) { lastF = f; img.uvRect = new Rect((f % Cols) / (float)Cols, 1f - (f / Cols + 1) / (float)rows, 1f / Cols, 1f / rows); }
                if (sel != null) { float k = Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(0.541f, 0.902f, sel.color.r)); if (Mathf.Abs(img.color.a - k) > 0.005f) img.color = new Color(1, 1, 1, k); }
            }
            catch (Exception e) { if (!logged) { logged = true; PostersPlugin.Log.LogError("[icones] " + e); } }
        }
    }
}

namespace PraEDLab.TrainingDay
{
    internal static class StandTargets
    {
        // 0.1.105 : 62 cartons (40 solo, 22 avec otage) ; a chaque lancement du jeu, 3 tires au hasard, jamais deux pareils, toujours 1 ou 2 otages ; plus de cartons fluo la nuit
        static readonly string[] Solo = { "scavakm", "killa", "raider", "scavrpg", "bandage", "medecin", "rogue", "bearanc", "merc", "gardebouc", "marais", "navig", "grenade", "scavnbc", "raidbouc", "chantier", "embusque", "labo", "chasseuse", "porte", "caisse", "boucbeton", "g18", "g01", "g02", "g03", "g04", "g06", "g07", "g08", "g09", "g10", "g12", "g13", "g14", "g15", "g16", "g17" };
        static readonly string[] Otage = { "mecano", "scienti", "marchand", "coursier", "assise", "gilet", "accroupi", "opistolet", "oprotect", "e01", "e02", "e03", "e04", "e05", "e06", "e10", "e11", "e12", "e14", "e15", "c01", "c02", "c03", "c04", "c05", "c06", "c07", "c08", "c09", "c10", "c11", "c12" };   /* 0.1.155 : 12 otages a cagoule ; 0.1.158 : e13 retire du tirage (image gardee) */   // 0.1.116 : e17 retire du tirage (image gardee pour les anciens records)
        internal static readonly System.Collections.Generic.Dictionary<string, UnityEngine.Vector4> D = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector4> {   // 0.1.109 : images en 1024 px de haut
            { "bandage", new UnityEngine.Vector4(748f, 1024f, 360.0f, 775.2f) }, { "medecin", new UnityEngine.Vector4(683f, 1024f, 325.6f, 541.6f) }, { "rogue", new UnityEngine.Vector4(922f, 1024f, 452.0f, 767.2f) },
            { "bearanc", new UnityEngine.Vector4(747f, 1024f, 369.6f, 689.6f) }, { "merc", new UnityEngine.Vector4(1033f, 1024f, 488.0f, 524.8f) }, { "gardebouc", new UnityEngine.Vector4(921f, 1024f, 388.8f, 565.6f) },
            { "marais", new UnityEngine.Vector4(1024f, 1024f, 444.8f, 567.2f) }, { "navig", new UnityEngine.Vector4(1025f, 1024f, 484.0f, 581.6f) }, { "grenade", new UnityEngine.Vector4(896f, 1024f, 415.2f, 538.4f) },
            { "scavnbc", new UnityEngine.Vector4(849f, 1024f, 404.8f, 741.6f) }, { "raidbouc", new UnityEngine.Vector4(837f, 1024f, 555.2f, 735.2f) }, { "chantier", new UnityEngine.Vector4(855f, 1024f, 375.2f, 765.6f) },
            { "embusque", new UnityEngine.Vector4(855f, 1024f, 371.2f, 803.2f) }, { "labo", new UnityEngine.Vector4(738f, 1024f, 382.4f, 601.6f) }, { "chasseuse", new UnityEngine.Vector4(731f, 1024f, 429.6f, 594.4f) },
            { "porte", new UnityEngine.Vector4(818f, 1024f, 359.2f, 728.8f) }, { "caisse", new UnityEngine.Vector4(1066f, 1024f, 571.2f, 590.4f) },
            { "boucbeton", new UnityEngine.Vector4(799f, 1024f, 556.0f, 635.2f) }, { "g18", new UnityEngine.Vector4(881f, 1024f, 418.4f, 682.4f) },
            { "g01", new UnityEngine.Vector4(819f, 1024f, 401.6f, 746.4f) }, { "g02", new UnityEngine.Vector4(895f, 1024f, 431.2f, 740.0f) }, { "g03", new UnityEngine.Vector4(904f, 1024f, 636.0f, 713.6f) },
            { "g04", new UnityEngine.Vector4(801f, 1024f, 400.0f, 604.0f) }, { "g06", new UnityEngine.Vector4(818f, 1024f, 354.4f, 614.4f) }, { "g07", new UnityEngine.Vector4(780f, 1024f, 365.6f, 720.0f) },
            { "g08", new UnityEngine.Vector4(907f, 1024f, 412.8f, 716.8f) }, { "g09", new UnityEngine.Vector4(741f, 1024f, 373.6f, 704.0f) }, { "g10", new UnityEngine.Vector4(885f, 1024f, 436.0f, 672.0f) },
            { "g12", new UnityEngine.Vector4(892f, 1024f, 436.8f, 664.8f) }, { "g13", new UnityEngine.Vector4(657f, 1024f, 292.0f, 561.6f) }, { "g14", new UnityEngine.Vector4(626f, 1024f, 300.8f, 559.2f) },
            { "g15", new UnityEngine.Vector4(706f, 1024f, 417.6f, 564.0f) }, { "g16", new UnityEngine.Vector4(810f, 1024f, 423.2f, 700.0f) }, { "g17", new UnityEngine.Vector4(900f, 1024f, 488.8f, 681.6f) },
            { "p01", new UnityEngine.Vector4(793f, 1024f, 492.0f, 639.0f) }, { "p02", new UnityEngine.Vector4(772f, 1024f, 356.0f, 653.0f) }, { "p03", new UnityEngine.Vector4(741f, 1024f, 380.0f, 682.0f) }, { "p04", new UnityEngine.Vector4(917f, 1024f, 450.0f, 625.0f) }, { "p05", new UnityEngine.Vector4(1017f, 1024f, 520.0f, 630.0f) }, { "p06", new UnityEngine.Vector4(1049f, 1024f, 520.0f, 640.0f) }, { "p07", new UnityEngine.Vector4(817f, 1024f, 424.0f, 564.0f) }, { "p08", new UnityEngine.Vector4(849f, 1024f, 504.0f, 566.0f) }, { "p09", new UnityEngine.Vector4(866f, 1024f, 476.0f, 544.0f) }, { "p11", new UnityEngine.Vector4(624f, 1024f, 350.0f, 496.0f) }, { "p12", new UnityEngine.Vector4(887f, 1024f, 520.0f, 540.0f) }, { "p13", new UnityEngine.Vector4(870f, 1024f, 486.0f, 716.0f) }, { "p14", new UnityEngine.Vector4(807f, 1024f, 400.0f, 600.0f) }, { "p15", new UnityEngine.Vector4(931f, 1024f, 530.0f, 610.0f) }, { "p16", new UnityEngine.Vector4(885f, 1024f, 462.0f, 576.0f) }, { "p17", new UnityEngine.Vector4(771f, 1024f, 394.0f, 596.0f) }, { "p18", new UnityEngine.Vector4(828f, 1024f, 510.0f, 604.0f) },   // 0.1.116 : provocateurs
            { "scavrpg", new UnityEngine.Vector4(838f, 1024f, 414.0f, 666.0f) }, { "killa", new UnityEngine.Vector4(713f, 1024f, 364.0f, 470.0f) }, { "scavakm", new UnityEngine.Vector4(665f, 1024f, 332.0f, 438.0f) },
            { "raider", new UnityEngine.Vector4(672f, 1024f, 341.0f, 458.0f) }, { "mecano", new UnityEngine.Vector4(1005f, 1024f, 211.2f, 480.0f) }, { "scienti", new UnityEngine.Vector4(1005f, 1024f, 227.2f, 560.0f) },
            { "marchand", new UnityEngine.Vector4(1005f, 1024f, 259.2f, 480.0f) }, { "coursier", new UnityEngine.Vector4(1005f, 1024f, 361.8f, 491.5f) }, { "assise", new UnityEngine.Vector4(749f, 1024f, 179.2f, 403.2f) },
            { "gilet", new UnityEngine.Vector4(1121f, 1024f, 227.2f, 504.0f) }, { "accroupi", new UnityEngine.Vector4(733f, 1024f, 451.2f, 307.2f) }, { "opistolet", new UnityEngine.Vector4(683f, 1024f, 131.2f, 339.2f) },
            { "oprotect", new UnityEngine.Vector4(703f, 1024f, 115.2f, 294.4f) }, { "e01", new UnityEngine.Vector4(926f, 1024f, 556.8f, 670.4f) }, { "e02", new UnityEngine.Vector4(960f, 1024f, 524.0f, 670.4f) },
            { "e03", new UnityEngine.Vector4(1053f, 1024f, 550.4f, 669.6f) }, { "e04", new UnityEngine.Vector4(834f, 1024f, 403.2f, 581.6f) }, { "e05", new UnityEngine.Vector4(993f, 1024f, 375.2f, 623.2f) },
            { "e06", new UnityEngine.Vector4(988f, 1024f, 377.6f, 595.2f) }, { "e10", new UnityEngine.Vector4(907f, 1024f, 364.8f, 540.8f) }, { "e11", new UnityEngine.Vector4(878f, 1024f, 342.4f, 492.8f) },
            { "e12", new UnityEngine.Vector4(961f, 1024f, 364.8f, 519.2f) }, { "e14", new UnityEngine.Vector4(971f, 1024f, 296.0f, 587.2f) },
            { "e15", new UnityEngine.Vector4(1027f, 1024f, 496.0f, 528.0f) },
            { "c01", new UnityEngine.Vector4(895f, 1024f, 237.9f, 278.3f) }, { "c02", new UnityEngine.Vector4(922f, 1024f, 663.7f, 282.4f) }, { "c03", new UnityEngine.Vector4(981f, 1024f, 289.1f, 241.6f) }, { "c04", new UnityEngine.Vector4(900f, 1024f, 238.4f, 297.0f) }, { "c05", new UnityEngine.Vector4(1005f, 1024f, 723.8f, 294.4f) }, { "c06", new UnityEngine.Vector4(901f, 1024f, 254.9f, 301.3f) }, { "c07", new UnityEngine.Vector4(996f, 1024f, 319.6f, 282.9f) }, { "c08", new UnityEngine.Vector4(1011f, 1024f, 714.9f, 252.1f) }, { "c09", new UnityEngine.Vector4(1072f, 1024f, 321.1f, 281.5f) }, { "c10", new UnityEngine.Vector4(834f, 1024f, 605.7f, 217.8f) }, { "c11", new UnityEngine.Vector4(879f, 1024f, 246.6f, 257.7f) }, { "c12", new UnityEngine.Vector4(874f, 1024f, 628.9f, 246.7f) }
        };
        static string[] pick;
        static string IdOf(Item it) { return pick[it.idx % pick.Length]; }
        // 0.1.106 : quel carton porte ce collider (pour la fenetre des defis)
        // 0.1.112 : demi-hauteur de la cible du jeu, a l'echelle de ce carton (meme repere que la fenetre des defis)
        internal static float HalfOf(UnityEngine.Transform zone)
        {
            foreach (var it in items) if (it.z10t == zone && it.quad != null) return UnityEngine.Mathf.Max(0.05f, it.quad.transform.lossyScale.y / (2f * Scale));
            return 0.875f;
        }
        internal static string CartonOf(UnityEngine.Transform t)
        {
            if (pick == null) return null;
            foreach (var it in items) for (var x = t; x != null; x = x.parent) if (x == it.root) return IdOf(it);
            return null;
        }
        static readonly string[] Prov = { "p01", "p02", "p03", "p04", "p05", "p06", "p07", "p08", "p09", "p11", "p12", "p13", "p14", "p15", "p16", "p17", "p18" };   // 0.1.116 : provocateurs (sans arme), 1 chance sur 3 d'en avoir un
        static void Draw()
        {
            var rnd = new System.Random(); int h = rnd.Next(1, 3);
            var o = new System.Collections.Generic.List<string>(Otage); var s = new System.Collections.Generic.List<string>(Solo); var r = new System.Collections.Generic.List<string>();
            for (int i = 0; i < h; i++) { int j = rnd.Next(o.Count); r.Add(o[j]); o.RemoveAt(j); }
            for (int i = h; i < 3; i++) { int j = rnd.Next(s.Count); r.Add(s[j]); s.RemoveAt(j); }
            bool pv = rnd.Next(3) == 0; if (pv) r[h] = Prov[rnd.Next(Prov.Length)];   // 0.1.116 : un provocateur prend la place d'un tireur
            for (int i = r.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); var t = r[i]; r[i] = r[j]; r[j] = t; }
            pick = r.ToArray();
            PostersPlugin.Log.LogInfo("[tirage] " + Solo.Length + " solo + " + Otage.Length + " otages + " + Prov.Length + " provocateurs : " + string.Join(", ", pick) + " (" + h + " otage(s)" + (pv ? ", 1 provocateur" : "") + ")");
        }
        static readonly System.Collections.Generic.Dictionary<string, UnityEngine.Texture2D> tex = new System.Collections.Generic.Dictionary<string, UnityEngine.Texture2D>();
        internal class Item { internal UnityEngine.Transform root; internal UnityEngine.Collider col; internal System.Collections.Generic.List<UnityEngine.Renderer> hidden = new System.Collections.Generic.List<UnityEngine.Renderer>(); internal UnityEngine.MeshRenderer quad; internal int idx; internal System.Collections.Generic.List<UnityEngine.GameObject> holes = new System.Collections.Generic.List<UnityEngine.GameObject>(); internal UnityEngine.Vector3 anchor, fwd, right; internal float px, depth, bot; internal UnityEngine.Vector4 d; internal System.Collections.Generic.List<UnityEngine.GameObject> extra = new System.Collections.Generic.List<UnityEngine.GameObject>(); internal UnityEngine.Transform z10t; internal UnityEngine.Texture2D ftex, mtex, dtex; internal UnityEngine.Color32[] fpx, mpx, dpx, forig, morig, dorig; internal int nHoles; internal bool dirty; }
        static readonly System.Collections.Generic.List<Item> items = new System.Collections.Generic.List<Item>();
        static UnityEngine.Object built; static bool night, failed; static UnityEngine.Shader sh;

        const float Gap = 0.90f;   // 0.1.110 : au moins 90 cm entre deux cartons (0.1.109 : 60 cm, 0.1.107 : 30 cm)
        const float Bright = 1.12f, Contrast = 1.15f;   // 0.1.107 : reglage de lisibilite
        static byte P(byte v) { float x = v / 255f; x = ((x - 0.5f) * Contrast + 0.5f) * Bright; return (byte)UnityEngine.Mathf.Clamp(UnityEngine.Mathf.RoundToInt(x * 255f), 0, 255); }
        // 0.1.215 : cartons eclaires par la lumiere du stand (reglage F12), ou couleurs plates comme avant
        static void LitOne(Item it)
        {
            if (it == null || it.quad == null) return; var m = it.quad.sharedMaterial; if (m == null) return;
            var want = Lit();   /* 0.1.277 : cartons toujours eclaires par le stand (reglage de test retire) */ if (want == null) return;
            if (m.shader != want) m.shader = want;
            const float k = 1.3f;
            if (m.HasProperty("_Color")) m.SetColor("_Color", new UnityEngine.Color(k, k, k, 1f));
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
        }
        // 0.1.258 : chasse de nuit : -1 tous eteints, 0..2 celui-ci allume (couleurs plates, il brille dans le noir), -2 retour normal
        internal static void Glow(int idx)
        {
            try
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i]; if (it == null || it.quad == null) continue; var m = it.quad.sharedMaterial; if (m == null) continue;
                    if (idx == -2) { LitOne(it); continue; }
                    var want = i == idx ? sh : Lit(); if (want != null && m.shader != want) m.shader = want;
                    if (m.HasProperty("_Color")) m.SetColor("_Color", i == idx ? new UnityEngine.Color(1.6f, 1.6f, 1.6f, 1f) : new UnityEngine.Color(0.04f, 0.04f, 0.045f, 1f));   /* 0.1.261 : eteints = quasi noirs, meme aux NVG */
                    if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
                }
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[chasse] " + e.Message); }
        }
        internal static int IndexOfZone(UnityEngine.Transform t)
        {
            for (int i = 0; i < items.Count; i++) for (var x = t; x != null; x = x.parent) if (x == items[i].z10t || x == items[i].root) return i;
            return -1;
        }
        internal static void ApplyLit()
        {
            try { foreach (var it in items) LitOne(it); PostersPlugin.Log.LogInfo("[cartons] eclairage : " + "eclaire (x1.30, shader " + (Lit() != null ? Lit().name : "?") + ")" + ", " + items.Count + " carton(s)"); }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[cartons] eclairage : " + e.Message); }
        }
        static UnityEngine.Texture2D Tex(string id)
        {
            UnityEngine.Texture2D t; if (tex.TryGetValue(id, out t) && t != null) return t;
            t = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true); UnityEngine.ImageConversion.LoadImage(t, Res.Bytes("tgt_" + id + ".png"), false);
            /* 0.1.189 : luminosite/contraste deja appliques dans les images (plus de calcul au chargement) */
            t.mipMapBias = -0.5f;   /* 0.1.213 : plus net de loin */
            t.filterMode = UnityEngine.FilterMode.Trilinear; t.anisoLevel = 16; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; t.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset; t.Apply(true, true); return tex[id] = t;
        }
        static readonly System.Collections.Generic.Dictionary<UnityEngine.Texture2D, UnityEngine.Texture2D> dim = new System.Collections.Generic.Dictionary<UnityEngine.Texture2D, UnityEngine.Texture2D>();
        internal const float TvDim = 0.55f;   // 0.1.93 : les teles grossissent la lumiere (effet tele) : version plus sombre pour elles
        internal static UnityEngine.Texture2D Dim(UnityEngine.Texture2D t)
        {
            UnityEngine.Texture2D d; if (dim.TryGetValue(t, out d) && d != null) return d;
            var rt = UnityEngine.RenderTexture.GetTemporary(t.width, t.height, 0, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); UnityEngine.Graphics.Blit(t, rt);
            var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; d = new UnityEngine.Texture2D(t.width, t.height, UnityEngine.TextureFormat.RGBA32, true); d.ReadPixels(new UnityEngine.Rect(0, 0, t.width, t.height), 0, 0); UnityEngine.RenderTexture.active = prev; UnityEngine.RenderTexture.ReleaseTemporary(rt);
            var px = d.GetPixels32(); for (int i = 0; i < px.Length; i++) { px[i].r = (byte)(px[i].r * TvDim); px[i].g = (byte)(px[i].g * TvDim); px[i].b = (byte)(px[i].b * TvDim); }
            d.SetPixels32(px); d.filterMode = UnityEngine.FilterMode.Trilinear; d.wrapMode = UnityEngine.TextureWrapMode.Clamp; d.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset; d.Apply(true, true); return dim[t] = d;
        }
        // pendant le rendu d'une tele, les cartons prennent leur version sombre
        internal class TvDimmer : UnityEngine.MonoBehaviour
        {
            readonly System.Collections.Generic.List<UnityEngine.Texture> saved = new System.Collections.Generic.List<UnityEngine.Texture>();
            readonly System.Collections.Generic.List<UnityEngine.Shader> savedSh = new System.Collections.Generic.List<UnityEngine.Shader>(); readonly System.Collections.Generic.List<UnityEngine.Color> savedCol = new System.Collections.Generic.List<UnityEngine.Color>(); bool nightCam;
            void OnPreRender()
            {
                saved.Clear(); savedSh.Clear(); savedCol.Clear(); nightCam = RangeTV.cNight != null && RangeTV.cNight.Value && sh != null;   /* 0.1.262 : la nuit, les teles filment les cartons comme en plein jour (sinon image noire) */
                foreach (var it in items)
                {
                    if (it.quad == null) { saved.Add(null); savedSh.Add(null); savedCol.Add(UnityEngine.Color.white); continue; }
                    var m = it.quad.sharedMaterial; saved.Add(m.mainTexture); savedSh.Add(m.shader); savedCol.Add(m.HasProperty("_Color") ? m.GetColor("_Color") : UnityEngine.Color.white);
                    var t = m.mainTexture as UnityEngine.Texture2D; if (t != null && !nightCam) try { m.mainTexture = Dim(t); } catch { }   /* 0.1.263 : la nuit, image pleine (pas la version sombre) */
                    if (nightCam) { m.shader = sh; if (m.HasProperty("_Color")) m.SetColor("_Color", new UnityEngine.Color(2.6f, 2.6f, 2.6f, 1f)); }   /* 0.1.272 (0.1.268 : 1.8) : image des teles plus lumineuse la nuit */
                }
            }
            void OnPostRender()
            {
                for (int i = 0; i < items.Count && i < saved.Count; i++)
                {
                    if (items[i].quad == null) continue; var m = items[i].quad.sharedMaterial;
                    if (saved[i] != null) m.mainTexture = saved[i];
                    if (nightCam && savedSh[i] != null) { m.shader = savedSh[i]; if (m.HasProperty("_Color")) m.SetColor("_Color", savedCol[i]); }
                }
            }
        }
        // 0.1.110 : chaque tele ne filme que son carton (les voisins sont caches le temps de son image)
        internal class TvSolo : UnityEngine.MonoBehaviour
        {
            internal Item mine;
            readonly System.Collections.Generic.List<UnityEngine.Renderer> off = new System.Collections.Generic.List<UnityEngine.Renderer>();
            void OnPreCull()
            {
                off.Clear();
                foreach (var it in items)
                {
                    if (it == mine) continue;
                    if (it.quad != null) foreach (var r in it.quad.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled) { r.enabled = false; off.Add(r); }
                    foreach (var g in it.extra) if (g != null) { var r = g.GetComponent<UnityEngine.Renderer>(); if (r != null && r.enabled) { r.enabled = false; off.Add(r); } }
                }
            }
            void OnPostRender() { foreach (var r in off) if (r != null) r.enabled = true; off.Clear(); }
        }
        internal static void Tick(UnityEngine.Component range, bool nightOn)
        {
            if (failed || range == null) return;
            try
            {
                if (built != range)
                {
                    if (pick == null) Draw();
                    var swB = System.Diagnostics.Stopwatch.StartNew(); Build(range); built = range; night = nightOn; PostersPlugin.Log.LogInfo("[cartons] pose des cartons : " + swB.ElapsedMilliseconds + " ms");
                }
                if (night != nightOn) night = nightOn;   // 0.1.105 : memes cartons jour et nuit
                Flush(false);   // 0.1.114
            }
            catch (System.Exception e) { failed = true; PostersPlugin.Log.LogError("[cartons] " + e); }
        }
        static string Path(UnityEngine.Transform t) { string p = t.name; var x = t.parent; int g = 0; while (x != null && g++ < 6) { p = x.name + "/" + p; x = x.parent; } return p; }
        const float LegH = 0.25f;   // 0.1.108 : hauteur des pieds sous le carton
        static readonly System.Collections.Generic.Dictionary<UnityEngine.Transform, UnityEngine.Vector3> moved = new System.Collections.Generic.Dictionary<UnityEngine.Transform, UnityEngine.Vector3>();
        static UnityEngine.Shader litSh; static UnityEngine.Material woodMat; static bool woodTried;
        static readonly System.Collections.Generic.Dictionary<string, UnityEngine.Texture2D> maskTex = new System.Collections.Generic.Dictionary<string, UnityEngine.Texture2D>();
        internal static UnityEngine.Shader LitShader { get { return Lit(); } }
        internal static UnityEngine.Shader FlatShader { get { return sh; } }
        static UnityEngine.Shader Lit()
        {
            if (litSh != null) return litSh;
            litSh = UnityEngine.Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse");
            if (litSh == null) foreach (var x in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Shader>()) if (x != null && x.name == "Legacy Shaders/Transparent/Cutout/Diffuse") { litSh = x; break; }
            if (litSh == null) litSh = sh;
            return litSh;
        }
        // silhouette du carton en couleur carton brut (pour la tranche et le dos)
        static UnityEngine.Texture2D Mask(string id)
        {
            UnityEngine.Texture2D t; if (maskTex.TryGetValue(id, out t) && t != null) return t;
            t = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true); UnityEngine.ImageConversion.LoadImage(t, Res.Bytes("tgt_" + id + ".png"), false);
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++) { var c = px[i]; int n = (c.r * 7 + c.g * 13 + c.b * 3) % 17; px[i] = new UnityEngine.Color32((byte)(150 + n), (byte)(118 + n), (byte)(80 + n / 2), c.a); }
            t.SetPixels32(px); t.filterMode = UnityEngine.FilterMode.Trilinear; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; t.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset; t.Apply(true, true);
            return maskTex[id] = t;
        }
        static UnityEngine.GameObject Layer(Item it, string name, float z, bool back, UnityEngine.Material m)
        {
            var g = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); g.name = name;
            var c = g.GetComponent<UnityEngine.Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
            g.transform.SetParent(it.quad.transform, false); g.transform.localPosition = new UnityEngine.Vector3(0, 0, z);
            g.transform.localRotation = back ? UnityEngine.Quaternion.Euler(0, 180f, 0) : UnityEngine.Quaternion.identity; g.transform.localScale = UnityEngine.Vector3.one;
            var r = g.GetComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return g;
        }
        // 0.1.108 : epaisseur de carton (5 mm) qui suit la decoupe, tranche et dos couleur carton
        static void Thick(Item it)
        {
            try
            {
                var mk = Mask(IdOf(it));
                var mf = new UnityEngine.Material(Lit()); SetTex(mf, mk); if (mf.HasProperty("_Cutoff")) mf.SetFloat("_Cutoff", 0.5f);
                var mb = new UnityEngine.Material(Lit()); SetTex(mb, mk); if (mb.HasProperty("_Cutoff")) mb.SetFloat("_Cutoff", 0.5f);
                mb.mainTextureScale = new UnityEngine.Vector2(-1f, 1f); mb.mainTextureOffset = new UnityEngine.Vector2(1f, 0f);   // vu de derriere : image retournee pour garder la meme decoupe
                for (int i = 1; i <= 4; i++) Layer(it, "TrainingDay_tranche", 0.001f * i, false, mf);
                for (int i = 1; i <= 4; i++) Layer(it, "TrainingDay_tranche", 0.001f * i + 0.0005f, true, mb);
                Layer(it, "TrainingDay_dos", 0.005f, true, mb);
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[cartons] epaisseur : " + e.Message); }
        }
        static UnityEngine.Material Wood()
        {
            if (woodTried) return woodMat; woodTried = true;
            try
            {
                foreach (var m in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Material>())
                {
                    if (m == null || m.shader == null || m.mainTexture == null) continue;
                    string n = m.name.ToLowerInvariant(), sn = m.shader.name.ToLowerInvariant();
                    if (!(n.Contains("wood") || n.Contains("plank") || n.Contains("crate"))) continue;
                    if (sn.Contains("transparent") || sn.Contains("cutout") || sn.Contains("particle") || sn.Contains("decal") || sn.Contains("ui")) continue;
                    woodMat = m; break;
                }
            }
            catch { }
            if (woodMat == null) { woodMat = new UnityEngine.Material(Lit()); woodMat.color = new UnityEngine.Color(0.45f, 0.33f, 0.2f); }
            PostersPlugin.Log.LogInfo("[cartons] bois des pieds : " + woodMat.name + " (" + (woodMat.shader != null ? woodMat.shader.name : "?") + ")");
            return woodMat;
        }
        static UnityEngine.Material baseMat;
        static UnityEngine.Material BaseMat(Item it)
        {
            if (baseMat != null) return baseMat;
            foreach (var r in it.hidden) if (r != null && r.sharedMaterial != null && r.sharedMaterial.shader != null && !r.sharedMaterial.shader.name.ToLowerInvariant().Contains("transparent")) { baseMat = r.sharedMaterial; break; }
            if (baseMat == null) baseMat = Wood();
            PostersPlugin.Log.LogInfo("[cartons] matiere des pieds au sol : " + baseMat.name + " (" + (baseMat.shader != null ? baseMat.shader.name : "?") + ")");
            return baseMat;
        }
        // 0.1.108 : deux tasseaux en bois du sol jusqu'a mi-hauteur derriere le carton
        static void Legs(Item it, UnityEngine.Vector3 basePt, float W, float H)
        {
            try
            {
                float off = UnityEngine.Mathf.Min(0.3f, W * 0.32f), top = LegH + H * 0.45f;
                for (int s2 = -1; s2 <= 1; s2 += 2)
                {
                    var g = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); g.name = "TrainingDay_pied";
                    var c = g.GetComponent<UnityEngine.Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
                    g.transform.rotation = UnityEngine.Quaternion.LookRotation(it.fwd, UnityEngine.Vector3.up);
                    g.transform.position = basePt + it.right * (off * s2) + it.fwd * (0.005f + 0.025f) + UnityEngine.Vector3.up * (top / 2f);
                    g.transform.localScale = new UnityEngine.Vector3(0.045f, top, 0.045f);
                    g.transform.SetParent(it.root, true);
                    var r = g.GetComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = Wood(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    it.extra.Add(g);
                    // 0.1.109 : pied simple pose au sol sous chaque tasseau, matiere du support d'origine
                    var fo = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); fo.name = "TrainingDay_pied_sol";
                    var fc = fo.GetComponent<UnityEngine.Collider>(); if (fc != null) UnityEngine.Object.DestroyImmediate(fc);
                    fo.transform.rotation = UnityEngine.Quaternion.LookRotation(it.fwd, UnityEngine.Vector3.up);
                    fo.transform.position = basePt + it.right * (off * s2) + it.fwd * 0.03f + UnityEngine.Vector3.up * 0.02f;
                    fo.transform.localScale = new UnityEngine.Vector3(0.06f, 0.04f, 0.5f);
                    fo.transform.SetParent(it.root, true);
                    var fr = fo.GetComponent<UnityEngine.MeshRenderer>(); fr.sharedMaterial = BaseMat(it); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    it.extra.Add(fo);
                }
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[cartons] pieds : " + e.Message); }
        }
        // 0.1.108 : les zones de touche du jeu suivent la zone 10 du tireur
        static void MoveHit(Item it, UnityEngine.Vector3 z10)
        {
            try
            {
                var cols = new System.Collections.Generic.List<UnityEngine.Collider>();
                foreach (var c in it.root.GetComponentsInChildren<UnityEngine.Collider>(true)) if (c != null && !c.name.StartsWith("TrainingDay")) cols.Add(c);
                // 0.1.109 : la vraie zone touchee par les balles = collider actif (taille non nulle), de preference la plaque "plastic"
                UnityEngine.Collider refc = null; float bestv = 0f; var desc = new System.Collections.Generic.List<string>();
                foreach (var c in cols)
                {
                    var sz = c.bounds.size; bool on = c.enabled && c.gameObject.activeInHierarchy && sz.sqrMagnitude > 1e-6f;
                    desc.Add(c.name + (on ? " " + sz.ToString("F2") : " (inactif)"));
                    if (!on || c.isTrigger || !c.name.ToUpperInvariant().Contains("BALLISTIC")) continue;
                    float v = sz.x * sz.y + sz.z * sz.y; if (c.name.ToLowerInvariant().Contains("plastic")) v *= 100f;
                    if (v > bestv) { bestv = v; refc = c; }
                }
                if (refc == null) refc = it.col;
                PostersPlugin.Log.LogInfo("[cartons] " + it.root.name + " : colliders " + string.Join(", ", desc.ToArray()));
                var rb = refc.bounds; var delta = z10 - rb.center; delta -= it.fwd * UnityEngine.Vector3.Dot(delta, it.fwd);   // seulement de cote et en hauteur
                var ts = new System.Collections.Generic.List<UnityEngine.Transform>();
                foreach (var c in cols) { var tr = c.transform; if (tr == it.root || ts.Contains(tr)) continue; ts.Add(tr); }
                var keep = new System.Collections.Generic.List<UnityEngine.Transform>();
                foreach (var tr in ts) { bool child = false; for (var p = tr.parent; p != null && p != it.root; p = p.parent) if (ts.Contains(p)) { child = true; break; } if (!child) keep.Add(tr); }
                foreach (var tr in keep) { if (!moved.ContainsKey(tr)) moved[tr] = tr.position; tr.position += delta; }
                PostersPlugin.Log.LogInfo("[cartons] " + it.root.name + " : zone de touche " + refc.name + " " + rb.size.ToString("F2") + " deplacee de " + UnityEngine.Vector3.Dot(delta, it.right).ToString("F2") + " m de cote, " + delta.y.ToString("F2") + " m en hauteur (" + keep.Count + " objet(s))");
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[cartons] zone de touche : " + e.Message); }
        }
        static void Build(UnityEngine.Component range)
        {
            foreach (var it in items) { DropCopies(it); if (it.quad != null) UnityEngine.Object.Destroy(it.quad.gameObject); foreach (var r in it.hidden) if (r != null) r.enabled = true; foreach (var g in it.extra) if (g != null) UnityEngine.Object.Destroy(g); }
            items.Clear();
            foreach (var kv in moved) if (kv.Key != null) kv.Key.position = kv.Value;   // 0.1.108 : zones de touche remises a leur place d'origine avant de recommencer
            moved.Clear();
            var top = range.transform; while (top.parent != null && !top.name.StartsWith("12_shooting_range")) top = top.parent;
            UnityEngine.Transform area = null; foreach (var t in top.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "target_control_area") { area = t; break; }
            var roots = new System.Collections.Generic.List<UnityEngine.Transform>();
            foreach (var t in top.GetComponentsInChildren<UnityEngine.Transform>(false))
            {
                if (!t.name.StartsWith("Target", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (t.parent != null && t.parent.name.StartsWith("Target", System.StringComparison.OrdinalIgnoreCase)) continue;
                PostersPlugin.Log.LogInfo("[cartons] cible vue : " + Path(t));
                if (t.name.StartsWith("Target_stand", System.StringComparison.OrdinalIgnoreCase) && t.name.IndexOf("broken", System.StringComparison.OrdinalIgnoreCase) < 0) roots.Add(t);   // 0.1.89 : pas les cibles cassees
            }
            var cams = new System.Collections.Generic.List<UnityEngine.Camera>(); foreach (var c in top.GetComponentsInChildren<UnityEngine.Camera>(true)) if (c.name.Contains("camera_target")) cams.Add(c);
            UnityEngine.Vector3 shooter = area != null ? area.position : UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform.position : top.position;
            roots.Sort((a, b) => a.position.x.CompareTo(b.position.x));
            if (sh == null) { var all = UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Shader>(); foreach (var n in new[] { "Unlit/Transparent Cutout", "Legacy Shaders/Transparent/Cutout/Diffuse", "p0/Cutout/Bumped Diffuse Emissive", "p0/Cutout/Bumped Diffuse" }) { sh = UnityEngine.Shader.Find(n); if (sh == null) foreach (var x in all) if (x != null && x.name == n) { sh = x; break; } if (sh != null) break; } }   // 0.1.92 : Shader.Find ne voit pas tous les shaders du jeu   // 0.1.89 : emissif = carton eclaire meme au fond
            int k = 0;
            foreach (var root in roots)
            {
                UnityEngine.Collider col = null; float best = 0;
                foreach (var c in root.GetComponentsInChildren<UnityEngine.Collider>(true)) { if (c.isTrigger) continue; float v = c.bounds.size.x * c.bounds.size.y + c.bounds.size.z * c.bounds.size.y; if (c.name.ToUpperInvariant().Contains("COLLIDER")) v *= 10; if (v > best) { best = v; col = c; } }
                if (col == null) { PostersPlugin.Log.LogWarning("[cartons] pas de collider : " + Path(root)); continue; }
                var b = col.bounds; bool seen = cams.Count == 0;
                foreach (var c in cams) { var vp = c.WorldToViewportPoint(b.center); if (vp.z > 0 && vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f) seen = true; }
                float dist = UnityEngine.Vector3.Distance(new UnityEngine.Vector3(b.center.x, 0, b.center.z), new UnityEngine.Vector3(shooter.x, 0, shooter.z));
                if (!seen) { PostersPlugin.Log.LogInfo("[cartons] ignoree (hors des teles, " + dist.ToString("F1") + " m) : " + Path(root)); continue; }   // 0.1.89 : celles des cotes ne servent pas
                var it = new Item { root = root, col = col, idx = k++ };
                var bb = b; bb.Expand(0.15f);
                foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(false))
                    if (bb.Contains(r.bounds.center) && r.bounds.size.y > b.size.y * 0.5f) { r.enabled = false; it.hidden.Add(r); }
                // orientation : face au pas de tir
                var fwd = b.center - shooter; fwd.y = 0; if (fwd.sqrMagnitude < 1e-4f) fwd = root.forward; fwd.Normalize();
                var rot = UnityEngine.Quaternion.LookRotation(fwd, UnityEngine.Vector3.up); var right = rot * UnityEngine.Vector3.right;
                var d = D[IdOf(it)];
                float H = b.size.y * Scale, px = H / d.y, W = d.x * px;   // 0.1.89 : un peu plus petit
                float depth = UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(b.extents, new UnityEngine.Vector3(UnityEngine.Mathf.Abs(fwd.x), 0, UnityEngine.Mathf.Abs(fwd.z))));
                it.anchor = b.center; it.fwd = fwd; it.right = right; it.px = px; it.depth = depth; it.d = d; it.bot = b.min.y;
                var go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); go.name = "TrainingDay_carton";
                var mc = go.GetComponent<UnityEngine.Collider>(); if (mc != null) UnityEngine.Object.DestroyImmediate(mc);
                go.transform.rotation = rot;
                var m = new UnityEngine.Material(sh); SetTex(m, Tex(IdOf(it))); if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.5f);
                if (items.Count == 0) { var pr = new System.Collections.Generic.List<string>(); for (int q = 0; q < sh.GetPropertyCount(); q++) pr.Add(sh.GetPropertyName(q)); PostersPlugin.Log.LogInfo("[cartons] proprietes du shader : " + string.Join(", ", pr.ToArray())); }
                it.quad = go.GetComponent<UnityEngine.MeshRenderer>(); it.quad.sharedMaterial = m; it.quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                items.Add(it);
                LitOne(it);
                PostersPlugin.Log.LogInfo("[cartons] " + Path(root) + " (" + dist.ToString("F1") + " m) : collider " + col.name + " " + b.size.ToString("F2") + ", " + it.hidden.Count + " rendu(s) caches, carton " + IdOf(it) + " " + W.ToString("F2") + "x" + H.ToString("F2") + " m");
            }
            ApplyLit();
            // 0.1.108 : carton centre sur ses deux pieds en bois, bas du carton a hauteur fixe ; au moins 30 cm entre deux cartons
            var sc = new float[items.Count]; for (int i = 0; i < sc.Length; i++) sc[i] = 1f;
            if (items.Count > 1)
            {
                var r0 = items[0].right; var ord = new System.Collections.Generic.List<int>(); for (int i = 0; i < items.Count; i++) ord.Add(i);
                ord.Sort((x, y) => UnityEngine.Vector3.Dot(items[x].anchor, r0).CompareTo(UnityEngine.Vector3.Dot(items[y].anchor, r0)));
                for (int k2 = 0; k2 + 1 < ord.Count; k2++)
                {
                    Item A = items[ord[k2]], B = items[ord[k2 + 1]];
                    float gap = UnityEngine.Vector3.Dot(B.anchor - A.anchor, r0), need = A.d.x / 2f * A.px + B.d.x / 2f * B.px;
                    PostersPlugin.Log.LogInfo("[cartons] ecart " + IdOf(A) + " / " + IdOf(B) + " : " + gap.ToString("F2") + " m, place prise " + need.ToString("F2") + " m");
                    if (need + Gap > gap && need > 0.01f) { float f = UnityEngine.Mathf.Clamp((gap - Gap) / need, 0.5f, 1f); sc[ord[k2]] = UnityEngine.Mathf.Min(sc[ord[k2]], f); sc[ord[k2 + 1]] = UnityEngine.Mathf.Min(sc[ord[k2 + 1]], f); }
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i]; var d = it.d; float px = it.px * sc[i], H = d.y * px, W = d.x * px;
                var up = UnityEngine.Vector3.up;
                var basePt = new UnityEngine.Vector3(it.anchor.x, it.bot, it.anchor.z) - it.fwd * (it.depth + 0.004f);   // pied de la cible, juste devant l'ancienne zone de touche
                var pos = basePt + up * (LegH + H / 2f);
                var t = it.quad.transform; t.position = pos; t.localScale = new UnityEngine.Vector3(W, H, 1f); t.SetParent(it.root, true);
                Thick(it);
                Legs(it, basePt, W, H);
                // zone 10 du tireur sur ce carton : on y amene les zones de touche du jeu (score, defis, impacts)
                var z10 = pos + it.right * ((d.z - d.x / 2f) * px) + up * ((d.y / 2f - d.w) * px);
                MoveHit(it, z10);
                { var zg = new UnityEngine.GameObject("TrainingDay_zone10"); zg.transform.SetParent(it.root, false); zg.transform.position = z10; zg.transform.rotation = t.rotation; it.extra.Add(zg); it.z10t = zg.transform; }   // 0.1.111 : point vise du carton, pour les defis
                PostersPlugin.Log.LogInfo("[cartons] " + it.root.name + " : " + IdOf(it) + " pose " + W.ToString("F2") + "x" + H.ToString("F2") + " m, centre sur ses pieds" + (sc[i] < 1f ? " (reduit x" + sc[i].ToString("F2") + " pour le voisin)" : ""));
            }
            PostersPlugin.Log.LogInfo("[cartons] " + items.Count + " cible(s) du fond remplacee(s) (shader " + (sh != null ? sh.name : "?") + ")");
            // 0.1.186 : preparation etalee sur plusieurs images (avant : ~650 ms d'un coup, ca figeait le jeu en entrant dans la planque)
            { var sw = System.Diagnostics.Stopwatch.StartNew(); foreach (var it in items) { Prep(it); Opaque(IdOf(it), 0.5f, 0.5f); HostageAt(IdOf(it), 0.5f, 0.5f); } PostersPlugin.Log.LogInfo("[trous] cartons prets a etre perces (" + sw.ElapsedMilliseconds + " ms, d'un coup comme en 0.1.185)"); }
            SpotterScope.WarmBanners();   // 0.1.199 : retour a la preparation d'un coup (comme en 0.1.185)
            // 0.1.96 : les teles restent fixes et droites (orientation et zoom d'origine, aucun suivi) ;
            // on recule / centre seulement la camera dans son propre axe pour que le carton remplisse l'ecran, comme la cible d'origine
            foreach (var c in cams)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                if (c.GetComponent<TvDimmer>() == null) c.gameObject.AddComponent<TvDimmer>();
                Item bi = null; float ba = 0.9f;
                foreach (var it in items) { if (it.quad == null) continue; var vp = c.WorldToViewportPoint(it.quad.bounds.center); if (vp.z <= 0) continue; float dv = new UnityEngine.Vector2(vp.x - 0.5f, vp.y - 0.5f).magnitude; if (dv < ba) { ba = dv; bi = it; } }
                if (bi == null) { PostersPlugin.Log.LogInfo("[cartons] " + c.name + " : aucun carton en face"); continue; }
                var qb = bi.quad.bounds; var cc = bi.col.bounds.center;
                { var so = c.GetComponent<TvSolo>() ?? c.gameObject.AddComponent<TvSolo>(); so.mine = bi; }   // 0.1.110 : rien autour sur la tele
                // 0.1.97 : camera bien en face du carton (perpendiculaire, a niveau, sans roulis), comme une vraie camera de stand
                var fq = bi.quad.transform.forward; fq.y = 0f; if (fq.sqrMagnitude < 1e-4f) fq = c.transform.forward; fq.Normalize();
                if (UnityEngine.Vector3.Dot(fq, c.transform.forward) < 0f) fq = -fq;
                var e0 = c.transform.eulerAngles; float dev = UnityEngine.Vector3.Angle(c.transform.forward, fq);
                c.transform.rotation = UnityEngine.Quaternion.LookRotation(fq, UnityEngine.Vector3.up);
                PostersPlugin.Log.LogInfo("[cartons] " + c.name + " : angle d'origine " + e0.ToString("F1") + ", ecart " + dev.ToString("F1") + " deg -> mise en face " + c.transform.eulerAngles.ToString("F1"));
                var f = c.transform.forward;
                bool bas = c.name.StartsWith("01_") || c.name.StartsWith("03_");   // 0.1.98 : les deux teles du bas (01 = bas gauche, 03 = bas droite), le bord du haut mange l'image
                var P = new UnityEngine.Vector3(qb.center.x, qb.center.y + qb.size.y * (bas ? 0.09f : 0.04f), qb.center.z);   // 0.1.108 : tele centree sur le carton entier   // 0.1.97 : carton un poil plus bas, le haut bien visible   // centre de la silhouette (zone 10) a la hauteur du milieu du carton
                float d = (qb.size.y * (c.name.StartsWith("03_") ? 0.49f : 0.52f)) / UnityEngine.Mathf.Tan(c.fieldOfView * 0.5f * UnityEngine.Mathf.Deg2Rad);
                var p0 = c.transform.position; c.transform.position = P - f * d;
                PostersPlugin.Log.LogInfo("[cartons] " + c.name + " -> " + Path(bi.root) + " : tele fixe (fov " + c.fieldOfView.ToString("F0") + "), recul " + UnityEngine.Vector3.Distance(p0, c.transform.position).ToString("F2") + " m, distance " + d.ToString("F2") + " m");
            }
        }
        static bool nightNow { get { return night; } }
        internal const float Scale = 0.92f;   // 0.1.89 : carton = 80 % de la hauteur de la cible du jeu (le PDA utilise la meme valeur)
        // 0.1.99 : traces de balles sur les cartons (vues aussi par les teles, qui filment le carton)
        // 0.1.104 : retour aux trous de la 0.1.102 (rond noir + anneau clair), valides en jeu
        const float HoleSize = 0.034f; const int HoleMax = 80;
        static UnityEngine.Material holeMat; static readonly System.Collections.Generic.Dictionary<string, byte[]> mask = new System.Collections.Generic.Dictionary<string, byte[]>();
        static readonly System.Collections.Generic.Dictionary<string, int> maskW = new System.Collections.Generic.Dictionary<string, int>();
        static int holesLogged;
        // 0.1.110 : touche de nettoyage (F9) : enleve tous les trous des cartons
        internal static int ClearHoles()
        {
            int n = 0;
            foreach (var it in items) { foreach (var h in it.holes) if (h != null) UnityEngine.Object.Destroy(h); it.holes.Clear(); n += it.nHoles; it.nHoles = 0; Renew(it); }   // 0.1.114 : le carton redevient neuf (images deja pretes, aucun a-coup)
            return n;
        }
        // 0.1.113 : trous traversants : chaque carton touche a sa propre copie d'image (avant + tranche/dos), percee a chaque balle
        static UnityEngine.Texture2D Copy(string id, bool msk)
        {
            var t = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true); UnityEngine.ImageConversion.LoadImage(t, Res.Bytes("tgt_" + id + ".png"), false);
            var px = msk ? t.GetPixels32() : null;   /* 0.1.189 : rien a recalculer pour l'image normale */
            if (msk) for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (msk) { int n = (c.r * 7 + c.g * 13 + c.b * 3) % 17; px[i] = new UnityEngine.Color32((byte)(150 + n), (byte)(118 + n), (byte)(80 + n / 2), c.a); }
                /* 0.1.189 : images deja eclaircies */
            }
            if (msk) t.SetPixels32(px); t.filterMode = UnityEngine.FilterMode.Trilinear; t.anisoLevel = 8; t.mipMapBias = -1f; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; t.Apply(true, false);   // 0.1.115 : plus net de loin (les petits trous ne se fondent plus)
            return t;
        }
        // 0.1.114 : copies pretes des le chargement du stand (plus d'a-coup au premier impact) ; version sombre pour les teles tenue a jour avec
        static void Prep(Item it)
        {
            if (it.ftex != null || it.quad == null) return;
            try
            {
                string id = IdOf(it);
                it.ftex = Copy(id, false); it.mtex = Copy(id, true); it.fpx = it.ftex.GetPixels32(); it.mpx = it.mtex.GetPixels32();
                it.dpx = new UnityEngine.Color32[it.fpx.Length]; for (int i = 0; i < it.fpx.Length; i++) { var c = it.fpx[i]; it.dpx[i] = new UnityEngine.Color32((byte)(c.r * TvDim), (byte)(c.g * TvDim), (byte)(c.b * TvDim), c.a); }
                it.dtex = new UnityEngine.Texture2D(it.ftex.width, it.ftex.height, UnityEngine.TextureFormat.RGBA32, true); it.dtex.SetPixels32(it.dpx); it.dtex.filterMode = UnityEngine.FilterMode.Trilinear; it.dtex.anisoLevel = 8; it.dtex.mipMapBias = -1f; it.dtex.wrapMode = UnityEngine.TextureWrapMode.Clamp; it.dtex.Apply(true, false);
                it.forig = (UnityEngine.Color32[])it.fpx.Clone(); it.morig = (UnityEngine.Color32[])it.mpx.Clone(); it.dorig = (UnityEngine.Color32[])it.dpx.Clone();
                UnityEngine.Texture of = Tex(id), om = Mask(id);
                foreach (var r in it.quad.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var m = r.sharedMaterial; if (m == null) continue; if (m.mainTexture == of) SetTex(m, it.ftex); else if (m.mainTexture == om) SetTex(m, it.mtex); }
                dim[it.ftex] = it.dtex;
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[trous] preparation : " + e.Message); }
        }
        static bool anyDirty; static float lastFlush;
        static void Hollow(Item it, float u, float v, float diamM)
        {
            try
            {
                if (it.ftex == null) Prep(it); if (it.ftex == null) return;
                int W = it.ftex.width, H = it.ftex.height; float qh = UnityEngine.Mathf.Max(0.1f, it.quad.transform.lossyScale.y), pxm = H / qh;
                float rp = UnityEngine.Mathf.Max(1.2f, diamM * 0.5f * pxm), wipe = UnityEngine.Mathf.Max(2.5f, 0.0045f * pxm), fray = rp * 0.7f + 1f;
                int R = UnityEngine.Mathf.CeilToInt(rp * 1.2f + UnityEngine.Mathf.Max(wipe, fray)) + 1, cx = (int)(u * W), cy = (int)(v * H);
                var rnd = new System.Random(cx * 7919 + cy * 31 + it.nHoles); var jag = new float[16]; for (int k = 0; k < 16; k++) jag[k] = 0.85f + 0.3f * (float)rnd.NextDouble();
                for (int y = cy - R; y <= cy + R; y++)
                {
                    if (y < 0 || y >= H) continue;
                    for (int x = cx - R; x <= cx + R; x++)
                    {
                        if (x < 0 || x >= W) continue;
                        float dx = x - cx, dy = y - cy, d = UnityEngine.Mathf.Sqrt(dx * dx + dy * dy), a = (UnityEngine.Mathf.Atan2(dy, dx) / (2f * UnityEngine.Mathf.PI) + 0.5f) * 16f; int i0 = (int)a % 16, i1 = (i0 + 1) % 16;
                        float rr = rp * UnityEngine.Mathf.Lerp(jag[i0], jag[i1], a - (int)a); int i = y * W + x;
                        if (d < rr) { it.fpx[i].a = 0; it.mpx[i].a = 0; it.dpx[i].a = 0; continue; }
                        // face : fin anneau gris fonce laisse par la balle (plomb et graisse), seulement sur le carton
                        if (d < rr + wipe && it.fpx[i].a > 0) { float k = 1f - (d - rr) / wipe; k = UnityEngine.Mathf.Clamp01(k * 1.6f); float f = 1f - 0.78f * k; it.fpx[i].r = (byte)(it.fpx[i].r * f); it.fpx[i].g = (byte)(it.fpx[i].g * f); it.fpx[i].b = (byte)(it.fpx[i].b * f); it.dpx[i].r = (byte)(it.dpx[i].r * f); it.dpx[i].g = (byte)(it.dpx[i].g * f); it.dpx[i].b = (byte)(it.dpx[i].b * f); }
                        // dos : fibres arrachees vers l'exterieur, plus claires et effilochees
                        if (d < rr + fray && it.mpx[i].a > 0) { int h = (x * 73856093) ^ (y * 19349663); float k = (1f - (d - rr) / fray) * (0.5f + ((h >> 3) & 7) / 14f); int add = (int)(45f * k); it.mpx[i].r = (byte)UnityEngine.Mathf.Min(255, it.mpx[i].r + add); it.mpx[i].g = (byte)UnityEngine.Mathf.Min(255, it.mpx[i].g + add); it.mpx[i].b = (byte)UnityEngine.Mathf.Min(255, it.mpx[i].b + add * 0.8f); }
                    }
                }
                it.dirty = true; anyDirty = true;   // 0.1.115 : envoi a la carte graphique a l'image suivante (Tick), pas pendant le tir
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[trous] perce : " + e.Message); }
        }
        // les images ne sont renvoyees a la carte graphique qu'une fois toutes les 0,06 s, meme en rafale
        internal static void Flush(bool force)
        {
            if (!anyDirty || (!force && UnityEngine.Time.unscaledTime - lastFlush < 0.06f)) return;
            lastFlush = UnityEngine.Time.unscaledTime; anyDirty = false;
            foreach (var it in items)
            {
                if (!it.dirty || it.ftex == null) continue; it.dirty = false;
                try { it.ftex.SetPixels32(it.fpx); it.ftex.Apply(true, false); it.mtex.SetPixels32(it.mpx); it.mtex.Apply(true, false); it.dtex.SetPixels32(it.dpx); it.dtex.Apply(true, false); }
                catch (System.Exception e) { PostersPlugin.Log.LogWarning("[trous] envoi : " + e.Message); }
            }
        }
        static void Renew(Item it)
        {
            if (it.ftex == null || it.forig == null) return;
            System.Array.Copy(it.forig, it.fpx, it.fpx.Length); System.Array.Copy(it.morig, it.mpx, it.mpx.Length); System.Array.Copy(it.dorig, it.dpx, it.dpx.Length);
            it.dirty = true; anyDirty = true; Flush(true);
        }
        static void DropCopies(Item it)
        {
            if (it.ftex == null) return;
            try
            {
                string id = IdOf(it); UnityEngine.Texture of = Tex(id), om = Mask(id);
                if (it.quad != null) foreach (var r in it.quad.GetComponentsInChildren<UnityEngine.Renderer>(true)) { var m = r.sharedMaterial; if (m == null) continue; if (m.mainTexture == it.ftex) SetTex(m, (UnityEngine.Texture2D)of); else if (m.mainTexture == it.mtex) SetTex(m, (UnityEngine.Texture2D)om); }
            }
            catch { }
            dim.Remove(it.ftex); UnityEngine.Object.Destroy(it.ftex); if (it.mtex != null) UnityEngine.Object.Destroy(it.mtex); if (it.dtex != null) UnityEngine.Object.Destroy(it.dtex);
            it.ftex = null; it.mtex = null; it.dtex = null; it.fpx = null; it.mpx = null; it.dpx = null; it.forig = null; it.morig = null; it.dorig = null;
        }
        static UnityEngine.Material HoleMat()
        {
            if (holeMat != null) return holeMat;
            const int N = 64; var t = new UnityEngine.Texture2D(N, N, UnityEngine.TextureFormat.RGBA32, false); var px = new UnityEngine.Color32[N * N];   // 0.1.101 : sans mipmaps, sinon le trou s'efface de loin (lunette)
            var rnd = new System.Random(1234); var ra = new float[24]; var rb = new float[24]; for (int i = 0; i < 24; i++) { ra[i] = (float)rnd.NextDouble(); rb[i] = (float)rnd.NextDouble(); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f, r = UnityEngine.Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = (UnityEngine.Mathf.Atan2(dy, dx) / (2f * UnityEngine.Mathf.PI) + 0.5f) * 24f; int i0 = (int)a % 24, i1 = (i0 + 1) % 24; float f = a - (int)a;
                float core = 0.40f + 0.10f * UnityEngine.Mathf.Lerp(ra[i0], ra[i1], f), ring = 0.66f + 0.18f * UnityEngine.Mathf.Lerp(rb[i0], rb[i1], f);
                UnityEngine.Color32 c;
                if (r < core) c = new UnityEngine.Color32(0, 0, 0, 0);   // 0.1.113 : le trou est vide (on voit a travers)
                else if (r < ring) { byte g = (byte)UnityEngine.Mathf.Lerp(60f, 120f, (r - core) / (ring - core)); c = new UnityEngine.Color32(g, (byte)(g * 0.93f), (byte)(g * 0.85f), 255); }   // carton dechire / trace de la balle
                else c = new UnityEngine.Color32(0, 0, 0, 0);
                px[y * N + x] = c;
            }
            t.SetPixels32(px); t.filterMode = UnityEngine.FilterMode.Bilinear; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; t.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset; t.Apply(true, true);
            holeMat = new UnityEngine.Material(sh); holeMat.mainTexture = t; if (holeMat.HasProperty("_Cutoff")) holeMat.SetFloat("_Cutoff", 0.5f); holeMat.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset;
            return holeMat;
        }
        static bool Opaque(string id, float u, float v)
        {
            byte[] a; int w;
            if (!mask.TryGetValue(id, out a))
            {
                var t = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false); UnityEngine.ImageConversion.LoadImage(t, Res.Bytes("tgt_" + id + ".png"), false);
                var p = t.GetPixels32(); a = new byte[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = p[i].a; w = t.width; UnityEngine.Object.Destroy(t);
                mask[id] = a; maskW[id] = w;
            }
            w = maskW[id]; int h = a.Length / w; int x = UnityEngine.Mathf.Clamp((int)(u * w), 0, w - 1), y = UnityEngine.Mathf.Clamp((int)(v * h), 0, h - 1);
            return a[y * w + x] >= 128;
        }
        // 0.1.160 : otage touche = tir rate. Masque de l'otage (otg_<id>.png, alpha) detoure au pixel ; le trou compte s'il mord l'otage
        static readonly System.Collections.Generic.Dictionary<string, byte[]> otg = new System.Collections.Generic.Dictionary<string, byte[]>();
        static readonly System.Collections.Generic.Dictionary<string, int> otgW = new System.Collections.Generic.Dictionary<string, int>();
        internal static bool LastHostage; internal static UnityEngine.Transform LastHostageT;
        static bool HostageAt(string id, float u, float v)
        {
            byte[] a;
            if (!otg.TryGetValue(id, out a))
            {
                a = null; int w0 = 1;
                if (System.Array.IndexOf(Otage, id) >= 0)
                {
                    var b = Res.Bytes("otg_" + id + ".png");
                    if (b != null) { var t = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false); UnityEngine.ImageConversion.LoadImage(t, b, false); var p = t.GetPixels32(); a = new byte[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = p[i].a; w0 = t.width; UnityEngine.Object.Destroy(t); }
                }
                otg[id] = a; otgW[id] = w0;
            }
            if (a == null || u < 0f || u > 1f || v < 0f || v > 1f) return false;
            int w = otgW[id], h = a.Length / w; int x = UnityEngine.Mathf.Clamp((int)(u * w), 0, w - 1), y = UnityEngine.Mathf.Clamp((int)(v * h), 0, h - 1);
            return a[y * w + x] >= 128;
        }
        internal static UnityEngine.Transform Hole(UnityEngine.Vector3 start, UnityEngine.Vector3 hit, UnityEngine.Vector3 dir, out UnityEngine.Vector3 at)
        {
            at = hit; LastHostage = false; LastHostageT = null;
            if (items.Count == 0 || sh == null) return null;
            // 0.1.100 : le carton est plus large que la cible du jeu (bras, arme) : on suit la trajectoire de la balle jusqu'au plan du carton,
            // quoi qu'elle ait touche derriere (mur, rien du tout)
            float L = (hit - start).magnitude + 0.3f; UnityEngine.Vector3 bestP = hit; Item it = null, edgeIt = null; UnityEngine.Vector3 edgeL = UnityEngine.Vector3.zero; UnityEngine.Vector3 l = UnityEngine.Vector3.zero; float bestT = float.MaxValue; string id = null;
            foreach (var c in items)
            {
                if (c.quad == null) continue; var q0 = c.quad.transform; var n0 = q0.forward; float dn0 = UnityEngine.Vector3.Dot(dir, n0); if (dn0 < 0.1f) continue;
                // 0.1.118 : on part du point ou la balle a fini (mur, plaque) et on remonte sa trajectoire jusqu'au carton : precis au millimetre
                float sb = UnityEngine.Vector3.Dot(hit - q0.position, n0) / dn0; if (sb < -0.05f || sb > L) continue;
                var pp = hit - dir * sb; float t = (pp - start).magnitude; if (t >= bestT) continue;
                var l0 = q0.InverseTransformPoint(pp); if (l0.x < -0.5f || l0.x > 0.5f || l0.y < -0.5f || l0.y > 0.5f) continue;
                string id0 = IdOf(c);
                if (!Opaque(id0, l0.x + 0.5f, l0.y + 0.5f))
                {
                    // 0.1.114 : balle a cheval sur le bord : elle mord une encoche dans la decoupe (sans compter comme touche)
                    var ls0 = q0.lossyScale; float ex = Diam() * 0.5f / UnityEngine.Mathf.Max(0.05f, ls0.x), ey = Diam() * 0.5f / UnityEngine.Mathf.Max(0.05f, ls0.y); bool near = false;
                    for (int k = 0; k < 8 && !near; k++) { float a = k * UnityEngine.Mathf.PI / 4f; if (Opaque(id0, l0.x + 0.5f + UnityEngine.Mathf.Cos(a) * ex, l0.y + 0.5f + UnityEngine.Mathf.Sin(a) * ey)) near = true; }
                    if (near && edgeIt == null) { edgeIt = c; edgeL = l0; }
                    else if (holesLogged++ < 2000) PostersPlugin.Log.LogInfo("[trous] " + c.root.name + " : balle dans le vide a cote de la silhouette (" + (l0.x + 0.5f).ToString("F2") + " / " + (l0.y + 0.5f).ToString("F2") + ")");
                    continue;
                }
                it = c; l = l0; bestT = t; id = id0; bestP = pp;
            }
            if (it == null)
            {
                if (edgeIt != null) { Hollow(edgeIt, edgeL.x + 0.5f, edgeL.y + 0.5f, Diam()); edgeIt.nHoles++; if (holesLogged++ < 2000) PostersPlugin.Log.LogInfo("[trous] " + edgeIt.root.name + " : encoche dans le bord (" + (edgeL.x + 0.5f).ToString("F2") + " / " + (edgeL.y + 0.5f).ToString("F2") + ")"); }
                return null;
            }
            at = bestP;
            var q = it.quad.transform;
            var swH = System.Diagnostics.Stopwatch.StartNew(); Hollow(it, l.x + 0.5f, l.y + 0.5f, Diam()); it.nHoles++; HollowMs = swH.ElapsedMilliseconds; swH.Reset(); swH.Start();   // 0.1.114 : vrai trou dessine dans le carton, plus de pastille collee
            try { SpotterScope.Focus(it.quad.gameObject, q.TransformPoint(new UnityEngine.Vector3(l.x, l.y, 0f))); } catch (System.Exception e) { PostersPlugin.Log.LogWarning("[trous] zoom : " + e.Message); }   // 0.1.102 : la tele du carton zoome sur le trou, comme pour les affiches
            FocusMs = swH.ElapsedMilliseconds;
            if (holesLogged++ < 2000) PostersPlugin.Log.LogInfo("[trous] " + it.root.name + " (" + id + ") : trou de " + (Diam() * 1000f).ToString("0.#") + " mm en " + (l.x + 0.5f).ToString("F2") + " / " + (l.y + 0.5f).ToString("F2") + " (" + it.nHoles + " sur ce carton)");
            try
            {
                // 0.1.160 : centre du trou + 8 points sur son bord : si un seul mord l'otage, l'otage est touche
                float hu = l.x + 0.5f, hv = l.y + 0.5f; var lsH = q.lossyScale; float rx = Diam() * 0.5f / UnityEngine.Mathf.Max(0.05f, lsH.x), ry = Diam() * 0.5f / UnityEngine.Mathf.Max(0.05f, lsH.y);
                bool ho = HostageAt(id, hu, hv);
                for (int k = 0; k < 8 && !ho; k++) { float a = k * UnityEngine.Mathf.PI / 4f; ho = HostageAt(id, hu + UnityEngine.Mathf.Cos(a) * rx, hv + UnityEngine.Mathf.Sin(a) * ry); }
                if (ho) { LastHostage = true; LastHostageT = it.z10t; PostersPlugin.Log.LogInfo("[otage] OTAGE TOUCHE : " + it.root.name + " (" + id + ") en " + hu.ToString("F2") + " / " + hv.ToString("F2")); }
                else if (System.Array.IndexOf(Otage, id) >= 0) PostersPlugin.Log.LogInfo("[otage] " + id + " : otage epargne (" + hu.ToString("F2") + " / " + hv.ToString("F2") + ")");
            }
            catch (System.Exception e) { PostersPlugin.Log.LogWarning("[otage] " + e.Message); }
            return it.z10t;
        }
        internal static long HollowMs, FocusMs;
        // 0.1.134 : diametre reel de chaque calibre (vanilla) ; calibres modes : nombre lu dans le nom, sinon valeur du jeu
        static readonly System.Collections.Generic.Dictionary<string, float> RealCal = new System.Collections.Generic.Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            { "Caliber9x18PM", 9.27f }, { "Caliber9x19PARA", 9.01f }, { "Caliber9x21", 9.03f }, { "Caliber9x33R", 9.07f }, { "Caliber762x25TT", 7.87f },
            { "Caliber1143x23ACP", 11.48f }, { "Caliber127x33", 12.7f }, { "Caliber46x30", 4.65f }, { "Caliber57x28", 5.7f }, { "Caliber545x39", 5.6f },
            { "Caliber556x45NATO", 5.7f }, { "Caliber762x35", 7.82f }, { "Caliber762x39", 7.92f }, { "Caliber762x51", 7.82f }, { "Caliber762x54R", 7.92f },
            { "Caliber68x51", 7.0f }, { "Caliber86x70", 8.59f }, { "Caliber9x39", 9.25f }, { "Caliber366TKM", 9.55f }, { "Caliber127x55", 12.7f },
            { "Caliber127x99", 12.95f }, { "Caliber93x64", 9.3f }, { "Caliber12g", 18.5f }, { "Caliber20g", 15.6f }, { "Caliber23x75", 23.0f },
            { "Caliber26x75", 26.5f }, { "Caliber30x29", 30f }, { "Caliber40x46", 40f }, { "Caliber40mmRU", 40f }
        };
        // 0.1.135 : diametre reel lu dans le NOM de la munition (vanilla + mods de PraED-lab), valeurs standard des calibres
        static readonly string[] NamePre = { "12.7x55", "12/70", "20/70", "23x75", "25x59", "26x75", "4.6x30", "40x46", "40x53", "40mm", "5.45x39", "5.56x45", "5.7x28", "5.8x42", "6.8x51", "6x38", "7.62x25", "7.62x39", "7.62x51", "7.62x54", "7.92x57", "9x18", "9x19", "9x21", "9x39", "9.3x64", "10mm", ".300", ".308", ".338", ".357", ".366", ".40s&w", ".408", ".410", ".44", ".45-70", ".45acp", ".458", ".50ae", ".50bmg", ".50beowulf", ".700", "fusée", "disque20x1" };
        static readonly float[] NameMm = { 12.7f, 18.5f, 15.6f, 23f, 25f, 26.5f, 4.65f, 40f, 40f, 40f, 5.6f, 5.7f, 5.7f, 6.0f, 7.0f, 6.17f, 7.87f, 7.92f, 7.82f, 7.92f, 8.2f, 9.27f, 9.01f, 9.03f, 9.25f, 9.3f, 10.17f, 7.82f, 7.82f, 8.61f, 9.07f, 9.55f, 10.17f, 10.36f, 10.4f, 10.9f, 11.63f, 11.48f, 11.63f, 12.7f, 12.95f, 12.7f, 17.8f, 26.5f, 20f };
        static float NameMmOf(string nm, out bool pellets)
        {
            pellets = false; if (string.IsNullOrEmpty(nm)) return -1f;
            string n = nm.ToLowerInvariant().Replace(",", ".").Replace(" ", "").Replace("×", "x");
            pellets = AmmoCard.LastProj > 1 && (n.Contains("chevrotine") || n.Contains("buckshot") || n.Contains("shrapnel") || n.Contains("birdshot") || n.Contains("canister") || n.Contains("beehive") || n.Contains("chette") || n.Contains("shotshell") || n.Contains("cerberus"));
            if (pellets)
            {
                string sp = nm.ToLowerInvariant().Replace(",", ".");   // 0.1.136 : on garde les espaces pour trouver la taille du plomb (« 12/70 7mm Buckshot »)
                foreach (System.Text.RegularExpressions.Match pm in System.Text.RegularExpressions.Regex.Matches(sp, @"(?<![\d./x])(\d+(?:\.\d+)?)\s?mm")) { float pv; if (float.TryParse(pm.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pv) && pv > 1f && pv < 12f) return pv; }
                if (n.Contains("chette")) return 2.5f; if (n.Contains("birdshot") || n.Contains("shotshell")) return 2.5f; if (n.Contains("000")) return 9.1f; return 8.4f;
            }
            if (n.Contains(".22") || n.Contains("22lr")) return 5.7f;
            for (int i = 0; i < NamePre.Length; i++) if (n.StartsWith(NamePre[i])) return NameMm[i];
            return -1f;
        }
        static float RealMm()
        {
            { bool pel; float nmm = NameMmOf(AmmoCard.LastName, out pel); if (nmm > 0f) return nmm; }
            string cal = AmmoCard.LastCal ?? ""; float g = AmmoCard.LastDiam, d;
            bool shot = cal.EndsWith("g", StringComparison.OrdinalIgnoreCase) || cal.IndexOf("23x75", StringComparison.OrdinalIgnoreCase) >= 0;
            if (shot && AmmoCard.LastProj > 1) return g > 1f && g < 12f ? g : 8.4f;   // chevrotine : un plomb
            if (RealCal.TryGetValue(cal, out d)) return d;
            var m = System.Text.RegularExpressions.Regex.Match(cal, @"(\d+)(?:x|mm|$)");   // calibre mode : 65x48 -> 6.5, 300 -> 7.62 non : on lit simplement le chiffre
            if (m.Success) { string n = m.Groups[1].Value; float v; if (float.TryParse(n, out v)) { if (n.Length == 2 && v >= 40f) v /= 10f; else if (n.Length == 3) v = v >= 100f && n[0] == '1' ? v / 10f : v / 100f; else if (n.Length == 4) v /= 100f; if (v > 2f && v < 60f) return v; } }
            return g > 1f && g < 60f ? g : 8f;
        }
        static float Diam() { float r = RealMm(); if (lastCalLog != AmmoCard.LastName + AmmoCard.LastProj) { lastCalLog = AmmoCard.LastName + AmmoCard.LastProj; PostersPlugin.Log.LogInfo("[trous] " + AmmoCard.LastName + " / calibre " + AmmoCard.LastCal + " (" + AmmoCard.LastProj + " projectile(s), jeu " + AmmoCard.LastDiam.ToString("0.##") + " mm) -> reel " + r.ToString("0.##") + " mm, trou " + (2.3f * r).ToString("0.#") + " mm"); } return 2.3f * r / 1000f; }   // 0.1.134 : trou = 2 fois le calibre reel ; 0.1.148 : 2,3 fois
        static string lastCalLog = "";
          // 0.1.114 : diametre du trou = calibre de la balle
        static void SetTex(UnityEngine.Material m, UnityEngine.Texture2D t)
        {
            m.mainTexture = t; m.color = new UnityEngine.Color(1.15f, 1.15f, 1.15f, 1f);
            foreach (var p in new[] { "_EmissionMap", "_Illum", "_EmissiveMap" }) if (m.HasProperty(p)) m.SetTexture(p, t);
            foreach (var p in new[] { "_EmissionColor", "_EmissiveColor" }) if (m.HasProperty(p)) m.SetColor(p, new UnityEngine.Color(0.55f, 0.55f, 0.55f, 1f));
            if (m.HasProperty("_EmissionPower")) m.SetFloat("_EmissionPower", 0.55f);
            m.EnableKeyword("_EMISSION");
        }
    }
}
