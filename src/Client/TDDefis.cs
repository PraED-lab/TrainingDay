using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // ===== Fenetre des defis (maquette « DefisD » du canevas) =====
    public class TD : MonoBehaviour
    {
        internal static TD Me; internal static bool Open { get { return Me != null || TDResult.Me != null || TDCards.Me != null || TDSerie.Me != null; } }
        internal static readonly Color Gold = Res.C("#e2c27a"), Silver = Res.C("#c9ccd0"), Bronze = Res.C("#b58a62"), Plat = Res.C("#8fc3d6"), Green = Res.C("#9fe3b0"),
            Txt = Res.C("#e6e8eb"), Grey = Res.C("#8a8d92"), Dark = Res.C("#070708");
        internal static readonly string[] TierNames = { "RECRUE", "TIREUR", "TIREUR CONFIRMÉ", "TIREUR D'ÉLITE", "SERGENT", "ADJUDANT", "LIEUTENANT", "CAPITAINE", "COMMANDANT", "LÉGENDE" };
        static readonly string[] Short = { "5 balles sur la même cible : on mesure l'écart entre tes deux trous les plus éloignés.", "3 balles au plus près du centre : on mesure leur distance moyenne au centre.", "Touche 3 cibles différentes le plus vite possible. 15 balles maximum.", "10 balles : +10 par cible touchée, +5 près du centre, −5 par balle à côté.", "Une seule balle, le plus près possible du centre. Pas le droit à l'erreur.", "20 secondes : tire sur la cible annoncée (gauche, milieu, droite). +10 / −10." , "30 s dans le noir : touche le carton du fond qui s'allume, il change toutes les 1,6 s." };
        class Item { public int Mode, Daily = -1; }
        readonly List<Item> items = new List<Item>(); int N;
        static readonly string[] Dist = { "15 M MIN", "15 M MIN", "LIBRE", "LIBRE", "15 M MIN", "RAIL", "LIBRE" };
        static readonly string[] Ammo = { "5 BALLES", "3 BALLES", "3 CIBLES", "10 BALLES", "1 BALLE", "20 SECONDES" };
        static readonly string[] Rew = { "+100 XP", "+250 XP · 1 carte", "+500 XP · carte rare", "+1000 XP · épique" };

        internal static void Show()
        {
            if (Me != null) return;
            RangeDayUI.PatchInput();
            try { var gw0 = Comfort.Common.Singleton<EFT.GameWorld>.Instance; var pl0 = gw0 != null ? gw0.MainPlayer : null; var fc0 = pl0 != null ? pl0.HandsController as EFT.Player.FirearmController : null; if (fc0 != null && fc0.IsAiming) fc0.SetAim(false); } catch { }
            U.ReleaseTrigger();
            var go = new GameObject("TrainingDay_Defis"); DontDestroyOnLoad(go); Me = go.AddComponent<TD>();
            try { Me.Build(); } catch (Exception e) { PostersPlugin.Log.LogError("[fenetre] " + e); Me.Close(); }
        }
        internal void Close() { U.ReleaseTrigger(); RangeDayUI.HoldKeys(); PostersPlugin.Log.LogInfo("[fenetre] defis fermee"); Me = null; Cursor.lockState = oldLock; Cursor.visible = oldVis; Destroy(gameObject); }

        Canvas canvas; RectTransform win; Anim an; CursorLockMode oldLock; bool oldVis;
        int sel = 1; float rx, ry; int cd; float cdAt;
        RectTransform[] cards; float[] cOff; Image[] cardIcon, cardFrame, cardDim; Image[] cardImg; readonly List<Transform> arrows = new List<Transform>(); float[] cDim; Image[] cardShadow;
        Vector3[] cPos; float[] cScale, cAlpha;
        BText desc; RectTransform infoBar; readonly List<RectTransform> infoCols = new List<RectTransform>();
        Image trackFill; float trackNow; RectTransform cdLayer; BText cdNum; Image cdFlash;
        readonly OrbV[] orbs = new OrbV[4]; readonly BText[] tLab = new BText[4], tVal = new BText[4], tRew = new BText[4];

        int Lv(int m, out float best, out float frac)
        {
            frac = 0f; if (!RangeGame.Best(m, out best)) return 0;
            var th = RangeGame.Thresh(m); bool low = RangeGame.LowerBetter(m); int lv = 0;
            for (int i = 0; i < 4; i++) if (low ? best <= th[i] : best >= th[i]) lv = i + 1;
            if (lv < 4) { float a = lv == 0 ? (low ? th[0] * 2f : 0f) : th[lv - 1], b = th[lv]; frac = Mathf.Clamp01((best - a) / (b - a)); }
            return lv;
        }
        static string Fmt(int m, float v) { var u = RangeGame.UnitOf(m); return (m == 3 || m == 5 ? v.ToString("0") : v.ToString("0.0").Replace('.', ',')) + " " + u.ToUpperInvariant(); }

        // badge TRAINING DAY (bloc argent + contour)
        // orbe de cristal (medaille) : verre teinte + triangle, coeur qui pulse, reflet qui balaie
        static Sprite tileS, tileO;
        internal static Sprite Tile { get { if (tileS == null) tileS = Res.Make(Res.Tex("tile.png"), new Vector4(12, 12, 12, 12)); return tileS; } }
        internal static Sprite TileO { get { if (tileO == null) tileO = Res.Make(Res.Tex("tileo.png"), new Vector4(12, 12, 12, 12)); return tileO; } }
        internal class OrbV { public Image Glass, Glow, Core, Lum; public RectTransform Sheen, Rt; public int Tier; public bool Got; }
        internal static OrbV Orb(Transform p, float cx, float cy, int tier, float delay, Anim an)
        {
            var o = new OrbV { Tier = tier };
            o.Glow = U.Halo(p, cx, cy, 110, 110, new Color(0, 0, 0, 0));
            o.Rt = U.BoxC("orbe" + tier, p, cx, cy, 56, 56);
            o.Glass = o.Rt.gameObject.AddComponent<Image>(); o.Glass.sprite = Res.Spr("orbx.png"); o.Glass.raycastTarget = false;
            var mk = U.Box("masque", o.Rt, 0, 0, 56, 56); var mi = mk.gameObject.AddComponent<Image>(); mi.sprite = Res.Circle; mi.raycastTarget = false; mk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            o.Core = U.Img("coeur", mk, 10, 10, 36, 36, Res.Glow, new Color(1, 1, 1, 0));
            o.Lum = U.Img("lum", mk, 0, 0, 56, 56, Res.Circle, new Color(1, 1, 1, 0));
            var sh = U.Img("reflet", mk, 16, -10, 16, 76, Res.Grad(false, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.85f), new Color(1, 1, 1, 0)), Color.white); sh.rectTransform.localEulerAngles = new Vector3(0, 0, -20); o.Sheen = sh.rectTransform;
            float d0 = tier * 0.5f + delay;
            an.Each.Add(t =>
            {
                float pul = 0.5f - 0.5f * Mathf.Cos((t - d0) / 2.4f * Mathf.PI * 2f);
                o.Core.color = new Color(1, 1, 1, 0f); o.Lum.color = new Color(1, 1, 1, 0f);   // plus de lumiere qui pulse : seul le reflet passe
                float k = Mathf.Repeat(t - d0, 2.6f) / 2.6f; float e = k < 0.55f ? 0f : U.Ease((k - 0.55f) / 0.45f);
                o.Sheen.gameObject.SetActive(o.Got); o.Sheen.anchoredPosition = new Vector2(16 - 70 + 140 * e, 10);
            });
            return o;
        }
        internal static void SetOrb(OrbV o, bool got, float op, bool strong = false)
        {
            o.Got = got; var c = new[] { Bronze, Silver, Gold, Plat }[o.Tier];
            o.Glass.sprite = Res.Spr(got ? "orb" + o.Tier + ".png" : "orbx.png"); o.Glass.color = Color.white;   // boule toujours opaque : le trait ne doit jamais passer a travers
            o.Glow.color = new Color(c.r, c.g, c.b, got ? (strong ? 0.75f : 0.55f) : 0f);
        }
        void Rise(RectTransform r, float delay) { Rise(r, delay, an); }
        // apparition : monte de 20 px en fondu
        internal static void Rise(RectTransform r, float delay, Anim an)
        {
            var cg = r.gameObject.AddComponent<CanvasGroup>(); var p0 = r.anchoredPosition; cg.alpha = 0;
            bool done = false; an.Each.Add(t => { if (done) return; float k = U.Ease((t - delay) / 0.4f); cg.alpha = k; r.anchoredPosition = p0 + new Vector2(0, -20 * (1 - k)); if (k >= 1) done = true; });
        }
        // bloc du rang en haut a droite : insigne, RANG, grade, barre d'XP
        // COMMENCER : on ferme la fenetre tout de suite ; le decompte 3-2-1 se fait en jeu, pendant que tu prends ta visee
        void StartCountdown()
        {
            if (RangeGame.Busy) return;
            var it = items[sel]; lastTab = tab; lastSel = sel; Close();
            if (it.Daily >= 0) RangeGame.StartDaily(it.Daily); else RangeGame.StartFree(it.Mode);
        }
        void Countdown(float t)
        {
            if (cd <= 0) return;
            float e = Time.unscaledTime - cdAt; int n = 3 - (int)e;
            if (n <= 0) { var it = items[sel]; cd = 0; Close(); if (it.Daily >= 0) RangeGame.StartDailyNow(it.Daily); else RangeGame.StartNow(it.Mode); return; }
            if (n != cd) { cd = n; RangeGame.Snd(EFT.UI.EUISoundType.MenuContextMenu); }
            float f = e - (int)e; cdNum.Set(n.ToString());
            cdFlash.color = new Color(1, 1, 1, Mathf.Clamp01(0.9f * (1 - f / 0.25f)));
            float sc = f < 0.25f ? Mathf.Lerp(2.4f, 1f, f / 0.25f) : f < 0.8f ? 1f : Mathf.Lerp(1f, 0.8f, (f - 0.8f) / 0.2f);
            float al = f < 0.25f ? f / 0.25f : f < 0.8f ? 1f : 1f - (f - 0.8f) / 0.2f;
            cdNum.rectTransform.localScale = Vector3.one * sc; cdNum.color = new Color(1, 1, 1, al);
        }
        // =====================================================================
        // 0.1.56 : fenetre de la maquette « Mix » (1438 x 760), encastree dans l'ecran du PDA FONY
        // les coordonnees sont celles de la maquette (contenu = interieur du cadre de 1 px)
        // =====================================================================
        const float CW = 1436f, CH = 758f;
        static readonly string[] AmmoM = { "5 BALLES", "3 BALLES", "15 BALLES", "10 BALLES", "1 BALLE", "20 SECONDES", "30 SECONDES" };
        static readonly string[] RewM = { "+100 XP", "+250 XP · 1 CARTE", "+500 XP · CARTE RARE", "+1000 XP · ÉPIQUE" };
        static readonly string[] MedN = { "AUCUNE MÉDAILLE", "BRONZE", "ARGENT", "OR", "PLATINE" };
        static readonly Color Orange = Res.C("#f0a040");
        static Color MedC(int lv) { return lv == 1 ? Bronze : lv == 2 ? Silver : lv == 3 ? Gold : lv == 4 ? Plat : Res.C("#6d7076"); }
        static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
        // texte centre verticalement sur cy (le texte est cale sur sa ligne mediane)
        internal static BText T(string n, Transform p, float x, float cy, float w, string font, float size, float ls, Color c, string s, int al = 0)
        {
            float h = Mathf.Ceil(size * 1.3f); return U.Txt(n, p, x, cy - h / 2f, w, h, font, size, ls, c, s, al);
        }
        // reduit la police tant que le texte depasse (langues, noms longs)
        static void Fit(BText t, float maxW) { if (t == null) return; int g = 0; while (t.TW > maxW && t.Size > 7f && g++ < 60) { t.Size -= 0.5f; t.SetVerticesDirty(); } }
        static Image Rect1(string n, Transform p, float x, float y, float w, float h, Color bg, Color brd)
        {
            var im = U.Img(n, p, x, y, w, h, null, bg); U.Border(im.transform, w, h, BW, brd); return im;
        }
        // 0.1.133 : formes a coins coupes (comme les cartes de defi), dessinees une fois
        static Sprite cutFill, cutLine, pipSpr;
        static Sprite CutSpr(bool line)
        {
            int n = 32, c = 8; var tx = new Texture2D(n, n, TextureFormat.RGBA32, false); tx.filterMode = FilterMode.Bilinear; tx.wrapMode = TextureWrapMode.Clamp; var px = new Color32[n * n];
            System.Func<int, int, bool> In = (x, y) => x >= 0 && y >= 0 && x < n && y < n && x + (n - 1 - y) >= c && (n - 1 - x) + y >= c;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                bool a = In(x, y); if (line && a) a = !In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1);
                px[y * n + x] = a ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            tx.SetPixels32(px); tx.Apply(); int b = c + 2; return Sprite.Create(tx, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
        static Sprite PipSpr()
        {
            int w = 24, h = 6, k = 3; var tx = new Texture2D(w, h, TextureFormat.RGBA32, false); tx.filterMode = FilterMode.Bilinear; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float off = k * (y / (float)(h - 1)); bool a = x >= off && x <= w - 1 - (k - off); px[y * w + x] = a ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0); }
            tx.SetPixels32(px); tx.Apply(); return Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
        internal static Image Cut(string n, Transform p, float x, float y, float w, float h, bool line, Color c)
        {
            if (cutFill == null) { cutFill = CutSpr(false); cutLine = CutSpr(true); }
            var im = U.Img(n, p, x, y, w, h, line ? cutLine : cutFill, c); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; return im;
        }
        static List<Image> Borders(Transform t) { var l = new List<Image>(); foreach (Transform ch in t) { if (ch.name == "bt" || ch.name == "bb" || ch.name == "bl" || ch.name == "br") { var im = ch.GetComponent<Image>(); if (im != null) l.Add(im); } } return l; }
        static float Bez(float x1, float y1, float x2, float y2, float t)   // cubic-bezier CSS
        {
            t = Mathf.Clamp01(t); float u = t;
            for (int i = 0; i < 8; i++) { float xu = 3 * (1 - u) * (1 - u) * u * x1 + 3 * (1 - u) * u * u * x2 + u * u * u - t; float dx = 3 * (1 - u) * (1 - u) * x1 + 6 * (1 - u) * u * (x2 - x1) + 3 * u * u * (1 - x2); if (Mathf.Abs(dx) < 1e-5f) break; u = Mathf.Clamp01(u - xu / dx); }
            return 3 * (1 - u) * (1 - u) * u * y1 + 3 * (1 - u) * u * u * y2 + u * u * u;
        }
        static float Sp(string font, float size) { float a = TmpMeasure.W(font, "x x", size, 0), b = TmpMeasure.W(font, "xx", size, 0); if (a < 0 || b < 0) { var f = BFont.Get(font); a = f.Width("x x", size, 0); b = f.Width("xx", size, 0); } return Mathf.Max(size * 0.2f, a - b); }
        static float MW(string font, string s, float size, float ls) { float w = TmpMeasure.W(font, s, size, ls); return w >= 0 ? w : BFont.Get(font).Width(s, size, ls); }
        static float Wave(float t, float period) { return 0.5f + 0.5f * Mathf.Cos(t / period * Mathf.PI * 2f); }   // 1 au debut, 0 a la moitie
        // comme Keys, mais avec le « ease » du CSS entre chaque etape (mouvements plus naturels)
        static float KeysE(float p, float[] k, float[] v) { if (p <= k[0]) return v[0]; for (int i = 1; i < k.Length; i++) if (p <= k[i]) return Mathf.LerpUnclamped(v[i - 1], v[i], Bez(0.25f, 0.1f, 0.25f, 1f, (p - k[i - 1]) / Mathf.Max(1e-4f, k[i] - k[i - 1]))); return v[v.Length - 1]; }
        static float Keys(float p, float[] k, float[] v) { if (p <= k[0]) return v[0]; for (int i = 1; i < k.Length; i++) if (p <= k[i]) return Mathf.Lerp(v[i - 1], v[i], (p - k[i - 1]) / Mathf.Max(1e-4f, k[i] - k[i - 1])); return v[v.Length - 1]; }

        RectTransform pdaBox, ecranBox, cont; Image nuit; bool nuitOn; static float BW = 1f, BWe = 1f;
        readonly List<BText> blinkG = new List<BText>();

        internal static int lastTab, lastSel = 1;   /* 0.1.152 : le carrousel revient sur le dernier mode joue */
        void Build()
        {
            tab = lastTab; sel = lastSel; tabFrom = tabTo = tab == 1 ? 220f : 5f;
            oldLock = Cursor.lockState; oldVis = Cursor.visible;
            canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.pixelPerfect = true; canvas.sortingOrder = 30000;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1620, 960); sc.matchWidthOrHeight = 1f;
            var grc = gameObject.AddComponent<GraphicRaycaster>(); gameObject.AddComponent<Pointer>().Gr = grc; an = gameObject.AddComponent<Anim>();
            U.Fill("ecran", transform, null, new Color(0, 0, 0, 0.55f));
            // boitier du PDA (0.1.55 : reduit de 30 %) et son ecran
            var pda = U.Box("pda", transform, 0, 0, 1670, 941); pda.anchorMin = pda.anchorMax = new Vector2(0.5f, 0.5f); pda.pivot = new Vector2(0.5f, 0.5f); pda.anchoredPosition = new Vector2(0, -20);
            float canW = 960f * Screen.width / Mathf.Max(1f, (float)Screen.height); pda.localScale = Vector3.one * Mathf.Min(0.77f, (canW - 80f) / 1670f, 900f / 941f);   // 0.1.57 : +10 %
            pdaBox = pda;
            float cs = Mathf.Max(0.1f, Screen.height / 960f); BW = Mathf.Max(1f, 1f / (pda.localScale.x * 0.86648f * cs)); BWe = Mathf.Max(1f, 1f / (pda.localScale.x * cs));   // 0.1.57 : traits jamais plus fins qu un pixel
            var ecran = U.Box("ecran_pda", pda, 200, 138, 1246, 659); ecranBox = ecran; ecran.gameObject.AddComponent<RectMask2D>(); U.Fill("noir", ecran, null, Dark);
            // fenetre 1438 x 760 a l'echelle 0,86648, calee en haut a gauche de l'ecran (comme la maquette)
            win = U.Box("fenetre", ecran, 0, 0, 1438, 760); win.localScale = Vector3.one * 0.86648f; win.gameObject.AddComponent<RectMask2D>();
            winCg = win.gameObject.AddComponent<CanvasGroup>();
            U.Fill("fond", win, Res.Spr("td_bg.png"), Color.white);
            cont = U.Box("contenu", win, 1, 1, CW, CH);
            for (float gx = 0; gx < CW; gx += 32) U.Img("grille", cont, gx, 0, BW, CH, null, new Color(1, 1, 1, 6f / 255f));
            for (float gy = 0; gy < CH; gy += 32) U.Img("grille", cont, 0, gy, CW, BW, null, new Color(1, 1, 1, 6f / 255f));
            U.Border(win, 1438, 760, BW, Res.C("#2c2d30"));

            Onglets(cont);
            Rang(cont);
            var x = U.Img("fermer", cont, CW - 30 - 44, 30, 44, 44, null, new Color(0.027f, 0.027f, 0.031f, 0.6f)); U.Border(x.transform, 44, 44, BW, Res.C("#3a3c40"));
            var xi = U.Img("x", x.transform, 15, 15, 14, 14, Res.Spr("close.png"), Res.C("#b9bcc1"));
            var xbi = U.Img("bouton", x.transform, -4, -4, 52, 52, TD.SprMip("btn_x.png"), Color.white); x.color = new Color(0, 0, 0, 0); xi.gameObject.SetActive(false); foreach (Transform c in x.transform) if (c.name.Length == 2 && c.name[0] == 'b') c.gameObject.SetActive(false);   /* 0.1.151 : bouton metal, croix en relief */
            {   // 0.1.78 : surbrillance au survol
                var xb = new List<Image>(); foreach (Transform c in x.transform) if (c.name.Length == 2 && c.name[0] == 'b') xb.Add(c.GetComponent<Image>());
                Color bg0 = x.color, bg1 = new Color(Orange.r, Orange.g, Orange.b, 0.18f), br0 = Res.C("#3a3c40"), xc0 = Res.C("#b9bcc1");
                float xo = 0f; bool xov = false; var xh = U.Click(x.rectTransform, Close); xh.Enter = () => { xov = true; xbi.sprite = SprMip("btn_x_on.png"); }; xh.Exit = () => { xov = false; xbi.sprite = SprMip("btn_x.png"); };
            }
            // cartes
            pile = U.Box("pile", cont, 0, 0, CW, 360);
            BuildCards();
            // 0.1.83 : plus de fleches, on fait defiler a la molette ou on clique sur une carte
            an.Each.Add(Carousel);
            // bas : record + colonne de droite
            Record(cont);
            desc = T("explication", cont, 386, 367.5f, 1020, "rajs", 15, 0, Res.C("#b9bcc1"), "", 0);
            infoBar = U.Box("conditions", cont, 386, 404, 1020, 58);   // 0.1.68 : remonte pour laisser grandir les paliers
            Paliers(cont);
            Bas(cont);
            // decompte 3-2-1 (garde tel quel)
            cdLayer = U.Box("decompte", cont, 0, 0, CW, CH); var cdb = cdLayer.gameObject.AddComponent<Image>(); cdb.color = new Color(0.02f, 0.02f, 0.024f, 0.85f);
            cdFlash = U.Fill("flash", cdLayer, null, Color.white);
            cdNum = U.Txt("chiffre", cdLayer, 0, 270, CW, 220, "rajb", 220, 0, Color.white, "3", 1); cdNum.rectTransform.pivot = new Vector2(0.5f, 0.5f); cdNum.rectTransform.anchoredPosition = new Vector2(CW / 2f, -380);
            cdLayer.gameObject.SetActive(false);
            an.Each.Add(Countdown);
            // valeurs vertes qui clignotent (blink 1.6 s)
            an.Each.Add(t => { float k = Mathf.Lerp(0.35f, 1f, Wave(t, 1.6f)); foreach (var b in blinkG) if (b != null) b.color = A(Green, k); });
            Ecran();
            StartCoroutine(Restore());
            Go(sel, true);
        }

        // ---- effets de l'ecran : mode nuit, bug toutes les 11 s, message, LED, boitier, boutons ----
        CanvasGroup winCg; Image band, scan; RectTransform toastR; BText toastT; Image toastBg; List<Image> toastB; float toastAt = -10f;
        void Ecran()
        {
            nuit = U.Fill("nuit", ecranBox, null, new Color(0, 0, 0, 0));
            band = U.Img("bande", ecranBox, 0, -80, 1246, 70, Res.Grad(true, new Color(0.62f, 0.89f, 0.69f, 0f), new Color(0.62f, 0.89f, 0.69f, 0.133f), new Color(1, 1, 1, 0.19f), new Color(0.62f, 0.89f, 0.69f, 0.133f), new Color(0.62f, 0.89f, 0.69f, 0f)), new Color(1, 1, 1, 0));
            scan = U.Fill("lignes", ecranBox, null, new Color(1, 1, 1, 0)); { var t = Res.Tex("td_scan.png"); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Point; scan.sprite = Sprite.Create(t, new Rect(0, 0, 4, 3), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); scan.type = Image.Type.Tiled; }
            Zavod();
            // message en haut (DÉFI DU JOUR / MODE NUIT ...)
            toastR = U.Box("message", ecranBox, 0, 18, 200, 36); toastR.anchorMin = toastR.anchorMax = new Vector2(0.5f, 1f); toastR.pivot = new Vector2(0.5f, 1f); toastR.anchoredPosition = new Vector2(0, -18);
            toastBg = toastR.gameObject.AddComponent<Image>(); toastBg.color = new Color(0.039f, 0.039f, 0.047f, 0f); toastBg.raycastTarget = false;
            U.Border(toastR, 200, 36, BWe, A(Green, 0)); toastB = Borders(toastR);
            toastT = T("t", toastR, 0, 18, 200, "rajb", 14, 3, A(Green, 0), "", 1);
            an.Each.Add(t =>
            {
                // nuit
                var c = nuit.color; c.a = Mathf.MoveTowards(c.a, nuitOn ? 0.45f : 0f, Time.unscaledDeltaTime / 0.4f * 0.45f); nuit.color = c;
                // bug de l'ecran (11 s)
                // 0.1.73 : meme sequence que le canevas mais 3 fois plus lente, decalages plus forts
                float L = Mathf.Repeat(t, 11f), p = L < 6f ? 0f : Mathf.Min(100f, 90f + (L - 6f) / 3f / 11f * 100f);
                float gx = KeysE(p, new[] { 90f, 90.4f, 90.8f, 91.2f, 96.5f, 96.8f, 97.1f }, new[] { 0f, -10f, 8f, 0f, 0f, -5f, 0f });
                float gy = KeysE(p, new[] { 96.5f, 96.8f, 97.1f }, new[] { 0f, 4f, 0f });
                float ga = KeysE(p, new[] { 90.4f, 90.8f, 91.2f, 91.6f, 91.9f }, new[] { 1f, 0.55f, 1f, 0.35f, 1f });
                win.anchoredPosition = new Vector2(gx, -gy); winCg.alpha = ga; Ghosts(p, gx, gy); zRoot.anchoredPosition = new Vector2(gx, -gy); zCg.alpha = zA * ga;
                float bo = p < 89.9f || p > 92.2f ? 0f : p < 90f ? (p - 89.9f) / 0.1f : p < 92f ? Keys(p, new[] { 90f, 91f, 92f }, new[] { 1f, 1f, 0.8f }) : Mathf.Lerp(0.8f, 0f, (p - 92f) / 0.2f);
                float by = Keys(p, new[] { 89.9f, 90f, 91f, 92f }, new[] { -80f, 120f, 420f, 640f });
                band.color = new Color(1, 1, 1, 0f);   // 0.1.73 : plus de bande qui balaie
                scan.color = new Color(1, 1, 1, Keys(p, new[] { 90f, 90.3f, 91.5f, 92f, 96.4f, 96.8f, 97.3f }, new[] { 0f, 1f, 1f, 0f, 0f, 1f, 0f }));
                // message
                float ta = Mathf.Clamp01(Mathf.Min((Time.unscaledTime - toastAt) / 0.25f, (toastAt + 1.4f + 0.25f - Time.unscaledTime) / 0.25f));
                toastBg.color = new Color(0.039f, 0.039f, 0.047f, 0.9f * ta); toastT.color = A(Green, ta); foreach (var b in toastB) b.color = A(Green, ta);
            });
            // boitier par-dessus l'ecran
            var boitier = U.Fill("boitier", pdaBox, Res.Spr("pda.png"), Color.white); boitier.transform.SetAsLastSibling();
            // LED du haut
            Led(758, 90, Res.C("#7dff9a"), 0); Led(827, 88, Res.C("#ffb347"), 1.7f); Led(896, 89, Res.C("#6fd8ff"), 2.9f);
            PdaBtn("alimentation", 347, () => { offOn = !offOn; try { RangeGame.Snd(EFT.UI.EUISoundType.MenuCheckBox); } catch { } });   // 0.1.57 : eteint l ecran (ZAVOD), ne ferme plus
            PdaBtn("redemarrage", 451, () => SetTab(tab == 0 ? 1 : 0));   // 0.1.60 : plus de message en haut quand on change d onglet
            PdaBtn("veille", 552, () => { nuitOn = !nuitOn; RefreshRecord(); try { RangeGame.Snd(EFT.UI.EUISoundType.MenuCheckBox); } catch { } });   // 0.1.63 : plus de message MODE NUIT / MODE JOUR
        }

        // ---- 0.1.57 : ecran eteint ZAVOD (logo pirate par les cultistes toutes les 8 s) ----
        bool offOn; RectTransform zRoot; CanvasGroup zCg; float zA; int zf; float zNext;
        static readonly float[] ZAdv = { 55.5f, 64.5f, 59.5f, 63f, 64f };
        class ZRow { public RectTransform Rt, Letters, Rest, Warn; public Image[] Slots = new Image[5]; public Image Gear; public readonly List<Graphic> All = new List<Graphic>(); }
        readonly ZRow[] zRows = new ZRow[3];   // 0 : ecran, 1 : fantome rouge, 2 : fantome cyan
        void Zavod()
        {
            zRoot = U.Box("eteint", ecranBox, 0, 0, 1246, 659); zCg = zRoot.gameObject.AddComponent<CanvasGroup>(); zCg.alpha = 0; zCg.blocksRaycasts = false;
            var bg = zRoot.gameObject.AddComponent<Image>(); bg.sprite = Res.Spr("z_bg.png"); bg.color = Color.white; bg.raycastTarget = true;
            // largeur de la colonne de texte
            var f1 = BFont.Get("rajb"); var f2 = BFont.Get("rajs");
            float colW = Mathf.Max(306.5f, MW("rajb", "LA PRÉCISION AVANT TOUT", 16, 9), MW("rajs", "SYSTÈMES D'ENTRAÎNEMENT TACTIQUE · DEPUIS 2018", 11, 5), 13 + 5 + MW("rajb", "ACCÈS NON AUTORISÉ · SIGNAL INCONNU", 13, 5));
            float rowW = 150 + 28 + colW, x0 = (1246 - rowW) / 2f, y0 = (659 - 150) / 2f;
            Color[] tint = { Color.white, new Color(1f, 0.165f, 0.165f, 0.6f), new Color(0f, 0.9f, 1f, 0.4f) };
            for (int k = 2; k >= 0; k--) zRows[k] = ZBuild(k, x0, y0, colW, tint[k]);
            T("copyright", zRoot, 0, 629, 1246, "rajs", 11, 4, Res.C("#4a4c52"), "© 2026 PRAED-LAB", 1);
            an.Each.Add(ZTick);
        }
        ZRow ZBuild(int k, float x0, float y0, float colW, Color tint)
        {
            var z = new ZRow(); z.Rt = U.Box(k == 0 ? "logo" : "fantome" + k, zRoot, x0, y0, 150 + 28 + colW, 150);
            z.Rest = U.Box("reste", z.Rt, 0, 0, 150 + 28 + colW, 150);
            if (k == 0) U.Halo(z.Rest, 75, 75, 200, 200, new Color(1f, 0.353f, 0.165f, 0.2f));
            z.Gear = U.Img("roue", z.Rest, 0, 0, 150, 150, SprMip("z_gear.png"), tint); var gc = z.Gear.gameObject.AddComponent<Canvas>(); gc.overridePixelPerfect = true; gc.pixelPerfect = false;
            z.Gear.rectTransform.pivot = new Vector2(0.5f, 0.5f); z.Gear.rectTransform.anchoredPosition = new Vector2(75, -75); z.All.Add(z.Gear);   // 0.1.77 : ligne remise (commentaire avait mangé pivot/position)
            var dial = U.Img("cadran", z.Rest, 0, 0, 150, 150, SprMip("z_dial.png"), tint); NCan(dial); z.All.Add(dial);   // 0.1.77 : propre canvas pour rester au-dessus de la roue
            float ek = 150f / 140f;
            for (int e = 0; e < 2; e++)
            {
                var eye = U.Img("oeil", z.Rest, (e == 0 ? 60 : 80) * ek - 8.6f, 65 * ek - 8.6f, 17.1f, 17.1f, SprMip("z_eye.png"), tint); NCan(eye); z.All.Add(eye);
                if (k == 0) an.Each.Add(t => { float q = Mathf.Repeat(t, 2.2f) / 2.2f * 100f; eye.color = new Color(1, 1, 1, Keys(q, new[] { 45f, 50f, 55f }, new[] { 1f, 0.2f, 1f })); });
            }
            float cx = 178, cy = 4f;   // mesures de la maquette
            z.Letters = U.Box("zavod", z.Rt, cx, cy, 306.5f, 72);
            float lx = 0;
            for (int i = 0; i < 5; i++) { z.Slots[i] = U.Img("lettre" + i, z.Letters, lx - 22, -22, ZAdv[i] + 44, 116, Res.Spr("z_l" + i + ".png"), tint); z.All.Add(z.Slots[i]); lx += ZAdv[i]; }
            z.All.Add(U.Img("trait", z.Rest, cx, cy + 78, colW, 3, Res.Grad(false, Orange, new Color(Orange.r, Orange.g, Orange.b, 0f)), tint));
            if (k == 0) U.Halo(z.Rest, cx + colW / 2f, cy + 95f, colW + 40, 40, new Color(Orange.r, Orange.g, Orange.b, 0.15f));
            z.All.Add(T("devise", z.Rest, cx, cy + 95f, colW + 20, "rajb", 16, 9, k == 0 ? Orange : tint, "LA PRÉCISION AVANT TOUT", 0));
            z.All.Add(T("depuis", z.Rest, cx, cy + 114.5f, colW + 20, "rajs", 11, 5, k == 0 ? Res.C("#5d5a52") : tint, "SYSTÈMES D'ENTRAÎNEMENT TACTIQUE · DEPUIS 2018", 0));
            z.Warn = U.Box("alerte", z.Rest, cx, cy + 126, colW + 20, 16);
            var red = k == 0 ? Res.C("#ff3b2f") : tint;
            if (k == 0) U.Halo(z.Warn, colW / 2f, 8, colW + 30, 30, new Color(1f, 0.23f, 0.18f, 0.25f));
            z.All.Add(U.Img("panneau", z.Warn, 0, 1, 13, 15, Res.Spr("z_warn.png"), red));
            z.All.Add(T("t", z.Warn, 13 + 5, 8, colW, "rajb", 13, 5, red, "ACCÈS NON AUTORISÉ · SIGNAL INCONNU", 0));
            if (k > 0) z.Rt.gameObject.SetActive(false);
            return z;
        }
        static void NCan(Graphic g) { var c = g.gameObject.AddComponent<Canvas>(); c.overridePixelPerfect = true; c.pixelPerfect = false; }
        void ZTick(float t)
        {
            zA = Mathf.MoveTowards(zA, offOn ? 1f : 0f, Time.unscaledDeltaTime / 0.35f); zCg.blocksRaycasts = offOn;
            if (zA <= 0f) return;
            // roue (18 s par tour)
            foreach (var z in zRows) z.Gear.rectTransform.localEulerAngles = new Vector3(0, 0, -Mathf.Repeat(t, 18f) / 18f * 360f);
            // piratage : toutes les 70 ms ; 100 images normales puis 15 de runes qui se verrouillent une a une
            if (Time.unscaledTime >= zNext)
            {
                zNext = Time.unscaledTime + 0.07f; if (offOn) zf = (zf + 1) % 115;
                bool hack = zf >= 100; int locked = hack ? (zf - 100) / 3 : 5;
                for (int i = 0; i < 5; i++)
                {
                    var sp = i < locked ? Res.Spr("z_l" + i + ".png") : Res.Spr("z_r" + UnityEngine.Random.Range(0, 17) + ".png");
                    float w = i < locked ? ZAdv[i] : 61f;
                    foreach (var z in zRows) { z.Slots[i].sprite = sp; var r = z.Slots[i].rectTransform; r.sizeDelta = new Vector2(w + 44, 116); r.anchoredPosition = new Vector2(Pos(i) + (ZAdv[i] - w) / 2f - 22, 22); }
                }
                zHack = hack && locked < 5;
                zJx = zHack ? UnityEngine.Random.Range(-4f, 4f) : 0f;
            }
            var main = zRows[0];
            // logo de travers pendant le piratage, fantomes rouge / cyan
            main.Rt.anchoredPosition = new Vector2(ZX0() + zJx, main.Rt.anchoredPosition.y);
            var hc = zHack ? new Color(1f, 0.82f, 0.82f, 1f) : Color.white;
            foreach (var g in main.All) if (g.name != "oeil") { var c = g.color; if (g is BText) continue; g.color = new Color(hc.r, hc.g, hc.b, c.a); }
            main.Warn.gameObject.SetActive(zHack); if (zHack) { var cgw = main.Warn.GetComponent<CanvasGroup>() ?? main.Warn.gameObject.AddComponent<CanvasGroup>(); cgw.alpha = Mathf.Lerp(0.15f, 1f, Wave(t, 0.25f)); }
            // petit bug du mot ZAVOD (8 s)
            float q = Mathf.Repeat(t, 8f) / 8f * 100f; bool zg = q >= 93f && q <= 96f;
            float lxo = zg ? Keys(q, new[] { 93f, 94f, 95f, 96f }, new[] { 0f, -3f, 2f, 0f }) : 0f;
            main.Letters.anchoredPosition = new Vector2(178 + lxo, -4f);
            for (int k = 1; k < 3; k++)
            {
                var z = zRows[k]; bool on = zHack || zg; z.Rt.gameObject.SetActive(on); if (!on) continue;
                z.Rest.gameObject.SetActive(zHack);
                float off = zHack ? (k == 1 ? 5f : -5f) : Keys(q, new[] { 93f, 94f, 95f, 96f }, k == 1 ? new[] { 0f, 4f, -3f, 0f } : new[] { 0f, -4f, 3f, 0f });
                z.Rt.anchoredPosition = new Vector2(main.Rt.anchoredPosition.x + off, main.Rt.anchoredPosition.y);
                z.Letters.anchoredPosition = main.Letters.anchoredPosition;
            }
        }
        bool zHack; float zJx;
        static float Pos(int i) { float x = 0; for (int k = 0; k < i; k++) x += ZAdv[k]; return x; }
        float zx0 = float.NaN; float ZX0() { if (float.IsNaN(zx0)) zx0 = zRows[0].Rt.anchoredPosition.x; return zx0; }
        // 0.1.71 : bug de l ecran comme la maquette : image dedoublee rouge / cyan (drop-shadow), plus lumineuse, legerement penchee
        RectTransform[] ghost; int ghostSeg = -1; float fHue, fBright, fContrast;
        readonly List<Graphic> fG = new List<Graphic>(); readonly List<Color> fC = new List<Color>(); bool fOn;
        // couleur filtree comme le CSS : rotation de teinte, saturation, luminosite, contraste
        Color Filt(Color c)
        {
            float h, sa, v; Color.RGBToHSV(c, out h, out sa, out v);
            h = Mathf.Repeat(h + 40f / 360f * fHue, 1f); sa = Mathf.Clamp01(sa * (1f + 0.6f * fHue));
            var o = Color.HSVToRGB(h, sa, v); float br = 1f + 0.6f * fBright, ct = 1f + 0.4f * fContrast;
            o.r = Mathf.Clamp01(((o.r * br) - 0.5f) * ct + 0.5f); o.g = Mathf.Clamp01(((o.g * br) - 0.5f) * ct + 0.5f); o.b = Mathf.Clamp01(((o.b * br) - 0.5f) * ct + 0.5f); o.a = c.a; return o;
        }
        // applique juste avant le dessin, et remet les vraies couleurs juste apres (les animations ne voient jamais le filtre)
        void LateUpdate()
        {
            if (win == null || (fHue <= 0f && fBright <= 0f && fContrast <= 0f)) return;
            fG.Clear(); fC.Clear(); win.GetComponentsInChildren<Graphic>(false, fG);
            for (int i = 0; i < fG.Count; i++) { var c = fG[i].color; fC.Add(c); var f = Filt(c); if (fG[i] is BText) { } fG[i].color = f; }
            fOn = true;
        }
        System.Collections.IEnumerator Restore()
        {
            var eof = new WaitForEndOfFrame();
            while (true) { yield return eof; if (fOn) { for (int i = 0; i < fG.Count && i < fC.Count; i++) if (fG[i] != null) fG[i].color = fC[i]; fOn = false; } }
        }
        /* 1.1.19 : les copies de la fenetre pour l effet de bug sont faites une fois (apres chaque changement), puis juste montrees / cachees : plus d a-coup toutes les 11 s */
        RectTransform[] gCache, sBox, sCopy; bool fxDirty = true; float fxDirtyAt;
        void MarkFx() { fxDirty = true; fxDirtyAt = Time.unscaledTime; }
        RectTransform Copy(Transform parent, string name)
        {
            var g = (RectTransform)Instantiate(win.gameObject, parent, false).transform; g.name = name;
            foreach (var cg in g.GetComponentsInChildren<CanvasGroup>(true)) { cg.blocksRaycasts = false; cg.interactable = false; }
            foreach (var h in g.GetComponentsInChildren<Hit>(true)) Destroy(h);
            foreach (var tm in g.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) Destroy(tm.gameObject);   // le texte de la copie est recree par son BText
            foreach (var gr in g.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
            return g;
        }
        void BuildFx()
        {
            fxDirty = false;
            if (gCache != null) foreach (var g in gCache) if (g != null) Destroy(g.gameObject);
            if (sBox != null) foreach (var b in sBox) if (b != null) Destroy(b.gameObject);
            gCache = new RectTransform[2]; sBox = new RectTransform[2]; sCopy = new RectTransform[2];
            var col = new[] { new Color(1f, 0f, 0.2f, 0.36f), new Color(0f, 1f, 1f, 0.36f) };
            for (int k = 0; k < 2; k++)
            {
                var g = Copy(win.parent, "fantome"); g.SetSiblingIndex(win.GetSiblingIndex());
                foreach (var gr in g.GetComponentsInChildren<Graphic>(true)) { var c = gr.color; gr.color = new Color(col[k].r, col[k].g, col[k].b, c.a * col[k].a); }
                foreach (var bt in g.GetComponentsInChildren<BText>(true)) { var c = bt.color; bt.color = new Color(col[k].r, col[k].g, col[k].b, c.a); }
                g.gameObject.SetActive(false); gCache[k] = g;
                var box = U.Box("dechirure", ecranBox, 0, 0, 1246, 40); box.gameObject.AddComponent<RectMask2D>(); box.SetSiblingIndex(win.GetSiblingIndex() + 1);
                sCopy[k] = Copy(box, "bande"); box.gameObject.SetActive(false); sBox[k] = box;
            }
        }
        void Ghosts(float p, float gx, float gy)
        {
            int seg = p >= 90f && p < 91.25f ? 0 : p >= 96.5f && p < 97.15f ? 1 : -1;
            if (seg < 0 && fxDirty && Time.unscaledTime - fxDirtyAt > 0.4f) BuildFx();
            if (seg != ghostSeg)
            {
                ghostSeg = seg;
                if (seg >= 0 && gCache == null) BuildFx();
                ghost = seg >= 0 ? gCache : null;
                if (gCache != null) foreach (var g in gCache) if (g != null) g.gameObject.SetActive(seg >= 0);
            }
            Slices(seg, gx, gy);
            float d = seg == 0 ? 6f : 4f;
            if (ghost != null) for (int k = 0; k < 2; k++) if (ghost[k] != null) { ghost[k].anchoredPosition = new Vector2(gx + (k == 0 ? d : -d), -gy); ghost[k].localScale = win.localScale; var gcg = ghost[k].GetComponent<CanvasGroup>(); if (gcg != null) gcg.alpha = winCg.alpha; }
            // 0.1.72 : filtres du canevas : hue-rotate(40deg) saturate(1.6) a 90,4 %, brightness(1.6) a 90,8 %, contrast(1.4) a 96,8 %
            fHue = seg == 0 ? KeysE(p, new[] { 90f, 90.4f, 90.8f }, new[] { 0f, 1f, 0f }) : 0f;
            fBright = seg == 0 ? KeysE(p, new[] { 90.4f, 90.8f, 91.2f }, new[] { 0f, 1f, 0f }) : 0f;
            fContrast = seg == 1 ? KeysE(p, new[] { 96.5f, 96.8f, 97.1f }, new[] { 0f, 1f, 0f }) : 0f;
        }
        // 0.1.73 : distorsion : l image se dechire en bandes horizontales decalees
        RectTransform[] sl; RectTransform[] slC; int slSeg = -1; float slNext;
        void Slices(int seg, float gx, float gy)
        {
            if (seg != slSeg)
            {
                slSeg = seg; sl = null; slC = null;
                if (sBox != null) for (int k = 0; k < 2; k++) if (sBox[k] != null) sBox[k].gameObject.SetActive(false);
                if (seg >= 0 && sBox != null)
                {
                    int n = seg == 0 ? 2 : 1; sl = new RectTransform[n]; slC = new RectTransform[n];
                    for (int k = 0; k < n; k++) { sl[k] = sBox[k]; slC[k] = sCopy[k]; if (sl[k] != null) sl[k].gameObject.SetActive(true); }
                    slNext = 0f;
                }
            }
            if (sl == null) return;
            if (Time.unscaledTime >= slNext)
            {
                slNext = Time.unscaledTime + 0.18f;
                for (int k = 0; k < sl.Length; k++)
                {
                    float h = UnityEngine.Random.Range(30f, 90f), y = UnityEngine.Random.Range(40f, 619f - h), off = UnityEngine.Random.Range(6f, 16f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
                    sl[k].sizeDelta = new Vector2(1246, h); sl[k].anchoredPosition = new Vector2(0, -y); slC[k].anchoredPosition = new Vector2(gx + off, -gy + y);
                    var cg = slC[k].GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f;
                }
            }
            for (int k = 0; k < sl.Length; k++) slC[k].localScale = win.localScale;
        }
        // 0.1.74 : images reduites a l ecran : avec mipmaps pour rester nettes (sans scintillement)
        static readonly Dictionary<string, Sprite> mipS = new Dictionary<string, Sprite>();
        internal static Sprite SprMip(string n)
        {
            Sprite sp; if (mipS.TryGetValue(n, out sp) && sp != null) return sp;
            try
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); ImageConversion.LoadImage(t, Res.Bytes(n), false);
                t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; t.wrapMode = TextureWrapMode.Clamp; t.mipMapBias = -0.3f; t.hideFlags = HideFlags.DontUnloadUnusedAsset; t.Apply(true, false);
                sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            catch { sp = Res.Spr(n); }
            mipS[n] = sp; return sp;
        }
        void Toast(string s)
        {
            toastT.Set(s); float w = toastT.TW + 36 + 2; toastR.sizeDelta = new Vector2(w, 36); toastT.rectTransform.sizeDelta = new Vector2(w, toastT.rectTransform.sizeDelta.y);
            foreach (var b in toastB) { var r = b.rectTransform; if (b.name == "bt" || b.name == "bb") r.sizeDelta = new Vector2(w, BWe); else if (b.name == "br") r.anchoredPosition = new Vector2(w - BWe, 0); }
            toastAt = Time.unscaledTime;
        }
        void Led(float x, float y, Color c, float rnd)
        {
            var l = U.Img("led", pdaBox, x - 17, y - 17, 34, 34, Res.Spr("td_led.png"), c);
            float[] k = { 0f, 12f, 18f, 43f, 47f, 71f, 74f, 100f }, v = { 1f, 0.2f, 1f, 0.3f, 1f, 0.15f, 1f, 1f };
            an.Each.Add(t => { float o = rnd <= 0 ? Mathf.Lerp(0.7f, 1f, Wave(t, 3f)) : Keys(Mathf.Repeat(t, rnd) / rnd * 100f, k, v); l.color = A(c, o); });
        }
        void PdaBtn(string nom, float cy, Action act)
        {
            var r = U.Box("bouton_" + nom, pdaBox, 1536 - 39, cy - 39, 78, 78);
            var n = r.gameObject.AddComponent<Image>(); n.sprite = Res.Spr(nom + "_normal.png"); n.color = Color.white;
            var sv = U.Fill("survol", r, Res.Spr(nom + "_survol.png"), new Color(1, 1, 1, 0));
            bool over = false; var h = U.Click(r, act); h.Enter = () => over = true; h.Exit = () => over = false;
            an.Each.Add(t => { var c = sv.color; c.a = Mathf.MoveTowards(c.a, over ? 1f : 0f, Time.unscaledDeltaTime / 0.15f); sv.color = c; });
        }

        // ---- onglets ----
        RectTransform tabInd; Image tabIndBg, tabIndLine, tabIndGlow; float tabFrom = 5f, tabTo = 5f, tabAt = -10f;
        readonly BText[] tabL = new BText[2], tabS = new BText[2]; readonly Image[] tabIco = new Image[2]; readonly List<Image>[] tabDia = new List<Image>[2]; readonly Image[] tabDiaF = new Image[2], tabGlow = new Image[2]; readonly Image[][] tabPip = new Image[2][]; Image tabIndTop; RectTransform tabIndMask;
        void Onglets(Transform p)
        {
            var box = U.Img("onglets", p, (CW - 440) / 2f, 22, 440, 60, Res.Spr("td_tabs.png"), Color.white).rectTransform;
            box.gameObject.AddComponent<Mask>().showMaskGraphic = true;   // 0.1.59 : tout est coupe dans la forme a coins coupes (clip-path de la maquette)
            U.Img("contour", box, 0, 0, 440, 60, Res.Spr("td_tabs_o.png"), Color.white).transform.SetAsLastSibling();
            tabIndGlow = U.Img("lueur", box, 5, 50, 215, 24, Res.Soft, new Color(0, 0, 0, 0)); tabIndGlow.type = Image.Type.Sliced;
            tabInd = U.Box("indicateur", box, 5, 5, 215, 50);
            { var mk = Cut("forme", tabInd, 0, 0, 215, 50, false, Color.white); mk.gameObject.AddComponent<Mask>().showMaskGraphic = false; tabIndMask = mk.rectTransform; }   // 0.1.133 : onglet actif a coins coupes
            tabIndBg = U.Fill("fond", tabIndMask, Res.Grad(true, Color.white, new Color(1, 1, 1, 0.26f)), Color.white);
            tabIndLine = U.Img("trait", tabIndMask, 0, 48, 215, 2, null, Green);
            tabIndTop = Cut("contour", tabInd, 0, 0, 215, 50, true, A(Green, 0.5f));   // 0.1.133 : contour a coins coupes
            string[] lab = { "ENTRAÎNEMENT", "DÉFI DU JOUR" }; string[] ico = { "td_ring.png", "star.png" };
            for (int i = 0; i < 2; i++)
            {
                int k = i; var b = U.Box("onglet" + i, box, 5 + 215 * i, 5, 215, 50);
                // 0.1.67 : pastille carree (coins droits), pleine et lumineuse quand l onglet est actif
                tabGlow[i] = U.Halo(b, 32, 25, 70, 70, new Color(0, 0, 0, 0));
                tabDiaF[i] = Cut("pastille", b, 32 - 15, 25 - 15, 30, 30, false, Res.C("#16171a"));   // 0.1.133 : pastille a coins coupes
                tabDia[i] = new List<Image> { Cut("bord", tabDiaF[i].transform, 0, 0, 30, 30, true, Res.C("#2c2d30")) };
                tabIco[i] = U.Img("icone", b, 32 - 7.5f, 25 - 7.5f, 15, 15, Res.Spr(ico[i]), Res.C("#4a4c52"));
                tabL[i] = T("nom", b, 60, 14f, 139, "rajb", 15, 3, Color.white, lab[i], 0); Fit(tabL[i], 139);
                if (pipSpr == null) pipSpr = PipSpr(); int np = 6; if (i == 1) { try { np = Mathf.Clamp(SafeDailyCount(), 1, 10); } catch { np = 6; } } float pw = (140.4f - 1.4f * (np - 1)) / np; tabPip[i] = new Image[np]; for (int q = 0; q < np; q++) tabPip[i][q] = U.Img("cran", b, 60 + q * (pw + 1.4f), 24.5f, pw, 4f, pipSpr, Res.C("#26282c"));   /* 0.1.171 : defis du jour = un cran par defi */   // 0.1.133 : 6 crans biseautes, sur toute la largeur du titre
                tabS[i] = T("sous", b, 60, 38f, 139, "rajs", 10, 1.5f, Res.C("#4a4c52"), "", 0);
                U.Click(b, () => SetTab(k));
            }
            box.Find("contour").SetAsLastSibling();
            an.Each.Add(t =>
            {
                float e = Bez(0.4f, 1.4f, 0.5f, 1f, (Time.unscaledTime - tabAt) / 0.35f); float xx = Mathf.LerpUnclamped(tabFrom, tabTo, e);
                tabInd.anchoredPosition = new Vector2(xx, -5); tabIndGlow.rectTransform.anchoredPosition = new Vector2(xx, -42);
                var ic = tab == 1 ? Gold : Green; float dt = Mathf.Clamp01(Time.unscaledDeltaTime / 0.3f * 3f);
                tabIndBg.color = Color.Lerp(tabIndBg.color, A(ic, 31f / 255f), dt); tabIndLine.color = Color.Lerp(tabIndLine.color, ic, dt); if (tabIndTop != null) tabIndTop.color = Color.Lerp(tabIndTop.color, A(ic, 0.55f), dt); tabIndGlow.color = Color.Lerp(tabIndGlow.color, A(ic, 0.35f), dt);
                for (int i = 0; i < 2; i++)
                {
                    bool on = i == tab; var c = i == 1 ? Gold : Green;
                    tabL[i].color = Color.Lerp(tabL[i].color, on ? Color.white : Res.C("#6d7076"), dt);
                    tabIco[i].color = Color.Lerp(tabIco[i].color, on ? Res.C("#0a0a0b") : Res.C("#4a4c52"), dt);
                    tabDiaF[i].color = Color.Lerp(tabDiaF[i].color, on ? c : Res.C("#16171a"), dt);
                    tabGlow[i].color = Color.Lerp(tabGlow[i].color, on ? A(c, 0.35f + 0.15f * Wave(t, 2f)) : new Color(0, 0, 0, 0), dt);
                    foreach (var bd in tabDia[i]) bd.color = Color.Lerp(bd.color, on ? c : Res.C("#2c2d30"), dt);

                }
                var n = DateTime.Now; var dd = n.Date.AddDays(1) - n;
                int txp = 0, ddone = 0, dcount = SafeDailyCount(); try { txp = RangeGame.TrainXpToday(); ddone = RangeGame.DailyDone(); } catch { }
                string s0 = txp + "/300 XP AUJ.", s1 = ddone + "/" + dcount + " · " + dd.Hours.ToString("00") + ":" + dd.Minutes.ToString("00") + ":" + dd.Seconds.ToString("00");
                if (tabS[0].Text != s0) tabS[0].Set(s0); if (tabS[1].Text != s1) tabS[1].Set(s1);
                tabS[0].color = tab == 0 ? Green : Res.C("#4a4c52");
                tabS[1].color = tab == 1 ? A(Gold, Mathf.Lerp(0.55f, 1f, Wave(t, 1.6f))) : Res.C("#4a4c52");
                int f0 = Mathf.Clamp(Mathf.FloorToInt(txp / 50f), 0, 6), f1 = Mathf.Clamp(ddone, 0, tabPip[1].Length);   // 0.1.132 : 50 XP par cran, defis faits sur 6
                for (int i = 0; i < 2; i++) { bool on = i == tab; var c = i == 1 ? Gold : Green; int fl = i == 0 ? f0 : f1; for (int q = 0; q < tabPip[i].Length; q++) { var want = q < fl ? (on ? c : A(c, 0.38f)) : (on ? A(c, 0.16f) : Res.C("#232528")); tabPip[i][q].color = Color.Lerp(tabPip[i][q].color, want, dt); } }
            });
            tabIndBg.color = A(Green, 31f / 255f); tabIndGlow.color = A(Green, 0.35f);
        }
        static int SafeDailyCount() { try { return RangeGame.Today().Count; } catch { return 0; } }
        void SetTab(int t)
        {
            if (t == tab) return;
            tabFrom = tabInd != null ? tabInd.anchoredPosition.x : 5f; tabTo = t == 1 ? 220f : 5f; tabAt = Time.unscaledTime;
            tab = t; BuildCards(); Go(t == 0 ? 1 : 0, false, true);
        }

        // ---- rang ----
        void Rang(Transform p)
        {
            int rk = RangeGame.Rank(), into = RangeGame.Into(), need = RangeGame.Need(rk); int tier = Mathf.Clamp((rk - 1) / 10, 0, 9);
            float bx = CW - 86 - 320; var b = U.Img("rang", p, bx, 22, 320, 60, Res.Spr("td_rank.png"), Color.white).rectTransform;
            U.Img("insigne", b, 9, 4, 46, 52, Res.Spr("td_hex.png"), Color.white);
            float cx = 9 + 46 + 12, cw = 320 - 1 - 14 - cx;   // colonne : 238 px
            var pt = T("t", b, 0, 15, 100, "rajb", 10, 2, Res.C("#b9bcc1"), "RANG " + rk, 1); float pw = pt.TW + 14 + 2;
            var pill = U.Box("pilule", b, cx + cw - pw, 7, pw, 16); U.Border(pill, pw, 16, BW, Res.C("#3a3c40"));
            pt.rectTransform.SetParent(pill, false); pt.rectTransform.anchoredPosition = new Vector2(0, -(8 - pt.rectTransform.sizeDelta.y / 2f)); pt.rectTransform.sizeDelta = new Vector2(pw, pt.rectTransform.sizeDelta.y);
            var ti = T("grade", b, cx, 15, cw - pw - 8, "rajb", 15, 2, Color.white, TierNames[tier], 0); Fit(ti, cw - pw - 8);
            float frac = rk >= 100 ? 1f : Mathf.Clamp01(into / (float)need); float bw = (cw - 27f) / 10f;
            for (int i = 0; i < 10; i++)
            {
                const float SK = 2.548f;   // penche de 20 degres sur 7 px
                var bk = U.Img("bloc" + i, b, cx + i * (bw + 3) - SK / 2f, 29, bw + SK, 7, Para("td_para.png"), Res.C("#1c1d20")); bk.type = Image.Type.Sliced; bk.pixelsPerUnitMultiplier = 4f; bk.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                float f = Mathf.Clamp01(frac * 10f - i);
                if (f > 0) { var pf = U.Img("plein", bk.transform, 0, 0, bw * f + SK, 7, Para("td_parafill.png"), Color.white); pf.type = Image.Type.Sliced; pf.pixelsPerUnitMultiplier = 4f; }
                var sh = U.Fill("eclat", bk.transform, Res.Grad(false, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.8f), new Color(1, 1, 1, 0)), new Color(1, 1, 1, 0));
                float dl = i * 0.08f; an.Each.Add(t => { float q = Mathf.Repeat(t - dl, 2.8f) / 2.8f * 100f; sh.color = new Color(1, 1, 1, Keys(q, new[] { 70f, 78f, 100f }, new[] { 0f, 0.9f, 0f })); });
            }
            if (rk >= 100) T("xp", b, cx, 47.5f, cw, "rajs", 11, 0, Txt, "RANG MAXIMUM", 0);
            else
            {
                var a1 = T("xp", b, cx, 47.5f, 120, "rajs", 11, 0, Txt, U.N(into), 0);
                T("xp2", b, cx + a1.TW + Sp("rajs", 11), 47.5f, 140, "rajs", 11, 0, Res.C("#6d7076"), "/ " + U.N(need) + " XP", 0);
                var r2 = T("next2", b, cx, 47.5f, cw, "rajs", 11, 0, Green, U.N(need - into) + " XP", 2);
                T("next", b, cx, 47.5f, cw - r2.TW - Sp("rajs", 11), "rajs", 11, 0, Res.C("#6d7076"), "RANG " + (rk + 1) + " DANS", 2);
            }
        }

        static readonly Dictionary<string, Sprite> paraS = new Dictionary<string, Sprite>();
        static Sprite Para(string n) { Sprite sp; if (!paraS.TryGetValue(n, out sp) || sp == null) { sp = Res.Make(Res.Tex(n), new Vector4(10.2f, 0, 10.2f, 0)); paraS[n] = sp; } return sp; }
        // ---- cartes ----
        RectTransform pile; int tab; readonly List<Action<float>> cardAnims = new List<Action<float>>();
        Image[] cardOut, cardIco, cardGlow; CanvasGroup[] cardCg; float[] cX, cS, cA;
        void Anim(Action<float> f) { cardAnims.Add(f); an.Each.Add(f); }
        void BuildCards()
        {
            foreach (var f in cardAnims) an.Each.Remove(f); cardAnims.Clear();
            for (int i = pile.childCount - 1; i >= 0; i--) { var ch = pile.GetChild(i); ch.SetParent(null); Destroy(ch.gameObject); }
            items.Clear();
            if (tab == 0) for (int m = 0; m < 7; m++) items.Add(new Item { Mode = m });
            else { try { var td = RangeGame.Today(); for (int j = 0; j < td.Count; j++) items.Add(new Item { Mode = td[j].Mode, Daily = j }); } catch { } }
            if (items.Count == 0) items.Add(new Item { Mode = 0 });
            N = items.Count; cards = new RectTransform[N]; cardOut = new Image[N]; cardIco = new Image[N]; cardGlow = new Image[N]; cardCg = new CanvasGroup[N]; cX = new float[N]; cS = new float[N]; cA = new float[N];
            int s0 = Mathf.Clamp(tab == 0 ? 1 : 0, 0, N - 1);
            for (int i = 0; i < N; i++)
            {
                int k = i; int md = items[i].Mode; int a = Math.Abs(i - s0);
                var c = U.BoxC("carte" + i, pile, CarX, 222, 180, 252); cards[i] = c;
                cardOut[i] = c.gameObject.AddComponent<Image>(); cardOut[i].sprite = Res.Spr("td_card_out.png"); cardOut[i].color = a == 0 ? Res.C("#b9bcc1") : Res.C("#4a4c52");
                cardCg[i] = c.gameObject.AddComponent<CanvasGroup>();
                U.Img("fond", c, 2, 2, 176, 248, Res.Spr("td_card_in.png"), Color.white);
                cardGlow[i] = U.Halo(c, 90, 108, 160, 160, new Color(1, 1, 1, 0));
                var ic = U.Img("logo", c, 40, 58, 100, 100, null, Res.C("#8a8d92")); ic.enabled = false; cardIco[i] = ic;   // 0.1.79 : sert juste de reference de selection
                var fi = new FilmIcon(c, md, ic); Anim(fi.Tick);   // 0.1.80 : animations 3D pre-rendues
                var ln = Wrap(RDTranslate.En ? RDTranslate.Tr(RangeGame.Names[md]) : RangeGame.Names[md], "rajb", 20, 2, 152);   /* 1.1.18 : coupe le nom deja traduit (avant : chaque morceau francais etait traduit a part) */
                for (int l = 0; l < ln.Count; l++) { var nt = T("nom" + l, c, 14, 238 - 21f * (ln.Count - l) + 10.5f, 152, "rajb", 20, 2, Txt, ln[l], 0); Fit(nt, 152); }
                if (items[i].Daily >= 0)
                {
                    bool myst = false; try { myst = RangeGame.Today()[items[i].Daily].Mystery; } catch { }
                    if (myst) { var mt = T("t", c, 0, 0, 100, "rajb", 10, 2, Res.C("#0a0a0b"), "MYSTÈRE", 1); float mw = mt.TW + 16; var mb = U.Img("mystere", c, 180 - 10 - mw, 10, mw, 16, null, Res.C("#b9a3ea")); mt.rectTransform.SetParent(mb.transform, false); mt.rectTransform.anchoredPosition = new Vector2(0, -(8 - mt.rectTransform.sizeDelta.y / 2f)); mt.rectTransform.sizeDelta = new Vector2(mw, mt.rectTransform.sizeDelta.y); var mr = mb.rectTransform; mr.pivot = new Vector2(1, 1); int ci = i; Anim(t => { float s = Mathf.Max(0.1f, cS[ci]); mr.localScale = Vector3.one / s; mr.anchoredPosition = new Vector2(180 - 10f / s, -10f / s); }); }
                }
                cX[i] = CarX + (i - s0) * 190; cS[i] = a == 0 ? 1f : a == 1 ? 0.82f : 0.66f; cA[i] = a == 0 ? 1f : a == 1 ? 0.55f : a == 2 ? 0.3f : 0f;
                U.Click(c, () => Go(k));
            }
        }
        internal static List<string> Wrap(string txt, string font, float size, float ls, float maxW)
        {
            var f = BFont.Get(font); var res = new List<string>(); string cur = "";
            foreach (var w in txt.Split(' ')) { string tryS = cur.Length == 0 ? w : cur + " " + w; if (cur.Length > 0 && MW(font, tryS, size, ls) > maxW) { res.Add(cur); cur = w; } else cur = tryS; }
            if (cur.Length > 0) res.Add(cur); return res;
        }
        const float CarX = 896f;   // 0.1.83 : centre du carrousel (la colonne de gauche sert au cadre du record)
        void Carousel(float t)
        {
            if (cards == null) return; float dt = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
            for (int i = 0; i < N; i++)
            {
                int a = Math.Abs(i - sel);
                float tx = CarX + (i - sel) * 190, ts = a == 0 ? 1f : a == 1 ? 0.82f : 0.66f, ta = a == 0 ? 1f : a == 1 ? 0.55f : a == 2 ? 0.3f : 0f;
                cX[i] = Mathf.Lerp(cX[i], tx, dt); cS[i] = Mathf.Lerp(cS[i], ts, dt); cA[i] = Mathf.Lerp(cA[i], ta, dt);
                cards[i].anchoredPosition = new Vector2(cX[i], -222); cards[i].localScale = Vector3.one * cS[i];
                cardCg[i].alpha = cA[i]; cardCg[i].blocksRaycasts = a <= 2;
                cardOut[i].color = Color.Lerp(cardOut[i].color, a == 0 ? Res.C("#b9bcc1") : Res.C("#4a4c52"), dt);
                cardIco[i].color = Color.Lerp(cardIco[i].color, a == 0 ? Res.C("#e6e8eb") : Res.C("#8a8d92"), dt);
                cardGlow[i].color = Color.Lerp(cardGlow[i].color, new Color(1, 1, 1, a == 0 ? 0.2f : 0f), dt);
            }
            // la carte du milieu devant (z-index 10 - ecart)
            var order = Enumerable.Range(0, N).OrderByDescending(i => Math.Abs(i - sel)).ToList();
            for (int k = 0; k < order.Count; k++) if (cards[order[k]].GetSiblingIndex() != k) cards[order[k]].SetSiblingIndex(k);
        }

        // ---- record ----
        RectTransform recTarget, recPill; BText recVal, recUnit, recMedal, recWhen, recBtnT; Image recBtnA; List<Image> recPillB; TDShots.Entry recLast;
        void Record(Transform p)
        {
            var b = Rect1("record", p, 30, 96, 342, 640, new Color(0.039f, 0.039f, 0.043f, 0.8f), Res.C("#2c2d30")).rectTransform;   // 0.1.83 : cadre agrandi (toute la colonne de gauche)
            U.Img("lueur", b, 1, 124, 340, 430, Res.Glow, new Color(1, 1, 1, 0.035f));
            U.Img("sep", b, 20, 123, 302, BW, null, Res.C("#1c1d20"));
            recTarget = U.Box("cible", b, 1, 124, 340, 430);
            float rx = 20, rw = 302;
            recTitle = T("titre", b, rx, 24.5f, rw, "rajb", 11, 3, Res.C("#6d7076"), "TON RECORD", 0);
            recVal = T("valeur", b, rx, 60, rw, "rajb", 48, 0, Color.white, "", 0);
            recUnit = T("unite", b, rx, 71.5f, rw, "rajb", 15, 2, Res.C("#8a8d92"), "", 0);
            recPill = U.Box("medaille", b, rx, 94, 100, 20); U.Border(recPill, 100, 20, BW, Res.C("#6d7076")); recPillB = Borders(recPill);
            recMedal = T("t", recPill, 0, 10, 100, "rajb", 12, 3, Res.C("#6d7076"), "", 1);
            recWhen = T("quand", b, rx, 579f, rw, "rajs", 12, 0, Res.C("#8a8d92"), "", 0);
            var bt = U.Box("dernier", b, rx, 594, rw, 30); U.Border(bt, rw, 30, BW, Res.C("#3a3c40"));
            recBtnT = T("t", bt, 0, 15, rw - 14, "rajb", 12, 2, Txt, "VOIR LE DERNIER TIR", 1); Fit(recBtnT, rw - 26);   // la police n'a pas le signe › : petite fleche a cote
            recBtnA = U.Img("fleche", bt, (rw - 14) / 2f + recBtnT.TW / 2f + 4, 15 - 4.5f, 9, 9, Res.Spr("arr.png"), Txt);
            U.Click(bt, () => { if (recLast == null) return; var d = recLast.ToData(); Close(); TDResult.Show(d); });
        }
        int curDaily = -1; BText recTitle; object[] recArgs; bool recDayNight;
        void RefreshRecord() { MarkFx(); try { if (recArgs != null) SetRecord((int)recArgs[0], (int)recArgs[1], (bool)recArgs[2], (float)recArgs[3]); } catch { } }   // 0.1.87 : la lune fait passer les cibles en fluo
        void SetRecord(int mode, int lv, bool has, float best)
        {
            string num = has ? Fmt(mode, best).Split(' ')[0] : "—"; string unitS = RangeGame.UnitOf(mode).ToUpperInvariant();
            if (has && RDTranslate.En && unitS == "MOA") { var cv = RDTranslate.Tr(Fmt(mode, best)); int sp = cv.LastIndexOf(' '); if (sp > 0) { num = cv.Substring(0, sp); unitS = cv.Substring(sp + 1).ToUpperInvariant(); } }   // 1.1.16 : valeur convertie en cm avec son unite
            recVal.Set(num); recVal.Size = 48; recVal.SetVerticesDirty();
            recUnit.Set(has ? unitS : "PAS ENCORE TENTÉ");
            float rx = 20, rw = 302f;
            Fit(recVal, rw - 20); float vw = recVal.TW; recUnit.Size = 15; recUnit.SetVerticesDirty(); Fit(recUnit, Mathf.Max(30, rw - vw - 6));
            recUnit.rectTransform.anchoredPosition = new Vector2(rx + vw + 6, -(71.5f - recUnit.rectTransform.sizeDelta.y / 2f));
            var mc = MedC(lv); recMedal.Set(MedN[lv]); recMedal.color = mc; recMedal.Size = 12; recMedal.SetVerticesDirty(); Fit(recMedal, rw - 22);
            float pw = recMedal.TW + 20 + 2; recPill.sizeDelta = new Vector2(pw, 20); recMedal.rectTransform.sizeDelta = new Vector2(pw, recMedal.rectTransform.sizeDelta.y);
            foreach (var bd in recPillB) { bd.color = mc; var r = bd.rectTransform; if (bd.name == "bt" || bd.name == "bb") r.sizeDelta = new Vector2(pw, BW); else if (bd.name == "br") r.anchoredPosition = new Vector2(pw - BW, 0); }
            // record : impacts enregistres (s'ils correspondent bien au record actuel)
            var be = TDShots.Best(mode); if (be != null && (!has || Mathf.Abs(be.Val - best) > 0.006f)) be = null;
            recLast = TDShots.Last(mode);
            bool dly = curDaily >= 0; if (dly) { be = null; recLast = TDShots.LastDay(curDaily); }   // 0.1.131 : defi du jour -> seulement un tir fait aujourd'hui sur ce defi
            recTitle.Set(dly ? "TON MEILLEUR DU JOUR" : "TON RECORD"); recTitle.Size = 11; recTitle.Ls = 3; recTitle.SetVerticesDirty(); { int g = 0; while (recTitle.TW > recTitle.rectTransform.sizeDelta.x && g++ < 30) { if (recTitle.Ls > 1f) recTitle.Ls -= 0.5f; else if (recTitle.Size > 8f) recTitle.Size -= 0.5f; else break; recTitle.SetVerticesDirty(); } }   // 0.1.82 : le titre ne depasse plus du cadre
            string when = dly ? "Pas encore réussi aujourd’hui" : "Jamais réussi";
            if (dly && lv > 0) when = "Défi du jour · aujourd’hui";
            else if (lv > 0)
            {
                var parts = new List<string>();
                if (be != null) { parts.Add(TDShots.Day(be.Date)); parts.Add(be.Weapon); if (be.Dist > 0.5f) parts.Add(Mathf.RoundToInt(be.Dist) + " m"); }
                else { var w = RangeGame.BestWeapon(mode); if (!string.IsNullOrEmpty(w)) parts.Add(w); }
                when = parts.Count > 0 ? string.Join(" · ", parts.ToArray()) : "Record enregistré";
            }
            recWhen.Set(when); recWhen.Size = 12; recWhen.SetVerticesDirty(); Fit(recWhen, rw);
            recBtnT.color = recLast != null ? Txt : Res.C("#4a4c52"); recBtnA.color = recBtnT.color;
            // cibles
            for (int i = recTarget.childCount - 1; i >= 0; i--) { var ch = recTarget.GetChild(i); ch.SetParent(null); Destroy(ch.gameObject); }
            var sh = recLast ?? be;   // 0.1.120 : on montre le carton (et les impacts) du dernier tir sur ce defi ; sinon ceux du record
            if (sh == null) { PostersPlugin.Log.LogInfo("[defis] " + RangeGame.Names[Mathf.Clamp(mode, 0, RangeGame.Names.Length - 1)].ToLowerInvariant() + " : aucun tir, panneau vide"); return; }   // 0.1.121 : jamais tire sur ce defi -> rien
            List<Vector2> pr = sh != null ? sh.Round : null, pb = sh != null ? sh.Back : null;
            bool dual, rnd;
            if (sh != null && (sh.Round.Count > 0 || sh.Back.Count > 0)) { dual = sh.Round.Count > 0 && sh.Back.Count > 0; rnd = !dual && sh.Round.Count > 0; }
            else { dual = false; rnd = false; }
            string tg = sh.Tgt ?? "";   // 0.1.106 : le carton sur lequel on a tire
            PostersPlugin.Log.LogInfo("[defis] " + RangeGame.Names[Mathf.Clamp(mode, 0, RangeGame.Names.Length - 1)].ToLowerInvariant() + " : carton " + tg + (sh == recLast ? " (dernier tir du " + sh.Date + ")" : " (record)"));
            Color lc = Res.C("#6d7076");   // 0.1.83 : cadre de 340 x 430, cibles agrandies
            if (dual)
            {
                /* 0.1.206 : ronde + fond -> onglets (RONDE, puis un onglet par carton du fond), comme la fenetre de resultat */
                var lab = new List<string>(); var draw = new List<Action>();
                lab.Add("RONDE · " + pr.Count); draw.Add(() => Rond(recTarget, 170, 215, 300, pr));
                if (sh.Per != null && sh.Per.Count > 0) { int c = 0; foreach (var kv in sh.Per) { var id = kv.Key; var pts = kv.Value; c++; lab.Add((sh.Per.Count > 1 ? "CIBLE " + c : "DU FOND") + " · " + pts.Count); draw.Add(() => Silh(recTarget, 170, 228, 300, 390, pts, false, id)); } }
                else { lab.Add("DU FOND · " + pb.Count); draw.Add(() => Silh(recTarget, 170, 228, 300, 390, pb, false, tg)); }
                if (recTabMode != mode) { recTabMode = mode; recTab = 0; } if (recTab >= lab.Count) recTab = 0;
                float tw = (330f - 6f * (lab.Count - 1)) / lab.Count;
                for (int i = 0; i < lab.Count; i++)
                {
                    int k = i; bool on = i == recTab; var tb = U.Box("onglet", recTarget, 5 + i * (tw + 6), 2, tw, 26);
                    U.Img("fond", tb, 0, 0, tw, 26, null, on ? Res.C("#2a2618") : Res.C("#131417"));
                    U.Border(tb, tw, 26, BW, on ? Gold : Res.C("#3a3c40"));
                    T("t", tb, 0, 13, tw, "rajb", 11, 2, on ? Gold : Res.C("#8a8d92"), lab[i], 1);
                    U.Click(tb, () => { recTab = k; RefreshRecord(); });
                }
                draw[recTab]();
                PostersPlugin.Log.LogInfo("[defis] onglets : ronde + fond (" + lab.Count + "), affiche " + lab[recTab]);
            }
            else if (rnd)
            {
                Rond(recTarget, 170, 200, 300, pr);
                T("l1", recTarget, 0, 372, 340, "rajb", 10, 2, lc, "RONDE · " + (pr != null ? pr.Count : 0), 1);
            }
            else if (sh.Per != null && sh.Per.Count > 1)
            {
                // 0.1.123 : plusieurs cartons touches -> un onglet par carton
                var ids = sh.Per.Keys.ToList(); if (recTabMode != mode) { recTabMode = mode; recTab = 0; } if (recTab >= ids.Count) recTab = 0;
                float tw = (330f - 6f * (ids.Count - 1)) / ids.Count;
                for (int i = 0; i < ids.Count; i++)
                {
                    int k = i; bool on = i == recTab; var tb = U.Box("onglet", recTarget, 5 + i * (tw + 6), 2, tw, 26);
                    U.Img("fond", tb, 0, 0, tw, 26, null, on ? Res.C("#2a2618") : Res.C("#131417"));
                    U.Border(tb, tw, 26, BW, on ? Gold : Res.C("#3a3c40"));
                    T("t", tb, 0, 13, tw, "rajb", 11, 2, on ? Gold : Res.C("#8a8d92"), "CIBLE " + (i + 1) + " · " + sh.Per[ids[i]].Count, 1);
                    U.Click(tb, () => { recTab = k; RefreshRecord(); });
                }
                Silh(recTarget, 170, 228, 300, 390, sh.Per[ids[recTab]], false, ids[recTab]);
                PostersPlugin.Log.LogInfo("[defis] onglets : " + ids.Count + " cartons, affiche " + ids[recTab] + " (" + sh.Per[ids[recTab]].Count + " impact(s))");
            }
            else Silh(recTarget, 170, 210, 300, 410, pb, false, tg);
        }
        int recTab, recTabMode = -1;
        // petite cible ronde (viewBox 100) ; impacts : x, y en demi-largeur (comme la fenetre de resultat)
        static void Rond(Transform p, float cx, float cy, float s, List<Vector2> pts)
        {
            var im = U.Img("ronde", p, cx - s / 2f, cy - s / 2f, s, s, Res.Spr("td_tround.png"), Color.white);
            if (pts == null) return; float k = s / 100f, sh = 5.5f * k;   // 0.1.83 : trou de rayon 2,2
            foreach (var v in pts) { float x = 50 + v.x * 48, y = 50 - v.y * 48; if (x < 2 || x > 98 || y < 2 || y > 98) continue; U.Img("impact", im.transform, x * k - sh / 2f, y * k - sh / 2f, sh, sh, Res.Spr("td_shot.png"), Color.white); }
        }
        // silhouette (viewBox 150 x 230) ; impacts : x, y en demi-hauteur, centre a 57 % de la hauteur
        // 0.1.87 : cible en carton de PraED-lab. Les impacts sont mesures sur la cible du jeu (cadre 150 x 230, centre de poitrine en 75,140) :
        // on aligne ce centre sur le centre de la zone 10 de l'image, et la hauteur du jeu (230) sur la hauteur de la silhouette.
        static void Silh(Transform p, float cx, float cy, float bw, float bh, List<Vector2> pts, bool small, string id)
        {
            Vector4 d; if (string.IsNullOrEmpty(id) || !StandTargets.D.TryGetValue(id, out d)) return;
            float k = Mathf.Min(bw / d.x, bh / d.y), w = d.x * k, h = d.y * k;
            var im = U.Img("silhouette", p, cx - w / 2f, cy - h / 2f, w, h, SprMip("tgt_" + id + ".png"), Color.white);
            if (pts == null) return; float u = d.y / 230f / StandTargets.Scale, sh = (small ? 13f : 10f) * u * k;   // 0.1.89 : meme echelle que le carton du stand
            foreach (var v in pts)
            {
                float fx = 75 + v.x * 115, fy = 140 - v.y * 115, ix = d.z + (fx - 75) * u, iy = d.w + (fy - 140) * u;
                if (ix < 0 || ix > d.x || iy < 0 || iy > d.y) continue;
                U.Img("impact", im.transform, ix * k - sh / 2f, iy * k - sh / 2f, sh, sh, Res.Spr("td_shot.png"), Color.white);
            }
        }

        // ---- conditions ----
        void Conditions(List<KeyValuePair<string, string>> cols)
        {
            for (int i = infoBar.childCount - 1; i >= 0; i--) { var ch = infoBar.GetChild(i); ch.SetParent(null); Destroy(ch.gameObject); }
            blinkG.Clear(); int n = cols.Count; float w = (1020f - 8f * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                float x = i * (w + 8); var c = Rect1("case", infoBar, x, 0, w, 58, Res.C("#131417"), Res.C("#34363a")).rectTransform;
                T("l", c, 0, 18.5f, w, "rajs", 10, 3, Res.C("#6d7076"), cols[i].Key, 1);
                var v = T("v", c, 0, 36, w, "rajb", 17, 1, Green, cols[i].Value, 1); Fit(v, w - 16); blinkG.Add(v);
                U.Img("trait", c, 11, 55, w - 22, 2, null, tab == 1 && cols[i].Value != "LIBRE" ? Gold : Res.C("#2a2c30"));
            }
        }

        // ---- paliers : orbes de cristal ----
        readonly Image[] pOrb = new Image[4], pGlow = new Image[4]; readonly RectTransform[] pStars = new RectTransform[4], pSheen = new RectTransform[4];
        readonly BText[] pName = new BText[4], pGoal = new BText[4], pRew = new BText[4]; readonly Image[] pChk = new Image[4]; Image pFill; float pFillTo;
        void Paliers(Transform p)
        {
            var b = Rect1("paliers", p, 386, 491, 1020, 171, new Color(0.039f, 0.039f, 0.043f, 0.8f), Res.C("#2c2d30")).rectTransform;
            float ox = 21, oy = 19.5f, gw = 978, col = gw / 4f; const float K = 1.25f, OC = 35f;   // 0.1.68 : paliers et orbes +25 %, contenu centre
            U.Img("rail", b, ox + gw * 0.125f, oy + OC - 2.5f, gw * 0.75f, 5, null, Res.C("#1c1d20"));
            pFill = U.Img("rempli", b, ox + gw * 0.125f, oy + OC - 2.5f, 0, 5, null, Color.white);
            var tc = new[] { Bronze, Silver, Gold, Plat }; string[] tn = { "BRONZE", "ARGENT", "OR", "PLATINE" };
            for (int i = 0; i < 4; i++)
            {
                int k = i; float cx = ox + col * (i + 0.5f);
                pGlow[i] = U.Halo(b, cx, oy + OC, 110 * K, 110 * K, new Color(0, 0, 0, 0));
                var o = U.BoxC("orbe" + i, b, cx, oy + OC, 56, 56); o.localScale = Vector3.one * K; pOrb[i] = o.gameObject.AddComponent<Image>(); pOrb[i].sprite = Res.Spr("td_orbx.png"); pOrb[i].raycastTarget = false;
                var mk = U.Box("masque", o, 0, 0, 56, 56); var mi = mk.gameObject.AddComponent<Image>(); mi.sprite = Res.Circle; mi.raycastTarget = false; mk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var sh = U.Img("reflet", mk, 20, -10, 16, 76, Res.Grad(false, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.85f), new Color(1, 1, 1, 0)), Color.white); sh.rectTransform.pivot = new Vector2(0.5f, 0.5f); sh.rectTransform.anchoredPosition = new Vector2(28, -28); pSheen[i] = sh.rectTransform;
                an.Each.Add(t => { float q = Mathf.Repeat(t, 2.6f) / 2.6f; float e = q < 0.55f ? 0f : (q - 0.55f) / 0.45f; pSheen[k].localEulerAngles = new Vector3(0, 0, 20); pSheen[k].anchoredPosition = new Vector2(28 + Mathf.Lerp(-70f, 70f, e), -28); });
                // etoiles noires : 1 / 2 / triangle / carre
                var st = U.BoxC("etoiles", o, 28, 28, 56, 56); pStars[i] = st;
                // 0.1.59 : 0.1.62 : etoile a 5 branches ★ (DejaVu Sans), place comme le texte du navigateur :
                // avance 0,838 em, espacement -1 px, interligne 1 em, bloc centre dans l'orbe
                float fs = 15f, adv = fs * 0.89648f;
                int[] rows = i == 0 ? new[] { 1 } : i == 1 ? new[] { 2 } : i == 2 ? new[] { 1, 2 } : new[] { 2, 2 };
                U.Img("etoiles", st, 0, 0, 56, 56, SprMip("td_stars" + (i + 1) + ".png"), Res.C("#0a0a0b"));   // 0.1.81 : une seule image par palier, meme rendu pour toutes les etoiles
                pName[i] = T("nom" + i, b, cx - col / 2f, oy + 83f, col, "rajb", 16, 3, tc[i], tn[i], 1);
                pGoal[i] = T("val" + i, b, cx - col / 2f, oy + 104f, col, "rajs", 16, 0, Res.C("#b9bcc1"), "", 1);
                pRew[i] = T("rec" + i, b, cx - col / 2f, oy + 124.5f, col, "rajs", 15, 0, Txt, RewM[i], 1); Fit(pRew[i], col - 6);
                pChk[i] = U.Img("ok", b, 0, oy + 124.5f - 7.5f, 15, 15, Res.Spr("td_check.png"), Res.C("#6d7076"));
            }
            an.Each.Add(t => { float cur = pFill.rectTransform.sizeDelta.x; pFill.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(cur, pFillTo, Mathf.Clamp01(Time.unscaledDeltaTime * 6f)), 5); });
            pFill.sprite = Res.Grad(false, Res.C("#6d4a24"), Res.C("#b58a62"), Res.C("#c9ccd0"), Res.C("#e2c27a"));
        }

        // ---- bas : defi du jour, serie, COMMENCER ----
        BText reset;
        void Bas(Transform p)
        {
            const float Y = 678f, MY = 707f;
            // defi du jour
            var j = Rect1("jour", p, 30, 23, 300, 58, new Color(0.082f, 0.075f, 0.047f, 0.867f), Res.C("#6b5a2e")).rectTransform;
            T("a", j, 15, 20f, 200, "rajb", 11, 2, Gold, "DÉFI DU JOUR · ×2 XP", 0);
            reset = T("reset", j, 15, 20f, 270, "rajb", 13, 2, Green, "", 2); blinkReset = reset;
            string dn = "—";
            try
            {
                var td = RangeGame.Today();
                if (td.Count > 0) { var nm = RangeGame.Names[td[0].Mode]; if (RDTranslate.En) nm = RDTranslate.Tr(nm); dn = nm.Substring(0, 1) + nm.Substring(1).ToLowerInvariant();   /* 1.1.18 : nom traduit avant la mise en minuscules */ var cs = td[0].Cons; if (cs != null && cs.Length > 0) dn += " · " + CL(cs[0]).ToLowerInvariant(); }
            }
            catch { }
            var dt = T("b", j, 15, 37f, 270, "rajb", 15, 0, Txt, dn, 0); Fit(dt, 270);
            an.Each.Add(t => { var n = DateTime.Now; var d = n.Date.AddDays(1) - n; reset.Set(d.Hours.ToString("00") + ":" + d.Minutes.ToString("00") + ":" + d.Seconds.ToString("00")); reset.color = A(Green, Mathf.Lerp(0.35f, 1f, Wave(t, 1.6f))); });
            // serie
            int s = RangeGame.Streak(); bool done = RangeGame.StreakToday();
            float sx = 386, sw = CW - 30 - 270 - 14 - sx;   // 0.1.69 : 736 px, aligne sur la colonne de droite
            var r = U.Box("serie", p, sx, Y, sw, 58);
            { var rc = U.Click(r, () => { PostersPlugin.Log.LogInfo("[fenetre] clic sur la serie"); Close(); TDSerie.Show();   /* 0.1.216 : plus de fausse serie de test */ }); }   /* 0.1.200 : clic sur la serie -> fenetre Serie */
            U.Fill("fond", r, null, new Color(0.039f, 0.039f, 0.043f, 0.8f));
            U.Img("teinte", r, 0, 0, sw * 0.45f, 58, Res.Grad(false, Res.C("#1a120a"), new Color(0.039f, 0.039f, 0.043f, 0.8f)), Color.white);
            U.Border(r, sw, 58, BW, Res.C("#2c2d30"));
            float x = 15;
            var numT = T("nombre", r, x, 26, 80, "rajb", 34, 0, Orange, s.ToString(), 0); float nw = numT.TW;
            var nh = U.Halo(r, x + nw / 2f, 26, nw + 40, 50, A(Orange, 0.35f));
            nh.transform.SetSiblingIndex(numT.transform.GetSiblingIndex());
            numT.rectTransform.pivot = new Vector2(0.5f, 0.5f); numT.rectTransform.anchoredPosition = new Vector2(x + nw / 2f, -26); numT.Align = 1; numT.rectTransform.sizeDelta = new Vector2(nw + 4, numT.rectTransform.sizeDelta.y);
            an.Each.Add(t => numT.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, Wave(t, 1.4f)));
            x += nw + 5;
            var j1 = T("j1", r, x, 33.5f, 100, "rajb", 11, 2, Orange, s == 1 ? "JOUR" : "JOURS", 0);
            var j2 = T("j2", r, x, 44f, 100, "rajs", 10, 1, Res.C("#8a8d92"), "DE SÉRIE", 0);
            x += Mathf.Max(j1.TW, j2.TW) + 12;
            int todayIdx = done ? Mathf.Max(0, (s - 1) % 7) : s % 7; string[] DL = { "D", "L", "M", "M", "J", "V", "S" }; if (RDTranslate.En) { try { var dnm = new System.Globalization.CultureInfo(RDTranslate.Code).DateTimeFormat.ShortestDayNames; DL = dnm.Select(q => (q.Length > 2 ? q.Substring(0, 2) : q).ToUpperInvariant().TrimEnd('.')).ToArray(); } catch { } }   // 1.1.16 : jours dans la langue choisie
            for (int i = 0; i < 7; i++)
            {
                bool dn2 = done ? i <= todayIdx : i < todayIdx, today = i == todayIdx, chest = i == 6;
                string l = today ? "AUJ" : DL[(int)DateTime.Now.AddDays(i - todayIdx).DayOfWeek];
                var cell = U.Box("jour" + i, r, x + i * 34, 8, 30, 42);
                Image glow = null;
                if (!dn2 && (today || chest)) { glow = U.Img("lueur", cell, -12, -12, 54, 66, Res.Soft, new Color(0, 0, 0, 0)); glow.type = Image.Type.Sliced; }
                if (dn2) U.Fill("fond", cell, Res.Grad(true, Res.C("#f6c070"), Res.C("#d07a20")), Color.white);
                else U.Fill("fond", cell, null, today ? Res.C("#1a120a") : chest ? Res.C("#15130c") : Res.C("#111215"));
                U.Border(cell, 30, 42, BW, dn2 ? Res.C("#f6c070") : today ? Orange : chest ? Gold : Res.C("#2c2d30")); var bd = Borders(cell);
                Color lcol = dn2 ? Res.C("#0a0a0b") : today ? Orange : chest ? Gold : Res.C("#6d7076");
                T("l", cell, 0, 12f, 30, "rajb", 9, 1, lcol, l, 1);
                if (dn2) U.Img("ok", cell, 8, 20.5f, 14, 14, Res.Spr("td_check.png"), Res.C("#0a0a0b"));
                else if (chest) { var ci = U.Img("coffre", cell, 4, 17f, 22, 22, Res.Spr("cf00.png"), Color.white); ci.preserveAspect = true; }   /* 0.1.204 : coffre-fort au jour 7 */
                else if (today) T("i", cell, 0, 27.5f, 30, "rajs", 14, 0, Orange, "!", 1);
                else T("i", cell, 0, 27.5f, 30, "rajs", 14, 0, Res.C("#3a3c40"), "·", 1);
                if (!dn2 && today) an.Each.Add(t => { float k = Wave(t, 1.2f); var c = Color.Lerp(Res.C("#5a3a1a"), Orange, k); foreach (var q in bd) q.color = c; glow.color = A(Orange, 0.53f * k); });
                else if (!dn2 && chest) an.Each.Add(t => { float k = Wave(t, 2f); glow.color = A(Gold, Mathf.Lerp(0.8f, 0.33f, k)); glow.rectTransform.anchoredPosition = new Vector2(-Mathf.Lerp(16, 6, k), Mathf.Lerp(16, 6, k)); glow.rectTransform.sizeDelta = new Vector2(30 + 2 * Mathf.Lerp(16, 6, k), 42 + 2 * Mathf.Lerp(16, 6, k)); });
            }
            x += 7 * 34 - 4 + 12;
            float mul = 1f + Math.Min(10, s) * 0.1f;
            var b1 = T("bonus", r, x, 22.5f, 200, "rajb", 13, 0, Txt, "BONUS", 0);
            T("bonus2", r, x + b1.TW + Sp("rajb", 13), 22.5f, 200, "rajb", 13, 0, Orange, "×" + mul.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " XP", 0);
            if (done) T("aide", r, x, 37.5f, sw - x - 15, "rajs", 11, 0, Res.C("#8a8d92"), "Série gardée pour aujourd'hui", 0);
            else
            {
                float sp = Sp("rajs", 11);   // espaces entre morceaux : TextMeshPro ignore l'espace de fin
                var h1 = T("aide", r, x, 37.5f, 200, "rajs", 11, 0, Res.C("#8a8d92"), "Un défi avant", 0);
                var h2 = T("aide2", r, x + h1.TW + sp, 37.5f, 60, "rajs", 11, 0, Txt, "23:59", 0);
                T("aide3", r, x + h1.TW + sp + h2.TW + sp, 37.5f, 200, "rajs", 11, 0, Res.C("#8a8d92"), "pour la garder", 0);
            }
            // 0.1.153 : COMMENCER industriel, bandes de danger qui tournent autour, fondu au survol
            var gx = CW - 30 - 270;
            var halo = U.Img("lueur", p, gx - 16, Y - 16, 270 + 32, 58 + 32, Res.Soft, new Color(1, 1, 1, 0)); halo.type = Image.Type.Sliced;
            var g = U.Img("commencer", p, gx, Y, 270, 58, null, new Color(0, 0, 0, 0)); var gr = g.rectTransform;
            var mk = Cut("forme", gr, 0, 0, 270, 58, false, Color.white); mk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            StripeTex();
            const float SB = 6f, SP = 20f;   // epaisseur de la bande, taille d'une rayure
            Func<string, float, float, float, float, RawImage> Strip = (n, qx, qy, qw, qh) => { var rq = U.Box(n, mk.transform, qx, qy, qw, qh); var ri = rq.gameObject.AddComponent<RawImage>(); ri.texture = stripeTex; ri.raycastTarget = false; ri.uvRect = new Rect(0, 0, qw / SP, qh / SP); return ri; };
            var sTop = Strip("bande haut", 0, 0, 270, SB); var sBot = Strip("bande bas", 0, 58 - SB, 270, SB); var sL = Strip("bande gauche", 0, 0, SB, 58); var sR = Strip("bande droite", 270 - SB, 0, SB, 58);
            var inner = Cut("fond", mk.transform, SB - 1, SB - 1, 270 - 2 * (SB - 1), 58 - 2 * (SB - 1), false, Color.white);
            var ig = U.Fill("degrade", inner.transform, Res.Grad(true, Res.C("#2a2b2e"), Res.C("#121315")), Color.white); ig.raycastTarget = false;
            var gt = T("t", gr, 0, 29, 270, "rajb", 21, 5, Res.C("#f3d9b0"), "COMMENCER", 1); Fit(gt, 240);
            float ov = 0f, scroll = 0f; bool over = false; var hit = U.Click(gr, StartCountdown); hit.Enter = () => over = true; hit.Exit = () => over = false;
            an.Each.Add(t =>
            {
                ov = Mathf.MoveTowards(ov, over ? 1f : 0f, Time.unscaledDeltaTime / 0.35f);
                scroll += Time.unscaledDeltaTime * Mathf.Lerp(0.6f, 1.8f, ov);   // tourne dans le sens des aiguilles d'une montre, plus vite au survol
                var u = sTop.uvRect; u.x = -scroll; sTop.uvRect = u;
                u = sBot.uvRect; u.x = scroll; sBot.uvRect = u;
                u = sR.uvRect; u.y = scroll; sR.uvRect = u;
                u = sL.uvRect; u.y = -scroll; sL.uvRect = u;
                gt.color = Color.Lerp(Res.C("#f3d9b0"), Color.white, ov);
                halo.color = new Color(0.94f, 0.63f, 0.25f, Mathf.Lerp(0.08f + 0.08f * Wave(t, 1.8f), 0.3f, ov));
            });
        }
        static Texture2D stripeTex;
        internal static Texture2D StripeTex()
        {
            if (stripeTex == null)
            {
                stripeTex = new Texture2D(64, 64, TextureFormat.RGBA32, false); var px = new Color32[64 * 64]; Color32 o = new Color32(240, 160, 64, 255), dk = new Color32(20, 20, 22, 255);
                for (int yy = 0; yy < 64; yy++) for (int xx = 0; xx < 64; xx++) { int v = (xx - yy + 640) % 32; px[yy * 64 + xx] = v < 16 ? o : dk; }
                stripeTex.SetPixels32(px); stripeTex.Apply(false); stripeTex.wrapMode = TextureWrapMode.Repeat; stripeTex.filterMode = FilterMode.Bilinear; stripeTex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            return stripeTex;
        }
        BText blinkReset;

        // ---- defi choisi ----
        static string CL(string c) { var l = RangeGame.ConsLabel(c); return RDTranslate.En ? RDTranslate.Tr(l) : l; }   /* 1.1.18 : contrainte traduite avant la mise en majuscules / minuscules */
        static string DistM(string c) { if (c == "dist:25") return "25 M MIN"; if (c == "dist:35") return "35 M MIN"; return CL(c).ToUpperInvariant(); }
        void Go(int i, bool first = false, bool force = false)
        {
            int ns = Mathf.Clamp(i, 0, N - 1); if (!first && !force && ns == sel) return; MarkFx();
            sel = ns; if (!first) RangeGame.Snd(EFT.UI.EUISoundType.MenuDropdown); var it = items[sel]; int mode = it.Mode;
            float best, frac; bool has = RangeGame.Best(mode, out best); int lv = Lv(mode, out best, out frac); var th = RangeGame.Thresh(mode);
            if (it.Daily >= 0)   // 0.1.76 : le defi du jour a sa propre progression (rien a voir avec l'entrainement)
            {
                string dm = null; try { dm = RangeGame.DoneMedal(it.Daily); } catch { }
                lv = dm == null ? 0 : Array.IndexOf(new[] { "BRONZE", "ARGENT", "OR", "PLATINE" }, dm) + 1;
                has = RangeGame.DoneVal(it.Daily, out best);
            }
            curDaily = it.Daily;
            // conditions
            var cols = new List<KeyValuePair<string, string>>();
            string[] cons = new string[0]; if (it.Daily >= 0) { try { cons = RangeGame.Today()[it.Daily].Cons ?? new string[0]; } catch { } }
            System.Func<string, string> pick = pre => { foreach (var c in cons) if (c.StartsWith(pre)) return pre == "dist:" ? DistM(c) : CL(c).ToUpperInvariant(); return null; };
            cols.Add(new KeyValuePair<string, string>("ARME", pick("fam:") ?? "LIBRE"));
            cols.Add(new KeyValuePair<string, string>("POSITION", pick("pose:") ?? "LIBRE"));
            var fire = pick("fire:") ?? (cons.Contains("hip") ? "AU JUGÉ" : null); if (fire != null) cols.Add(new KeyValuePair<string, string>("TIR", fire));
            cols.Add(new KeyValuePair<string, string>("DISTANCE", pick("dist:") ?? Dist[mode]));
            if (cons.Contains("night")) cols.Add(new KeyValuePair<string, string>("LUMIÈRE", "NUIT"));
            cols.Add(new KeyValuePair<string, string>("MUNITIONS", AmmoM[mode]));
            Conditions(cols); desc.Set(Short[mode]); desc.Size = 15; desc.SetVerticesDirty(); Fit(desc, 1020);
            recDayNight = cons.Contains("night"); recArgs = new object[] { mode, lv, has, best };
            SetRecord(mode, lv, has, best);
            // paliers
            pFillTo = 978f * 0.75f * (Mathf.Max(0, lv - 1) / 3f);
            var tc = new[] { Bronze, Silver, Gold, Plat }; bool low = RangeGame.LowerBetter(mode);
            for (int t = 0; t < 4; t++)
            {
                bool got = t < lv;
                pOrb[t].sprite = Res.Spr(got ? "td_orb" + t + ".png" : "td_orbx.png");
                pGlow[t].color = got ? A(tc[t], 0.53f) : new Color(0, 0, 0, 0);
                pStars[t].gameObject.SetActive(got); pSheen[t].gameObject.SetActive(got);
                pName[t].color = A(tc[t], got || t == lv ? 1f : 0.5f);
                pGoal[t].Set((low ? "MAX " : "MIN ") + (RDTranslate.En && RangeGame.UnitOf(mode) == "MOA" ? RDTranslate.Tr(Fmt(mode, th[t])) : Fmt(mode, th[t]).Split(' ')[0]));   // 1.1.16 : en cm hors francais
                pRew[t].Set(got ? "OBTENU" : it.Daily >= 0 ? RangeGame.DailyReward(it.Daily, t) : "+" + Mathf.RoundToInt(new[] { 30, 60, 120, 160 }[t] * RangeGame.Diff[Mathf.Clamp(mode, 0, 6)]) + " XP"); pRew[t].Size = 15;   // 0.1.124 : entrainement = XP seulement (300 max par jour) pRew[t].SetVerticesDirty(); Fit(pRew[t], 238); pRew[t].color = got ? Res.C("#6d7076") : Txt;
                pChk[t].gameObject.SetActive(got);
                if (got) { float cx = 21 + 244.5f * (t + 0.5f), w = pRew[t].TW + 4 + 15; pRew[t].rectTransform.anchoredPosition = new Vector2(cx - 122.25f - 9.5f, pRew[t].rectTransform.anchoredPosition.y); pChk[t].rectTransform.anchoredPosition = new Vector2(cx - w / 2f + pRew[t].TW + 4, pChk[t].rectTransform.anchoredPosition.y); }
                else pRew[t].rectTransform.anchoredPosition = new Vector2(21 + 244.5f * t, pRew[t].rectTransform.anchoredPosition.y);
            }
        }
        void Update()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Input.GetKeyDown(KeyCode.Escape) && cd == 0) Close();
            if (cd == 0 && !offOn) { if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q)) Go(sel - 1); if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Go(sel + 1); if (Input.GetKeyDown(KeyCode.Return)) StartCountdown(); float wh = Input.mouseScrollDelta.y; if (Mathf.Abs(wh) > 0.01f && Time.unscaledTime >= wheelNext) { wheelNext = Time.unscaledTime + 0.12f; Go(sel + (wh > 0 ? -1 : 1)); } }
        }
        float wheelNext;   // 0.1.83 : molette
        void OnDestroy() { if (Me == this) Me = null; }
    }

    // ===== 0.1.56 : impacts du record et du dernier tir, par defi (BepInEx/config/TrainingDay_tirs.txt) =====
    internal static class TDShots
    {
        internal class Entry
        {
            public int Mode, Medal = -1, Hits, Shots, Xp; public float Val, Dur, Dist; public string Date = "", Weapon = "?", Tgt = "";
            public List<Vector2> Round = new List<Vector2>(), Back = new List<Vector2>();
            public Dictionary<string, List<Vector2>> Per = new Dictionary<string, List<Vector2>>();   // 0.1.123
            internal TDResult.Data ToData()
            {
                var d = new TDResult.Data { Mode = Mode, Medal = Medal, Hits = Hits, Shots = Shots, Xp = 0, Val = Val, Dur = Dur, Dist = Dist, Weapon = Weapon, Tgt = Tgt ?? "", Rec = false, HadOld = false, Cards = false };
                d.Round.AddRange(Round); d.Back.AddRange(Back); foreach (var kv in Per) d.Per[kv.Key] = new List<Vector2>(kv.Value); return d;
            }
        }
        static Dictionary<int, Entry> best, last, lday;   // 0.1.131 : lday = dernier tir de chaque defi du jour
        static string File { get { return System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "TrainingDay_tirs.txt"); } }
        static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
        static string Pts(List<Vector2> l) { return string.Join("/", l.Select(v => v.x.ToString("0.####", IC) + ";" + v.y.ToString("0.####", IC)).ToArray()); }
        static List<Vector2> ParsePts(string s)
        {
            var l = new List<Vector2>(); if (string.IsNullOrEmpty(s)) return l;
            foreach (var p in s.Split('/')) { var a = p.Split(';'); float x, y; if (a.Length == 2 && float.TryParse(a[0], System.Globalization.NumberStyles.Float, IC, out x) && float.TryParse(a[1], System.Globalization.NumberStyles.Float, IC, out y)) l.Add(new Vector2(x, y)); }
            return l;
        }
        static string PerStr(Dictionary<string, List<Vector2>> p) { return string.Join("~", p.Select(kv => kv.Key.Replace("=", "").Replace("~", "") + "=" + Pts(kv.Value)).ToArray()); }   // 0.1.123
        static Dictionary<string, List<Vector2>> ParsePer(string s)
        {
            var r = new Dictionary<string, List<Vector2>>(); if (string.IsNullOrEmpty(s)) return r;
            foreach (var g in s.Split('~')) { int i = g.IndexOf('='); if (i > 0) r[g.Substring(0, i)] = ParsePts(g.Substring(i + 1)); }
            return r;
        }
        static void Load()
        {
            if (best != null) return; best = new Dictionary<int, Entry>(); last = new Dictionary<int, Entry>(); lday = new Dictionary<int, Entry>();
            try
            {
                if (!System.IO.File.Exists(File)) return;
                foreach (var line in System.IO.File.ReadAllLines(File))
                {
                    var a = line.Split('|'); if (a.Length < 14 || (a[0] != "best" && a[0] != "last" && !a[0].StartsWith("lday"))) continue;
                    try
                    {
                        var e = new Entry { Mode = int.Parse(a[1], IC), Date = a[2], Val = float.Parse(a[3], IC), Medal = int.Parse(a[4], IC), Hits = int.Parse(a[5], IC), Shots = int.Parse(a[6], IC), Dur = float.Parse(a[7], IC), Dist = float.Parse(a[8], IC), Xp = int.Parse(a[9], IC), Weapon = a[10], Round = ParsePts(a[11]), Back = ParsePts(a[12]), Tgt = a.Length > 13 ? a[13] : "", Per = a.Length > 14 ? ParsePer(a[14]) : new Dictionary<string, List<Vector2>>() };
                        if (e.Mode < 0 || e.Mode > 6) continue;   // 1.1.16 : chasse de nuit comprise
                        int di; if (a[0].StartsWith("lday")) { if (int.TryParse(a[0].Substring(4), out di)) lday[di] = e; } else (a[0] == "best" ? best : last)[e.Mode] = e;
                    }
                    catch { }
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[tirs] lecture : " + e.Message); }
        }
        static string Line(string k, Entry e) { return k + "|" + e.Mode + "|" + e.Date + "|" + e.Val.ToString("0.####", IC) + "|" + e.Medal + "|" + e.Hits + "|" + e.Shots + "|" + e.Dur.ToString("0.###", IC) + "|" + e.Dist.ToString("0.##", IC) + "|" + e.Xp + "|" + (e.Weapon ?? "?").Replace("|", "/") + "|" + Pts(e.Round) + "|" + Pts(e.Back) + "|" + (e.Tgt ?? "").Replace("|", "") + "|" + PerStr(e.Per).Replace("|", "") + "|"; }
        static void Save()
        {
            try { System.IO.File.WriteAllLines(File, best.Values.Select(e => Line("best", e)).Concat(last.Values.Select(e => Line("last", e))).Concat(lday.Select(kv => Line("lday" + kv.Key, kv.Value))).ToArray()); }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[tirs] ecriture : " + e.Message); }
        }
        internal static void Remember(TDResult.Data d)
        {
            Load(); if (d == null || d.Mode < 0 || d.Mode > 6) return;   // 1.1.16 : chasse de nuit comprise
            var e = new Entry { Mode = d.Mode, Date = DateTime.Now.ToString("yyyy-MM-dd"), Val = d.Val, Medal = d.Medal, Hits = d.Hits, Shots = d.Shots, Dur = d.Dur, Dist = d.Dist, Xp = d.Xp, Weapon = d.Weapon ?? "?", Tgt = d.Tgt ?? "" };
            e.Round.AddRange(d.Round); e.Back.AddRange(d.Back); foreach (var kv in d.Per) e.Per[kv.Key] = new List<Vector2>(kv.Value);
            last[d.Mode] = e;
            if (d.Day >= 0) lday[d.Day] = e;
            Entry b; bool lo = RangeGame.LowerBetter(d.Mode);
            float cur; bool isRec = RangeGame.Best(d.Mode, out cur) && Mathf.Abs(cur - e.Val) < 0.006f;   // 0.1.75 : seulement si ce tir est le record actuel
            if (e.Weapon != "?" && isRec && (!best.TryGetValue(d.Mode, out b) || (lo ? e.Val <= b.Val : e.Val >= b.Val))) best[d.Mode] = e;
            Save();
            PostersPlugin.Log.LogInfo("[tirs] " + RangeGame.Names[d.Mode].ToLowerInvariant() + " : " + d.Round.Count + " ronde(s), " + d.Back.Count + " du fond" + (string.IsNullOrEmpty(d.Tgt) ? "" : " (carton " + d.Tgt + ")") + (d.Per.Count > 1 ? " (" + d.Per.Count + " cartons : " + string.Join(", ", d.Per.Select(kv => kv.Key + " x" + kv.Value.Count).ToArray()) + ")" : "") + (best.ContainsKey(d.Mode) && best[d.Mode] == e ? ", record garde" : ""));
        }
        internal static void Wipe() { Load(); best.Clear(); last.Clear(); lday.Clear(); Save(); }   // 0.1.112 : records et derniers tirs remis a zero (nouveaux cartons)
        internal static Entry Best(int m) { Load(); Entry e; return best.TryGetValue(m, out e) ? e : null; }
        internal static Entry LastDay(int i) { Load(); Entry e; return lday.TryGetValue(i, out e) && e.Date == DateTime.Now.ToString("yyyy-MM-dd") ? e : null; }   // 0.1.131
        internal static Entry Last(int m) { Load(); Entry e; return last.TryGetValue(m, out e) ? e : null; }
        internal static string Day(string date)
        {
            DateTime d; if (!DateTime.TryParseExact(date, "yyyy-MM-dd", IC, System.Globalization.DateTimeStyles.None, out d)) return "";
            int n = (DateTime.Now.Date - d.Date).Days; return n <= 0 ? "Aujourd’hui" : n == 1 ? "Hier" : d.ToString("dd/MM");
        }
    }
}
