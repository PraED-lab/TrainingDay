using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // ===== 0.1.200 : fenetre « Serie de 7 jours » dans le cadre Fony (prototype valide) =====
    // coordonnees en pixels du cadre fony_cartes.png (1448 x 1086, ecran noir x90..1358, y179..955)
    public class TDSerie : MonoBehaviour
    {
        internal static TDSerie Me;
        internal static readonly int[] DayXp = { 50, 75, 100, 125, 150, 200 };
        static readonly Color Orange = Res.C("#f0a040"), Cream = Res.C("#f3d9b0"), Green = Res.C("#9fe3b0"), Grey = Res.C("#787a7e"), Dim = Res.C("#3c3e40");

        internal static void Show()
        {
            try
            {
                if (Me != null) Destroy(Me.gameObject);
                RangeDayUI.PatchInput(); U.ReleaseTrigger();
                var go = new GameObject("TrainingDay_Serie"); DontDestroyOnLoad(go); Me = go.AddComponent<TDSerie>(); Me.Build();
                PostersPlugin.Log.LogInfo("[fenetre] serie ouverte (jour " + Me.day + (Me.ready ? ", coffre pret" : "") + ")");
            }
            catch (Exception e) { PostersPlugin.Log.LogError("[serie] " + e); if (Me != null) Me.Close(false); }
        }

        const int NF = 21;
        bool ready, opening; int day; Anim an; CursorLockMode oldLock; bool oldVis;
        Image crate, glow; RectTransform btn; BText status; Texture2D[] fr; readonly Dictionary<int, Sprite> spr = new Dictionary<int, Sprite>();

        Sprite Frame(int i)
        {
            Sprite s; if (spr.TryGetValue(i, out s)) return s;
            var t = fr[i]; s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f)); spr[i] = s; return s;
        }
        static BText TxtC(Transform p, float cx, float y, float h, string font, float size, float ls, Color c, string text) { return U.Txt("t", p, cx - 300, y, 600, h, font, size, ls, c, text, 1); }

        void Build()
        {
            oldLock = Cursor.lockState; oldVis = Cursor.visible;
            { int s = RangeGame.Streak(); day = s == 0 ? 0 : ((s - 1) % 7) + 1; }
            ready = RangeGame.CrateReady(); bool claimed = day >= 7 && !ready;   /* 0.1.203 : coffre deja ouvert cette semaine */
            /* coffre-fort de PraED-lab (rendu photo-realiste, 21 images) */
            fr = new Texture2D[NF]; for (int i = 0; i < NF; i++) fr[i] = Res.Tex("cf" + i.ToString("00") + ".png");

            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 30001;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1350, 800); sc.matchWidthOrHeight = 1f;
            var grc = gameObject.AddComponent<GraphicRaycaster>(); gameObject.AddComponent<Pointer>().Gr = grc; an = gameObject.AddComponent<Anim>();
            U.Fill("ecran", transform, null, new Color(0, 0, 0, 0.55f));
            var f = U.Box("cadre fony", transform, 0, 0, 1448, 1086); f.anchorMin = f.anchorMax = new Vector2(0.5f, 0.5f); f.pivot = new Vector2(0.5f, 0.5f); f.anchoredPosition = Vector2.zero; f.localScale = Vector3.one * 0.5f;
            var fi = f.gameObject.AddComponent<Image>(); fi.sprite = Res.Spr("fony_cartes.png"); fi.raycastTarget = false; frT = f;

            // croix (meme bouton que la fenetre des resultats)
            var x = U.Img("fermer", f, 1268, 205, 44, 44, null, new Color(0, 0, 0, 0));
            var xbi = U.Img("bouton", x.transform, -4, -4, 52, 52, TD.SprMip("btn_x.png"), Color.white);
            var xh = U.Click(x.rectTransform, () => Close(true)); xh.Enter = () => xbi.sprite = TD.SprMip("btn_x_on.png"); xh.Exit = () => xbi.sprite = TD.SprMip("btn_x.png");

            // ---- gauche : le coffre-fort ----
            float cx = 420, cy = 520;
            glow = U.Halo(f, cx, cy + 10, 560, 460, ready ? new Color(Orange.r, Orange.g, Orange.b, 0.55f) : new Color(0.35f, 0.35f, 0.37f, 0.25f));
            var shd = U.Img("ombre", f, cx - 190, cy + 125, 380, 70, Res.Glow, new Color(0, 0, 0, 0.85f));   /* ombre portee au sol */
            crate = U.Img("coffre", f, cx - 220, cy - 250, 440, 440, fr != null && fr.Length > 0 ? Frame(0) : null, ready ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f));
            TxtC(f, cx, 712, 26, "rajb", 22, 4, Orange, "COFFRE-FORT");
            status = TxtC(f, cx, 745, 26, "rajs", 22, 1, ready ? Cream : Grey, ready ? "" : "Encore " + (7 - day) + " jour" + (7 - day > 1 ? "s" : ""));
            btn = U.Box("bouton", f, cx - 140, 790, 280, 56);
            if (ready)
            {
                /* 0.1.202 : plus de bouton OUVRIR : on clique sur le coffre */
                btn.gameObject.SetActive(false);
                crate.raycastTarget = true; U.Click(crate.rectTransform, Open);
                /* 0.1.204 : un coffre ne tremble pas : juste un reflet de lumiere qui passe sur le metal toutes les 4 s */
                var gl = U.Img("reflet", crate.rectTransform, 0, 0, 90, 440, Res.Grad(false, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.16f), new Color(1, 1, 1, 0)), Color.white); gl.rectTransform.localEulerAngles = new Vector3(0, 0, -18);
                var glm = crate.gameObject.AddComponent<Mask>(); glm.showMaskGraphic = true;
                an.Each.Add(t => { if (opening) { gl.enabled = false; return; } float k = Mathf.Repeat(t, 4f) / 1.1f; gl.enabled = k <= 1f; gl.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-120, 480, k), 0); });
                an.Each.Add(t => { if (!opening) glow.color = new Color(Orange.r, Orange.g, Orange.b, Mathf.Lerp(0.4f, 0.65f, 0.5f - 0.5f * Mathf.Cos(t * 2.4f))); });
            }
            else { U.Border(btn, 280, 56, 2, Dim); U.Txt("t", btn, 0, 14, 280, 30, "rajb", 28, 6, Grey, "JOUR 7", 1); }

            if (claimed && fr != null && fr.Length > 0) { crate.sprite = Frame(fr.Length - 1); crate.color = Color.white; glow.color = new Color(Orange.r, Orange.g, Orange.b, 0.55f); status.gameObject.SetActive(false); btn.gameObject.SetActive(false); }
            U.Img("separation", f, 719, 250, 2, 650, null, Res.C("#282a2c"));

            // ---- droite : compteur, 7 jours, barre ----
            float RX = 780;
            U.Txt("serie", f, RX, 250, 400, 28, "rajb", 24, 5, Green, "SÉRIE", 0);
            var big = U.Txt("nombre", f, RX, 280, 300, 130, "russo", 120, 0, Color.white, day.ToString(), 0);
            U.Txt("jours", f, RX + big.TW + 14, 352, 300, 40, "rajb", 34, 4, Cream, day > 1 ? "JOURS" : "JOUR", 0);
            int bonus = Math.Min(10, RangeGame.Streak()) * 10;
            U.Txt("bonus", f, RX, 425, 500, 28, "rajs", 24, 1, Orange, "+" + bonus + " % XP sur tes défis", 0);
            const float sw = 66, sh = 118, gap = 10, sy = 500;
            for (int i = 0; i < 7; i++)
            {
                float x0 = RX + i * (sw + gap); var cell = U.Box("jour" + (i + 1), f, x0, sy, sw, sh); bool done = i < day, today = i == day - 1;
                if (i == 6)
                {
                    Color col = ready ? Orange : Res.C("#463c28");
                    U.Fill("fond", cell, null, ready ? Res.C("#281e0e") : Res.C("#101011")); U.Border(cell, sw, sh, 3, col);
                    U.Txt("j", cell, 0, 6, sw, 24, "rajb", 22, 2, col, "J7", 1);
                    if (fr != null && fr.Length > 0) { var ic = U.Img("coffre", cell, 5, 34, 56, 56, Frame(0), ready ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.5f)); ic.preserveAspect = true; }
                    continue;
                }
                U.Fill("fond", cell, null, done ? Res.C("#1e2c22") : Res.C("#101011")); U.Border(cell, sw, sh, today ? 3 : 2, done ? Green : Dim);
                U.Txt("j", cell, 0, 6, sw, 24, "rajb", 22, 2, done ? Green : Grey, "J" + (i + 1), 1);
                if (done) U.Img("ok", cell, 17, 38, 32, 32, Res.Spr("td_check.png"), Green);
                else { U.Img("rond", cell, 24, 48, 18, 18, Res.Circle, Dim); U.Img("trou", cell, 26, 50, 14, 14, Res.Circle, Res.C("#101011")); }
                U.Txt("xp", cell, 0, 90, sw, 18, "rajb", 15, 0, done ? Cream : Grey, "+" + DayXp[i] + " XP", 1);
            }
            float pw = 7 * sw + 6 * gap;
            U.Img("rail", f, RX, 650, pw, 8, null, Res.C("#1e1f21"));
            U.Img("rempli", f, RX, 650, pw * Mathf.Min(day, 7) / 7f, 8, null, Orange);
            U.Txt("compte", f, RX, 675, 200, 28, "rajb", 24, 2, Color.white, Mathf.Min(day, 7) + " / 7", 0);
            U.Img("ligne", f, RX, 740, pw, 1, null, Res.C("#282a2c"));
            U.Txt("pied1", f, RX, 760, 600, 26, "rajs", 22, 0, Grey, "Réussis un défi du jour pour garder ta série.", 0);
            var p2 = U.Txt("pied2", f, RX, 792, 600, 26, "rajs", 22, 0, Grey, "Remise à zéro dans ", 0);
            var rz = U.Txt("pied3", f, RX + p2.TW + 8, 792, 200, 26, "rajb", 22, 1, Orange, "", 0);
            an.Each.Add(t => { var n = DateTime.Now; var d = n.Date.AddDays(1) - n; rz.Set(d.Hours + " h " + d.Minutes.ToString("00")); });
        }

        // 0.1.204 : clic sur le coffre : molette, poignee, porte, cale sur le son (clics 0-2,40 s, declic 2,40-2,62 s, porte 2,62-4,10 s)
        static int FrameAt(float e)
        {
            /* 0.1.212 : coffre photo-realiste (21 images : molette 0-8, poignee 9-12, porte 13-20, reste dans le cadre) */
            if (e < 2.40f) return Mathf.Clamp((int)(e / 2.40f * 9f), 0, 8);
            if (e < 2.62f) return 9 + Mathf.Clamp((int)((e - 2.40f) / 0.22f * 4f), 0, 3);
            return 13 + Mathf.Clamp((int)((e - 2.62f) / 1.0f * 8f), 0, 7);
        }
        static AudioClip snd; static AudioSource src;
        static void PlaySafe()
        {
            try
            {
                if (snd == null)
                {
                    var b = Res.Bytes("coffre_fort.wav"); if (b == null) return;
                    int p = 12, ch = 1, sr = 44100, d0 = -1, dn = 0;
                    while (p + 8 <= b.Length) { string id = System.Text.Encoding.ASCII.GetString(b, p, 4); int n = BitConverter.ToInt32(b, p + 4); if (id == "fmt ") { ch = BitConverter.ToInt16(b, p + 10); sr = BitConverter.ToInt32(b, p + 12); } else if (id == "data") { d0 = p + 8; dn = Math.Min(n, b.Length - d0); break; } p += 8 + n + (n & 1); }
                    if (d0 < 0) return;
                    int ns = dn / 2; var dat = new float[ns]; for (int i = 0; i < ns; i++) dat[i] = BitConverter.ToInt16(b, d0 + i * 2) / 32768f;
                    snd = AudioClip.Create("TrainingDay_coffre", ns / ch, ch, sr, false); snd.SetData(dat, 0);
                }
                if (src == null) { var go = new GameObject("TrainingDay_coffre"); DontDestroyOnLoad(go); src = go.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false; src.ignoreListenerPause = true; }
                src.PlayOneShot(snd, 0.8f); PostersPlugin.Log.LogInfo("[serie] son du coffre (" + snd.length.ToString("0.00") + " s)");
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[serie] son : " + e.Message); }
        }
        void Open()
        {
            if (opening) return; opening = true; btn.gameObject.SetActive(false); status.gameObject.SetActive(false);
            PostersPlugin.Log.LogInfo("[serie] ouverture du coffre");
            PlaySafe();
            /* 0.1.217 : on tire les 2 objets legendaires des le clic, pour pouvoir les afficher a l ouverture */
            System.Threading.Tasks.Task.Run(() => { for (int i = 0; i < 2; i++) { try { rwTpl[i] = RangeGame.PreviewTpl(4); } catch { } } PostersPlugin.Log.LogInfo("[serie] recompenses tirees : " + rwTpl[0] + ", " + rwTpl[1]); });
            float t0 = Time.unscaledTime; int last = -1; bool paid = false, shownRw = false; var cr = crate.rectTransform; var p0 = cr.anchoredPosition;
            an.Each.Add(t =>
            {
                float e = Time.unscaledTime - t0; int k = FrameAt(e);
                if (k != last) { last = k; crate.sprite = Frame(k); }
                /* petit choc du pene au declic */
                float sk = e > 2.40f && e < 2.55f ? Mathf.Sin((e - 2.40f) * 90f) * 2.5f * (1f - (e - 2.40f) / 0.15f) : 0f; cr.anchoredPosition = p0 + new Vector2(sk, 0);
                if (!shownRw && e >= 4.10f) { shownRw = true; PostersPlugin.Log.LogInfo("[serie] coffre ouvert"); ShowRewards(); }
                if (!paid && e >= 4.10f && ((rwTpl[0] != null && rwTpl[1] != null) || e > 8f)) { paid = true; RangeGame.ClaimCrate(rwTpl); }   /* envoie les memes objets que ceux affiches */
                glow.color = new Color(Orange.r, Orange.g, Orange.b, 0.55f);
            });
        }

        // 0.1.217 : les 2 recompenses affichees sous le coffre (icone + nom), comme dans la fenetre des cartes
        readonly string[] rwTpl = new string[2]; Transform frT;
        void ShowRewards()
        {
            try
            {
                float cx = 420; var ttl = U.Txt("recompenses", frT, cx - 300, 745, 600, 24, "rajb", 18, 4, Cream, "DANS TES MESSAGES", 1);
                for (int i = 0; i < 2; i++)
                {
                    float x0 = cx - 250 + i * 260; var box = U.Box("recompense" + (i + 1), frT, x0, 780, 240, 150);
                    U.Fill("fond", box, null, new Color(0.06f, 0.055f, 0.05f, 0.9f)); U.Border(box, 240, 150, 2, Orange);
                    var img = U.Img("icone", box, 12, 12, 216, 126, null, Color.white);   /* 0.1.275 : plus de nom sous l image, l icone prend la case */ img.preserveAspect = true; img.enabled = false;
                    var nm = U.Txt("nom", box, 6, 112, 228, 18, "rajs", 16, 0, Cream, "…", 1); var nm2 = U.Txt("nom2", box, 6, 130, 228, 18, "rajs", 16, 0, Cream, "", 1); nm.enabled = false; nm2.enabled = false;
                    int k = i; ItemIcon ic = null; bool asked = false;
                    an.Each.Add(t =>
                    {
                        if (!asked && rwTpl[k] != null)
                        {
                            asked = true;
                            try
                            {
                                var it = Comfort.Common.Singleton<EFT.ItemFactory>.Instance.CreateItem(Guid.NewGuid().ToString("N").Substring(0, 24), rwTpl[k], null);
                                if (it != null) { string n = AmmoCard.Loc(it.ShortName); var full = AmmoCard.Loc(it.Name); if (!string.IsNullOrEmpty(full)) n = full;
                                    /* 0.1.275 : nom complet, sur 2 lignes s'il deborde de la case */
                                    nm.Set(n); if (nm.Width > 220f) { int mid = n.Length / 2, sp = -1; for (int d = 0; d < mid; d++) { if (mid + d < n.Length && n[mid + d] == ' ') { sp = mid + d; break; } if (mid - d > 0 && n[mid - d] == ' ') { sp = mid - d; break; } } if (sp > 0) { nm.Set(n.Substring(0, sp)); nm2.Set(n.Substring(sp + 1)); } int g = 0; while ((nm.Width > 224f || nm2.Width > 224f) && g++ < 20) { nm.Size -= 0.5f; nm2.Size = nm.Size; nm.SetVerticesDirty(); nm2.SetVerticesDirty(); } } else { nm.rectTransform.anchoredPosition = new Vector2(6, -121); } ic = EFT.UI.DragAndDrop.ItemViewFactory.LoadItemIcon(RangeDayUI.BestPreset(rwTpl[k]) ?? it, 1, true); PostersPlugin.Log.LogInfo("[serie] recompense " + (k + 1) + " : " + n + " (" + rwTpl[k] + ")"); }
                            }
                            catch (Exception ex) { PostersPlugin.Log.LogWarning("[serie] recompense " + (k + 1) + " : " + ex.Message); }
                        }
                        if (ic != null && ic.Sprite != null && !img.enabled) { img.sprite = TDCards.Trim(ic.Sprite); img.enabled = true; }
                        if (!asked && t > 8f && rwTpl[k] == null) { asked = true; nm.Set("Objet épique"); }   /* serveur muet : on reste vague */
                    });
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[serie] affichage des recompenses : " + e.Message); }
        }

        internal void Close(bool back)
        {
            U.ReleaseTrigger(); RangeDayUI.HoldKeys(); PostersPlugin.Log.LogInfo("[fenetre] serie fermee"); if (Me == this) Me = null; Cursor.lockState = oldLock; Cursor.visible = oldVis; Destroy(gameObject);
            if (back) { try { if (!RangeDayUI.IsOpen) { RangeDayUI.Show(); PostersPlugin.Log.LogInfo("[fenetre] retour a la fenetre des defis"); } } catch (Exception e) { PostersPlugin.Log.LogWarning("[serie] retour : " + e.Message); } }
        }
        void Update()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Close(true);
        }
        void OnDestroy() { if (Me == this) Me = null; }
    }
}
