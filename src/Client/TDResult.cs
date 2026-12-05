using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // ===== Fenetre de resultat du tir (maquette « Result » du canevas) =====
    public class TDResult : MonoBehaviour
    {
        internal static TDResult Me;
        internal class Data
        {
            public int Mode, Medal = -1, Hits, Shots, Xp; public float Val, Old, Dur, Dist; public bool Rec, HadOld, Cards; public string Weapon = "?", Tgt = "";   // 0.1.106 : carton du fond touche
            public List<Vector2> Pts = new List<Vector2>(), Round = new List<Vector2>(), Back = new List<Vector2>();
            public Dictionary<string, List<Vector2>> Per = new Dictionary<string, List<Vector2>>();
            public int Day = -1;   // 0.1.131 : index du defi du jour (-1 = entrainement)   // 0.1.123 : impacts de chaque carton du fond
        }
        static readonly string[][] Quotes =
        {
            new[] { "Même un Scav bourré aurait fait mieux.", "La cible est intacte. Elle te remercie.", "Tu tirais sur quoi exactement ?", "Prapor a vu ça. Il rigole encore.", "Respire. Vise. Recommence.", "Ce n'est pas l'arme, c'est toi.", "Les balles coûtent cher, tu sais.", "Jaeger dit que c'est pas grave. Il ment.", "T'as tiré les yeux fermés ?" },
            new[] { "C'est un début. Un tout petit début.", "Tu touches la cible. Bravo, le minimum est fait.", "Un Scav aurait peut-être eu peur. Peut-être.", "Pas mal pour une recrue.", "Ça s'éparpille, mais ça touche.", "Ta main tremble encore un peu.", "Prapor hausse les épaules. C'est déjà ça." },
            new[] { "Là, ça commence à ressembler à quelque chose.", "Les Scavs commencent à se méfier.", "Propre. Pas parfait, mais propre.", "Tu tiens ton arme comme un vrai PMC.", "Mechanic t'a vu tirer. Il prend des notes.", "Le groupement se resserre. Continue.", "On sent la discipline." },
            new[] { "Là, on parle. Tagilla lui-même aurait posé son marteau pour applaudir.", "Chaque balle à sa place.", "Reshala vient de doubler sa garde.", "Prapor veut te recruter.", "Ça, c'est du tir de professionnel.", "Killa a enlevé son casque pour mieux voir.", "Tu ne tires plus, tu signes." },
            new[] { "Zryachiy vient de quitter son poste. Par jalousie.", "La cible a demandé l'asile à Lighthouse.", "Même les Goons prennent des notes.", "Les Rogues parlent de toi à voix basse.", "Il n'y a plus de trou, il n'y a qu'un trou.", "Légende de Tarkov. Point.", "Glukhar vient d'ajouter ta photo au mur.", "Tu ne vises plus. Tu décides." },
        };
        static readonly string[] RecQ = { "Nouveau record. Ton ancien toi a pris une leçon.", "Le précédent record vient de mourir. RIP.", "Tu viens de te battre toi-même.", "Record pulvérisé. Il ne reviendra pas." };

        // 0.1.112 : le carton touche a la place de la cible papier
        Vector4 cart; float cartK; Vector2 cartO;
        void BackImg(RectTransform tg)
        {
            cartK = 0f;
            if (d != null && !string.IsNullOrEmpty(d.Tgt) && StandTargets.D.TryGetValue(d.Tgt, out cart))
            {
                float W = tg.sizeDelta.x, H = tg.sizeDelta.y; cartK = Mathf.Min(W / cart.x, H / cart.y); float w = cart.x * cartK, h = cart.y * cartK; cartO = new Vector2((W - w) / 2f, (H - h) / 2f);
                U.Img("carton", tg, cartO.x, cartO.y, w, h, TD.SprMip("tgt_" + d.Tgt + ".png"), Color.white);
                PostersPlugin.Log.LogInfo("[fenetre] resultat : carton " + d.Tgt);
            }
            else U.Fill("papier", tg, Res.Spr("target.png"), Color.white);
        }
        /* 0.1.147 : position d'un impact sur un carton (meme calcul que l'affichage anime) */
        Vector2 HolePos(RectTransform tg, Vector2 pt)
        {
            float W = tg.sizeDelta.x, H = tg.sizeDelta.y, hs = H / 2f;
            var p = new Vector2(W / 2f + pt.x * hs, H * 0.57f - pt.y * hs);
            if (cartK > 0f) { float u = cart.y / 230f / StandTargets.Scale; p = new Vector2(cartO.x + (cart.z + pt.x * 115f * u) * cartK, cartO.y + (cart.w - pt.y * 115f * u) * cartK); }
            return p;
        }
        internal static void Show(Data d)
        {
            try
            {
                if (Me != null) Destroy(Me.gameObject);
                RangeDayUI.PatchInput();
            U.ReleaseTrigger();
                var go = new GameObject("TrainingDay_Resultat"); DontDestroyOnLoad(go); Me = go.AddComponent<TDResult>(); Me.d = d; Me.Build(); PostersPlugin.Log.LogInfo("[fenetre] resultat ouverte (" + RangeGame.Names[d.Mode] + ")");
            }
            catch (Exception e) { PostersPlugin.Log.LogError("[resultat] " + e); if (Me != null) Me.Close(false); }
        }
        Data d; Anim an; CursorLockMode oldLock; bool oldVis;
        static string Fmt(int m, float v) { return m == 3 || m == 5 ? v.ToString("0") : m == 2 ? v.ToString("0.00").Replace('.', ',') : v.ToString("0.0").Replace('.', ','); }

        void Build()
        {
            oldLock = Cursor.lockState; oldVis = Cursor.visible;
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 30001;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1350, 800); sc.matchWidthOrHeight = 1f;
            var grc = gameObject.AddComponent<GraphicRaycaster>(); gameObject.AddComponent<Pointer>().Gr = grc; an = gameObject.AddComponent<Anim>();
            U.Fill("ecran", transform, null, new Color(0, 0, 0, 0.55f));
            // 0.1.137 : cadre Fony, le contenu tient dans l'ecran du cadre
            var fr = U.Box("cadre fony", transform, 0, 0, 1448, 1086); fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f); fr.pivot = new Vector2(0.5f, 0.5f); fr.anchoredPosition = Vector2.zero; fr.localScale = Vector3.one * 0.5f;   // 0.1.142 : cadre encore plus petit
            var fri = fr.gameObject.AddComponent<Image>(); fri.sprite = Res.Spr("fony_resultats.png"); fri.raycastTarget = false;
            float wk = Mathf.Min(1260f / 1280f, 714f / 760f);
            var win = U.Box("fenetre", fr, 94 + (1260 - 1280 * wk) / 2f, 236, 1280, 760); win.localScale = Vector3.one * wk;
            win.gameObject.AddComponent<RectMask2D>();
            // 0.1.145 : croix comme la fenetre de base (trait d'au moins 1 pixel, survol orange)
            float bwr = Mathf.Max(1f, 1f / (fr.localScale.x * wk * Mathf.Max(0.1f, Screen.height / 800f)));
            var x = U.Img("fermer", win, 1196, 30, 44, 44, null, new Color(0.027f, 0.027f, 0.031f, 0.6f)); U.Border(x.transform, 44, 44, bwr, Res.C("#3a3c40"));
            var xi = U.Img("x", x.transform, 15, 15, 14, 14, Res.Spr("close.png"), Res.C("#b9bcc1"));
            var xbi = U.Img("bouton", x.transform, -4, -4, 52, 52, TD.SprMip("btn_x.png"), Color.white); x.color = new Color(0, 0, 0, 0); xi.gameObject.SetActive(false); foreach (Transform c in x.transform) if (c.name.Length == 2 && c.name[0] == 'b') c.gameObject.SetActive(false);   /* 0.1.151 : bouton metal, croix en relief */
            {
                var xb = new List<Image>(); foreach (Transform c in x.transform) if (c.name.Length == 2 && c.name[0] == 'b') xb.Add(c.GetComponent<Image>());
                Color org = Res.C("#f0a040"), bg0 = x.color, bg1 = new Color(org.r, org.g, org.b, 0.18f), br0 = Res.C("#3a3c40"), xc0 = Res.C("#b9bcc1");
                float xo = 0f; bool xov = false; var xh = U.Click(x.rectTransform, () => Close(true, true)); xh.Enter = () => { xov = true; xbi.sprite = TD.SprMip("btn_x_on.png"); }; xh.Exit = () => { xov = false; xbi.sprite = TD.SprMip("btn_x.png"); };
            }

            // ---- la cible papier avec les impacts ----
            var pan = U.Img("panneau", win, 142, 70, 336, 520, Res.Spr("cbg.png"), Color.white); TD.Rise(pan.rectTransform, 0.1f, an);
            U.Fill("cadre", pan.transform, Res.Spr("cframe.png"), TD.Grey);
            pan.gameObject.SetActive(false);   // 0.1.49 : plus de cadre autour de la cible
            // les cibles touchees : ronde, du fond, ou les deux cote a cote ; chaque impact a sa vraie position
            bool hasR = d.Round.Count > 0, hasB = d.Back.Count > 0; if (!hasR && !hasB) { if (d.Mode == 5) hasR = true; else hasB = true; }
            var groups = new List<KeyValuePair<RectTransform, KeyValuePair<bool, List<Vector2>>>>();
            if (hasR && hasB)
            {
                /* 0.1.207 : ronde + fond -> onglets (RONDE, puis les cartons du fond), comme Tir rapide */
                var tg = U.Box("cible", win, 100, 70, 420, 650); TD.Rise(tg, 0.1f, an);
                var tLab = new List<string>(); var isR = new List<bool>(); var tid = new List<string>(); var tpts = new List<List<Vector2>>();
                tLab.Add("RONDE · " + d.Round.Count); isR.Add(true); tid.Add(""); tpts.Add(d.Round);
                if (d.Per != null && d.Per.Count > 0) { int c = 0; foreach (var kv in d.Per) { c++; tLab.Add((d.Per.Count > 1 ? "CIBLE " + c : "DU FOND") + " · " + kv.Value.Count); isR.Add(false); tid.Add(kv.Key); tpts.Add(kv.Value); } }
                else { tLab.Add("DU FOND · " + d.Back.Count); isR.Add(false); tid.Add(d.Tgt); tpts.Add(d.Back); }
                float tw = (440f - 8f * (tLab.Count - 1)) / tLab.Count; var tabBg = new List<Image>(); var tabTx = new List<BText>(); var tabBd = new List<List<Image>>();
                float bw = Mathf.Max(1f, 1f / (fr.localScale.x * wk * Mathf.Max(0.1f, Screen.height / 800f)));
                Action<int> paint = sel => { for (int j = 0; j < tLab.Count; j++) { bool on = j == sel; tabBg[j].color = on ? Res.C("#2a2618") : Res.C("#131417"); tabTx[j].color = on ? TD.Gold : Res.C("#8a8d92"); foreach (var bb in tabBd[j]) bb.color = on ? TD.Gold : Res.C("#3a3c40"); } };
                /* dessine un onglet sans animation (apres un clic) */
                Action<int> show = k =>
                {
                    for (int c = tg.childCount - 1; c >= 0; c--) Destroy(tg.GetChild(c).gameObject);
                    if (isR[k])
                    {
                        var sqb = U.Box("ronde", tg, 0, 115, 420, 420); U.Fill("papier", sqb, Res.Spr("target_sq.png"), Color.white); float hole = Mathf.Max(12f, 420f * 0.07f);
                        foreach (var pt in tpts[k]) { var h = U.BoxC("impact", sqb, 210f + pt.x * 210f, 210f - pt.y * 210f, hole, hole); var im = h.gameObject.AddComponent<Image>(); im.sprite = Res.Spr("hole.png"); im.raycastTarget = false; }
                    }
                    else
                    {
                        d.Tgt = tid[k]; BackImg(tg); float hole = Mathf.Max(12f, 420f * 0.07f);
                        foreach (var pt in tpts[k]) { var hp = HolePos(tg, pt); var h = U.BoxC("impact", tg, hp.x, hp.y, hole, hole); var im = h.gameObject.AddComponent<Image>(); im.sprite = Res.Spr("hole.png"); im.raycastTarget = false; }
                    }
                };
                for (int i = 0; i < tLab.Count; i++)
                {
                    int k = i; var tb = U.Box("onglet", win, 90 + i * (tw + 8), 22, tw, 34); TD.Rise(tb, 0.1f, an);
                    tabBg.Add(U.Img("fond", tb, 0, 0, tw, 34, null, Color.white)); U.Border(tb, tw, 34, bw, Color.white);
                    var bl = new List<Image>(); foreach (Transform c in tb) if (c.name.Length == 2 && c.name[0] == 'b') bl.Add(c.GetComponent<Image>()); tabBd.Add(bl);
                    tabTx.Add(U.Txt("t", tb, 0, 10, tw, 16, "rajb", 15, 2, Color.white, tLab[i], 1));
                    U.Click(tb, () => { paint(k); show(k); PostersPlugin.Log.LogInfo("[fenetre] resultat : onglet " + (k + 1) + " / " + tLab.Count + " (" + tLab[k] + ")"); });
                }
                paint(0);
                /* premier onglet (la ronde) avec l'animation des impacts */
                var r0 = U.Box("ronde", tg, 0, 115, 420, 420); U.Fill("papier", r0, Res.Spr("target_sq.png"), Color.white);
                groups.Add(new KeyValuePair<RectTransform, KeyValuePair<bool, List<Vector2>>>(r0, new KeyValuePair<bool, List<Vector2>>(true, d.Round)));
                PostersPlugin.Log.LogInfo("[fenetre] resultat : ronde + fond, " + tLab.Count + " onglets");
            }
            else
            {
                bool sq = hasR; bool multi = !sq && d.Per != null && d.Per.Count > 1;
                var tg = sq ? U.Box("cible", win, 82, 110, 460, 460) : multi ? U.Box("cible", win, 100, 70, 420, 650) : U.Box("cible", win, 90, 20, 440, 700); TD.Rise(tg, 0.1f, an);   /* 0.1.146 : cible plus grande */
                var bpts = d.Back;
                if (multi)
                {
                    /* 0.1.147 : plusieurs cartons touches -> un onglet par carton, comme la fenetre principale */
                    var ids = d.Per.Keys.ToList(); d.Tgt = ids[0]; bpts = d.Per[ids[0]];
                    float tw = (440f - 8f * (ids.Count - 1)) / ids.Count; var tabBg = new List<Image>(); var tabTx = new List<BText>(); var tabBd = new List<List<Image>>();
                    float bw = Mathf.Max(1f, 1f / (fr.localScale.x * wk * Mathf.Max(0.1f, Screen.height / 800f)));
                    Action<int> paint = sel => { for (int j = 0; j < ids.Count; j++) { bool on = j == sel; tabBg[j].color = on ? Res.C("#2a2618") : Res.C("#131417"); tabTx[j].color = on ? TD.Gold : Res.C("#8a8d92"); foreach (var b in tabBd[j]) b.color = on ? TD.Gold : Res.C("#3a3c40"); } };
                    for (int i = 0; i < ids.Count; i++)
                    {
                        int k = i; var tb = U.Box("onglet", win, 90 + i * (tw + 8), 22, tw, 34); TD.Rise(tb, 0.1f, an);
                        tabBg.Add(U.Img("fond", tb, 0, 0, tw, 34, null, Color.white)); U.Border(tb, tw, 34, bw, Color.white);
                        var bl = new List<Image>(); foreach (Transform c in tb) if (c.name.Length == 2 && c.name[0] == 'b') bl.Add(c.GetComponent<Image>()); tabBd.Add(bl);
                        tabTx.Add(U.Txt("t", tb, 0, 10, tw, 16, "rajb", 15, 2, Color.white, "CIBLE " + (i + 1) + " · " + d.Per[ids[i]].Count, 1));
                        U.Click(tb, () =>
                        {
                            paint(k); for (int c = tg.childCount - 1; c >= 0; c--) Destroy(tg.GetChild(c).gameObject);
                            d.Tgt = ids[k]; BackImg(tg); float W = tg.sizeDelta.x, hole = Mathf.Max(12f, W * 0.07f);
                            foreach (var pt in d.Per[ids[k]]) { var hp = HolePos(tg, pt); var h = U.BoxC("impact", tg, hp.x, hp.y, hole, hole); var im = h.gameObject.AddComponent<Image>(); im.sprite = Res.Spr("hole.png"); im.raycastTarget = false; }
                            PostersPlugin.Log.LogInfo("[fenetre] resultat : onglet " + (k + 1) + " / " + ids.Count + " (" + ids[k] + ", " + d.Per[ids[k]].Count + " impact(s))");
                        });
                    }
                    paint(0); PostersPlugin.Log.LogInfo("[fenetre] resultat : " + ids.Count + " cartons, onglets");
                }
                if (sq) U.Fill("papier", tg, Res.Spr("target_sq.png"), Color.white); else BackImg(tg);
                groups.Add(new KeyValuePair<RectTransform, KeyValuePair<bool, List<Vector2>>>(tg, new KeyValuePair<bool, List<Vector2>>(sq, sq ? d.Round : bpts)));
            }
            float delay = 0.5f; int n = 0;
            foreach (var g in groups)
            {
                var tg = g.Key; bool sq = g.Value.Key; var pts = g.Value.Value; float W = tg.sizeDelta.x, H = tg.sizeDelta.y, hs = sq ? W / 2f : H / 2f; Vector2 sum = Vector2.zero;
                float hole = Mathf.Max(12f, W * 0.07f);
                for (int i = 0; i < pts.Count; i++)
                {
                    var p = new Vector2(W / 2f + pts[i].x * hs, H / (sq ? 2f : 1f / 0.57f) - pts[i].y * hs);
                    if (!sq && cartK > 0f) { float u = cart.y / 230f / StandTargets.Scale; p = new Vector2(cartO.x + (cart.z + pts[i].x * 115f * u) * cartK, cartO.y + (cart.w - pts[i].y * 115f * u) * cartK); }   // 0.1.112 : impacts places sur le carton   // 0.1.50 : centre de la grande cible a 57 % de la hauteur sum += p;
                    var h = U.BoxC("impact", tg, p.x, p.y, hole, hole); var im = h.gameObject.AddComponent<Image>(); im.sprite = Res.Spr("hole.png"); im.raycastTarget = false; im.color = new Color(1, 1, 1, 0);
                    float dl = delay + n * 0.15f; n++; bool snd = false;
                    an.Each.Add(t => { float k = (t - dl) / 0.35f; if (k < 0) return; if (!snd) { snd = true; RangeGame.Snd(EFT.UI.EUISoundType.MenuCheckBox); } k = Mathf.Clamp01(k); float s = k < 0.6f ? Mathf.Lerp(2.6f, 0.85f, k / 0.6f) : Mathf.Lerp(0.85f, 1f, (k - 0.6f) / 0.4f); h.localScale = Vector3.one * s; im.color = new Color(1, 1, 1, Mathf.Clamp01(k / 0.6f)); });
                }
            }
            float tHits = delay + n * 0.15f;

            // ---- colonne de droite ----
            float X = 600; float tc = Mathf.Max(2.1f, tHits);
            var title = U.Txt("defi", win, X, 120, 620, 32, "rajs", 28, 5, TD.Green, RangeGame.Names[d.Mode], 0); TD.Rise(title.rectTransform, 0.2f, an);
            an.Each.Add(t => { float p = Mathf.Repeat(t - 2f, 4f) / 4f; float a = t < 2f ? 1f : p > 0.93f && p < 0.94f ? 0.35f : p > 0.96f && p < 0.97f ? 0.6f : 1f; var c = title.color; title.color = new Color(c.r, c.g, c.b, Mathf.Min(c.a, 1f) > 0 ? a : 0); });
            // gros score qui se resserre
            string sv = Fmt(d.Mode, d.Val); string unit = RangeGame.UnitOf(d.Mode).ToUpperInvariant();
            if (RDTranslate.En && unit == "MOA") { var cvm = RDTranslate.Tr(sv + " MOA"); int sp = cvm.LastIndexOf(' '); if (sp > 0) { sv = cvm.Substring(0, sp); unit = cvm.Substring(sp + 1).ToUpperInvariant(); } }   // 1.1.16 : en langue etrangere, la valeur est convertie en cm comme partout (avant : le chiffre MOA restait avec l unite cm)
            var big = U.Txt("score", win, X, 168, 520, 100, "rajb", 118, 2, Color.white, sv, 0);
            var un = U.Txt("unite", win, X + big.Width + 14, 210, 200, 40, "rajs", 34, 4, Res.C("#b9bcc1"), unit, 0);
            an.Each.Add(t => { float k = U.Ease((t - tc) / 0.9f); big.Ls = Mathf.Lerp(26, 2, k); big.color = new Color(1, 1, 1, k); big.SetVerticesDirty(); un.rectTransform.anchoredPosition = new Vector2(X + big.Width + 14, -210); un.color = new Color(0.725f, 0.737f, 0.757f, k); });
            // record
            string rt = d.Rec ? (d.HadOld ? "★ NOUVEAU RECORD · ANCIEN " + Fmt(d.Mode, d.Old) + " " + unit : "★ PREMIER RECORD") : (d.HadOld ? "RECORD : " + Fmt(d.Mode, d.Old) + " " + unit : "");
            var rec = U.Txt("record", win, X, 282, 620, 18, "rajs", 15, 3, d.Rec ? TD.Gold : TD.Grey, rt, 0); Fade(rec.rectTransform, tc + 0.5f);
            // barre d'infos
            var bar = U.Box("infos", win, X, 316, 10, 58); var bi = bar.gameObject.AddComponent<Image>(); bi.sprite = Res.Grad(true, new Color(0.086f, 0.086f, 0.094f, 0.85f), new Color(0.031f, 0.031f, 0.035f, 0.85f)); bi.raycastTarget = false;
            string[] lab = { d.Mode == 2 || d.Mode == 5 || d.Mode == 6 || d.Mode == 3 ? "BALLES" : "TOUCHÉS", "TEMPS", "ARME" };
            string[] val = { d.Mode == 2 || d.Mode == 5 || d.Mode == 6 || d.Mode == 3 ? d.Shots.ToString() : d.Hits + " / " + d.Shots, d.Dur.ToString("0.0").Replace('.', ',') + " S", d.Weapon.ToUpperInvariant() + (d.Dist > 0.5f ? " · " + d.Dist.ToString("0") + " M" : "") };
            float bx = 0;
            for (int i = 0; i < 3; i++)
            {
                var f = BFont.Get("rajb"); float w = Mathf.Max(BFont.Get("rajs").Width(lab[i], 10, 4), f.Width(val[i], 22, 2)) + 56;
                U.Txt("l", bar, bx, 12, w, 12, "rajs", 10, 4, TD.Grey, lab[i], 1); U.Txt("v", bar, bx, 27, w, 22, "rajb", 22, 2, Color.white, val[i], 1);
                bx += w; if (i < 2) U.Img("sep", bar, bx, 0, 1, 58, null, Res.C("#2c2d30"));
            }
            bar.sizeDelta = new Vector2(bx, 58); U.Img("liseré", bar, 12, 0, bx - 24, 1, null, new Color(0.9f, 0.91f, 0.92f, 0.25f)); TD.Rise(bar, tc + 0.7f, an);
            // piste des medailles
            var tr = U.Box("medailles", win, X, 400, 560, 84); TD.Rise(tr, tc + 0.9f, an);
            U.Img("rail", tr, 24, 22, 512, 4, null, Res.C("#1c1d20"));
            var fill = U.Img("rempli", tr, 24, 22, 0, 4, Res.Grad(false, Res.C("#6d4a24"), Res.C("#b58a62"), Res.C("#c9ccd0"), Res.C("#e2c27a")), Color.white);
            float target = d.Medal < 0 ? 0f : d.Medal / 3f; if (d.Medal >= 0 && d.Medal < 3) target = Mathf.Min(1f, target + 0.3f / 3f);
            float tf = tc + 1.0f; an.Each.Add(t => fill.rectTransform.sizeDelta = new Vector2(512 * target * U.Ease((t - tf) / 1.2f), 4));
            var cols = new[] { TD.Bronze, TD.Silver, TD.Gold, TD.Plat }; string[] tn = { "BRONZE", "ARGENT", "OR", "PLATINE" };
            for (int i = 0; i < 4; i++)
            {
                float cx = 24 + 512 * i / 3f; bool got = i <= d.Medal, last = i == d.Medal; float op = i <= d.Medal + 1 ? 1f : 0.4f; var c = cols[i];
                var ob = TD.Orb(tr, cx, 23, i, 0f, an); TD.SetOrb(ob, got, op, last); var ring = ob.Rt;
                ob.Glass.sprite = Res.Spr(got ? "td_orb" + i + ".png" : "td_orbx.png"); if (got) U.Img("etoiles", ring, 0, 0, 56, 56, TD.SprMip("td_stars" + (i + 1) + ".png"), Res.C("#0a0a0b"));
                const float OK = 1.4f; ring.localScale = Vector3.one * OK; ob.Glow.rectTransform.localScale = Vector3.one * OK;   // 0.1.144 : orbes plus grosses   // 0.1.139 : memes boules et etoiles que le panneau Defis
                U.Txt("nom", tr, cx - 60, 68, 120, 18, "rajb", 16, 2, new Color(c.r, c.g, c.b, Mathf.Max(op, 0.75f)), tn[i], 1);   /* 0.1.149 : noms plus gros et plus lisibles */
                if (last) { float ta = tc + 2.1f; bool snd = false; ring.localScale = Vector3.zero; an.Each.Add(t => { float k = (t - ta) / 0.6f; if (k < 0) return; if (!snd) { snd = true; RangeGame.Snd(EFT.UI.EUISoundType.QuestCompleted); } k = Mathf.Clamp01(k); ring.localScale = Vector3.one * OK * (k < 0.7f ? Mathf.Lerp(2f, 0.9f, k / 0.7f) : Mathf.Lerp(0.9f, 1f, (k - 0.7f) / 0.3f)); }); }
            }
            // phrase
            var pool = d.Rec && d.HadOld && UnityEngine.Random.value < 0.35f ? RecQ : Quotes[Mathf.Clamp(d.Medal + 1, 0, 4)];
            var q = U.Txt("phrase", win, X, 498, 660, 26, "rajs", 22, 0, Txt, "« " + pool[UnityEngine.Random.Range(0, pool.Length)] + " »", 0); Fade(q.rectTransform, tc + 1.3f);
            if (d.Xp > 0) { var xp = U.Txt("xp", win, X, 532, 300, 16, "rajb", 14, 2, TD.Green, "+" + d.Xp + " XP", 0); Fade(xp.rectTransform, tc + 1.4f); }
            // boutons terminal
            float by = 556; float bxx = X;
            if (d.Cards) { var b1 = Term(win, bxx, by, "> TIRER UNE CARTE", TD.Green, true, () => Close(true)); bxx += b1 + 40; }
            Term(win, bxx, by, "> REJOUER", TD.Grey, false, () => { int m = d.Mode, dy = d.Day; Close(true); if (!RangeDayUI.IsOpen) { if (dy >= 0) RangeGame.StartDaily(dy); else RangeGame.StartFree(m); } PostersPlugin.Log.LogInfo("[fenetre] rejouer : " + (dy >= 0 ? "defi du jour " + dy : "entrainement")); });   /* 0.1.152 : rejoue le defi du jour */
            an.Each.Add(t => { });
        }
        static readonly Color Txt = Res.C("#e6e8eb");
        void Fade(RectTransform r, float delay) { TD.Rise(r, delay, an); }
        float Term(Transform p, float x, float y, string text, Color c, bool cursor, Action click)
        {
            var f = BFont.Get("mono"); float w = f.Width(text, 22, 4) + (cursor ? f.Width("_", 22, 0) + 4 : 0) + 12;
            var b = U.Box("bouton", p, x, y, w, 44); var bg = b.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0);
            var gh = U.Halo(b, w / 2, 22, w + 60, 70, new Color(0.47f, 0.9f, 0.59f, 0f));
            var t = U.Txt("t", b, 6, 10, w, 24, "mono", 22, 4, c, cursor ? text + "_" : text, 0);
            if (cursor) an.Each.Add(tt => t.Set(Mathf.Repeat(tt, 1f) < 0.5f ? text + "_" : text + "\u00a0"));
            var h = U.Click(b, click); h.Enter = () => gh.color = new Color(0.47f, 0.9f, 0.59f, 0.18f); h.Exit = () => gh.color = new Color(0.47f, 0.9f, 0.59f, 0f);
            TD.Rise(b, 3.4f, an);
            return w;
        }
        internal void Close(bool cards, bool back = false)
        {
            U.ReleaseTrigger(); RangeDayUI.HoldKeys(); PostersPlugin.Log.LogInfo("[fenetre] resultat fermee"); if (Me == this) Me = null; Cursor.lockState = oldLock; Cursor.visible = oldVis; Destroy(gameObject);
            if (cards) { try { RangeDayUI.delaying = false; RangeDayUI.OpenNextCards(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[resultat] cartes : " + e.Message); } }
            // 0.1.165 : en fermant le resultat, on revient sur la fenetre des defis (plus besoin de revisser la machine)
            if (back) { try { if (RangeDayUI.Pending == 0 && !RangeDayUI.IsOpen) { RangeDayUI.Show(); PostersPlugin.Log.LogInfo("[fenetre] retour a la fenetre des defis"); } } catch (Exception e) { PostersPlugin.Log.LogWarning("[resultat] retour : " + e.Message); } }
        }
        void Update()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Close(true, true);
        }
        void OnDestroy() { if (Me == this) Me = null; }
    }
}
