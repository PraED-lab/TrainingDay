using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // ===== Fenetre « cartes mystere » (maquette « Cards » du canevas) =====
    // reprend les anciens correctifs : arme baissee + gachette relachee, touches bloquees, Echap ne passe pas au jeu,
    // curseur libere puis rendu, clics geres a la main (Pointer), carte suivante ouverte seulement apres fermeture, logs
    public class TDCards : MonoBehaviour
    {
        internal static TDCards Me;
        static readonly string[] TN = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" };
        static readonly Color[] TC = { Res.C("#eceef0"), Res.C("#9fe3b0"), Res.C("#9fe3b0"), Res.C("#8fc3d6"), Res.C("#b9a3ea"), Res.C("#e2c27a") };

        internal static void Show(int[] tiers, string label)
        {
            try
            {
                if (Me != null) Destroy(Me.gameObject);
                RangeDayUI.PatchInput(); U.ReleaseTrigger();
                var go = new GameObject("TrainingDay_Cartes"); DontDestroyOnLoad(go); Me = go.AddComponent<TDCards>(); Me.tiers = tiers; Me.label = label ?? "défi mystère"; Me.Build();
                PostersPlugin.Log.LogInfo("[fenetre] cartes ouverte (" + Me.label + ")");
            }
            catch (Exception e) { PostersPlugin.Log.LogError("[cartes] " + e); if (Me != null) Me.Close(); }
        }

        int[] tiers; string label; Anim an; CursorLockMode oldLock; bool oldVis;
        readonly string[] tpl = new string[3]; readonly RectTransform[] slot = new RectTransform[3], flip = new RectTransform[3];
        readonly GameObject[] back = new GameObject[3], face = new GameObject[3]; readonly CanvasGroup[] cg = new CanvasGroup[3];
        readonly Image[] ping = new Image[3], icon = new Image[3]; readonly BText[] nameT = new BText[3], name2 = new BText[3];
        readonly ItemIcon[] itIcon = new ItemIcon[3];
        int pick = -1; float pickAt = -1, born; RectTransform reveal;

        void Build()
        {
            oldLock = Cursor.lockState; oldVis = Cursor.visible; born = Time.unscaledTime;
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 30002;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1350, 800); sc.matchWidthOrHeight = 1f;
            var grc = gameObject.AddComponent<GraphicRaycaster>(); gameObject.AddComponent<Pointer>().Gr = grc; an = gameObject.AddComponent<Anim>();
            U.Fill("ecran", transform, null, new Color(0, 0, 0, 0.6f));
            // 0.1.166 : cartes dans le cadre Fony (meme style que la fenetre des resultats)
            var fr = U.Box("cadre fony", transform, 0, 0, 1448, 1086); fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.5f); fr.pivot = new Vector2(0.5f, 0.5f); fr.anchoredPosition = Vector2.zero; fr.localScale = Vector3.one * 0.5f;   // 0.1.175 : fenetre des cartes plus petite
            var fri = fr.gameObject.AddComponent<Image>(); fri.sprite = Res.Spr("fony_cartes.png"); fri.raycastTarget = false;   // cadre de PraED-lab, ecran noir x90..1358, y179..955
            float wk = Mathf.Min(1260f / 1280f, 768f / 760f);
            var win = U.Box("fenetre", fr, 94 + (1260 - 1280 * wk) / 2f, 179 + (776 - 760 * wk) / 2f - 55f * wk, 1280, 760);   /* 0.1.176 : contenu remonte (plus de titre) */ win.localScale = Vector3.one * wk;
            PostersPlugin.Log.LogInfo("[fenetre] cartes dans le cadre fony (echelle " + (0.5f * wk).ToString("0.00") + ")");

            // en-tete + titre glitch
            var f = BFont.Get("mono"); string a = "RÉCOMPENSE · ", b = label.ToUpperInvariant(); float wa = f.Width(a, 13, 5), wb = f.Width(b, 13, 5);
            var hd = U.Box("entete", win, 640 - (wa + wb) / 2, 88, wa + wb + 4, 16);
            U.Txt("a", hd, 0, 0, wa + 2, 16, "mono", 13, 5, Res.C("#8a8d92"), a, 0); U.Txt("b", hd, wa, 0, wb + 4, 16, "mono", 13, 5, TD.Gold, b, 0);
            hd.gameObject.SetActive(false);   // ligne « RECOMPENSE · … » retiree (demande)
            var tt = U.Box("titre", win, 0, 108, 1280, 52); TD.Rise(tt, 0.05f, an); tt.gameObject.SetActive(false);   /* 0.1.176 : titre « CHOISIS UNE CARTE » retire */
            var tr = U.Txt("r", tt, -2, 0, 1280, 52, "russo", 46, 6, Res.C("#c8432b"), "CHOISIS UNE CARTE", 1);
            var tb = U.Txt("b", tt, 2, 0, 1280, 52, "russo", 46, 6, Res.C("#8fc3d6"), "CHOISIS UNE CARTE", 1);
            var tw = U.Txt("w", tt, 0, 0, 1280, 52, "russo", 46, 6, Res.C("#e6e8eb"), "CHOISIS UNE CARTE", 1);
            an.Each.Add(t => { float k = Mathf.Repeat(t, 3f) / 3f; Vector2 o = k > 0.92f && k < 0.94f ? new Vector2(3, 1) : k > 0.94f && k < 0.96f ? new Vector2(-3, -1) : Vector2.zero; tw.rectTransform.anchoredPosition = o; });

            // les 3 cartes
            var verso = Res.Gif("verso.gif");
            var vR = new Texture2D[3]; try { for (int q = 0; q < 3; q++) vR[q] = MysteryCards.RandomVerso(); PostersPlugin.Log.LogInfo("[cartes] 3 dos de carte differents : " + (vR[0] != null ? "ok" : "aucun, gif")); } catch (Exception e) { PostersPlugin.Log.LogWarning("[cartes] dos : " + e.Message); }   // 0.1.170 : un dos different par carte
            for (int i = 0; i < 3; i++)
            {
                int k = i; float x = 196 + i * 316, y = 196;
                var s = U.Box("carte" + i, win, x, y, 256, 384); slot[i] = s; cg[i] = s.gameObject.AddComponent<CanvasGroup>();
                ping[i] = U.Img("ping", s, -6, -6, 268, 396, Res.Round(18), new Color(1, 1, 1, 0)); ping[i].type = Image.Type.Sliced; ping[i].rectTransform.pivot = new Vector2(0.5f, 0.5f); ping[i].rectTransform.anchoredPosition = new Vector2(128, -192);
                U.Img("ombre", s, -24, -6, 304, 440, Res.Soft, new Color(0, 0, 0, 0.7f)).type = Image.Type.Sliced;
                var fl = U.Box("retourne", s, 0, 0, 256, 384); fl.pivot = new Vector2(0.5f, 0.5f); fl.anchoredPosition = new Vector2(128, -192); flip[i] = fl;
                // dos : coffre anime
                var bk = U.Box("dos", fl, 0, 0, 256, 384); back[i] = bk.gameObject;
                var bm = bk.gameObject.AddComponent<Image>(); bm.sprite = Res.Round(14); bm.type = Image.Type.Sliced; bk.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var gi = U.Fill("gif", bk, null, Color.white);
                if (vR[i] != null || (verso.Key != null && verso.Key.Length > 0))
                {
                    var tx0 = vR[i] != null ? vR[i] : verso.Key[0]; gi.sprite = Sprite.Create(tx0, new Rect(0, 0, tx0.width, tx0.height), new Vector2(0.5f, 0.5f));   // 0.1.169 : verso fixe, tire au hasard parmi les dos de cartes
                }
                var lum = U.Fill("survol", bk, null, new Color(1, 1, 1, 0));
                // face : rarete, objet, nom
                var fc = U.Box("face", fl, 0, 0, 256, 384); face[i] = fc.gameObject; fc.gameObject.SetActive(false);
                var fm = fc.gameObject.AddComponent<Image>(); fm.sprite = Res.Round(14); fm.type = Image.Type.Sliced; fm.color = Res.C("#0a0a0b");
                U.Halo(fc, 128, 146, 400, 400, new Color(0.137f, 0.141f, 0.153f, 1f));
                var c = TC[tiers[i]];
                U.Border(fc, 256, 384, 2, c);   // bord fin
                U.Txt("rarete", fc, 0, 76, 256, 14, "mono", 12, 5, c, TN[tiers[i]], 1);
                
                icon[i] = U.Img("objet", fc, 33, 120, 190, 150, null, Color.white); icon[i].preserveAspect = true; icon[i].enabled = false;   // 0.1.168 : icone plus grande, dans une boite max 190x150, proportions gardees (armes longues pas ecrasees)
                nameT[i] = U.Txt("nom", fc, 10, 236, 236, 22, "rajb", 18, 1, Color.white, "", 1); name2[i] = U.Txt("nom2", fc, 10, 258, 236, 22, "rajb", 18, 1, Color.white, "", 1);
                // 0.1.48 : plus de "Envoyée par message" ni de nom de l'objet sous l'icone
                var h = U.Click(s, () => Pick(k));
                h.Enter = () => { if (pick < 0) lum.color = new Color(1, 1, 1, 0.12f); }; h.Exit = () => lum.color = new Color(1, 1, 1, 0);
                // distribution puis flottement, survol
                float d0 = 0.15f + i * 0.15f;
                an.Each.Add(t =>
                {
                    float e = U.Ease((t - d0) / 0.7f); var hv = s.GetComponent<Hit>(); bool over = pick < 0 && hv != null && hv.Over;
                    float idle = pick < 0 && e >= 1 ? -8f * (0.5f - 0.5f * Mathf.Cos((t - d0 - 0.7f) / 3f * Mathf.PI * 2f)) : 0f;
                    s.anchoredPosition = new Vector2(x, -(y + (1 - e) * -300f + idle + (over ? -10f : 0f)));
                    s.localEulerAngles = new Vector3(0, 0, (1 - e) * 14f);
                    if (pick < 0) { cg[k].alpha = e; float sc2 = over ? 1.03f : 1f; s.localScale = Vector3.Lerp(s.localScale, Vector3.one * sc2, Time.unscaledDeltaTime * 12f); }
                });
            }
            // trois aperçus d'objets, comme avant (en tache de fond)
            var t0s = (int[])tiers.Clone();
            System.Threading.Tasks.Task.Run(() => { for (int i = 0; i < 3; i++) { try { tpl[i] = RangeGame.PreviewTpl(t0s[i]); } catch { } } });

            // apres le choix
            reveal = U.Box("apres", win, 0, 610, 1280, 80); reveal.gameObject.SetActive(false);
            var r1 = BFont.Get("mono"); string ra = "ENVOYÉE PAR MESSAGE · ", rb = "RÉCOMPENSE " + label.ToUpperInvariant(); float w1 = r1.Width(ra, 13, 5), w2 = r1.Width(rb, 13, 5);
            // 0.1.46 : ligne "ENVOYEE PAR MESSAGE · RECOMPENSE ..." retiree
            string bt = "> RÉCUPÉRER"; float wb2 = r1.Width(bt, 22, 4) + r1.Width("_", 22, 0) + 20;
            var btn = U.Box("bouton", reveal, 640 - wb2 / 2, 28, wb2, 44); btn.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            var gh = U.Halo(btn, wb2 / 2, 22, wb2 + 60, 70, new Color(0.47f, 0.9f, 0.59f, 0f));
            var bt1 = U.Txt("t", btn, 6, 10, wb2, 24, "mono", 22, 4, TD.Green, bt + "_", 0);
            an.Each.Add(t => bt1.Set(Mathf.Repeat(t, 1f) < 0.5f ? bt + "_" : bt + "\u00a0"));
            var hb = U.Click(btn, Close); hb.Enter = () => gh.color = new Color(0.47f, 0.9f, 0.59f, 0.18f); hb.Exit = () => gh.color = new Color(0.47f, 0.9f, 0.59f, 0f);
            an.Each.Add(t => Tick());
        }

        void Pick(int k)
        {
            if (pick >= 0 || Time.unscaledTime - born < 1.1f) return;
            pick = k; pickAt = Time.unscaledTime;
            try { RangeGame.SendRewardPub(tiers[k], label + " · carte mystère", tpl[k]); } catch (Exception e) { PostersPlugin.Log.LogWarning("[cartes] envoi : " + e.Message); }
            PostersPlugin.Log.LogInfo("[range day] carte choisie " + (k + 1) + " : " + TN[tiers[k]]);
            try { RangeGame.Snd(EFT.UI.EUISoundType.MenuInspectorWindowOpen); } catch { }
        }

        bool shown, iconAsked;
        void Tick()
        {
            if (pick < 0) return; float t = Time.unscaledTime - pickAt; Others(t);
            for (int i = 0; i < 3; i++) if (i != pick) { cg[i].alpha = Mathf.Lerp(cg[i].alpha, 0.8f, Time.unscaledDeltaTime * 4f); }
            // retournement de la carte choisie
            float e = U.Ease(t / 0.9f), ang = 180f * e; float sx = Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)), sc = 1f + 0.08f * e;
            flip[pick].localScale = new Vector3(sx * sc, sc, 1f);
            if (ang >= 90f && !shown)
            {
                shown = true; back[pick].SetActive(false); face[pick].SetActive(true);
                try { RangeGame.Snd(EFT.UI.EUISoundType.AchievementCompleted); } catch { }
                // l'objet : son nom et son icone du jeu, comme avant
                try
                {
                    if (tpl[pick] != null)
                    {
                        var it = Comfort.Common.Singleton<EFT.ItemFactory>.Instance.CreateItem(Guid.NewGuid().ToString("N").Substring(0, 24), tpl[pick], null);
                        if (it != null)
                        {
                            string nm = AmmoCard.Loc(it.ShortName); var full = AmmoCard.Loc(it.Name); if (!string.IsNullOrEmpty(full) && full.Length < 40) nm = full;
                            // 0.1.48 : le nom de l'objet n'est plus affiche dans la carte
                            isW[pick] = it is EFT.InventoryLogic.Weapon; itIcon[pick] = EFT.UI.DragAndDrop.ItemViewFactory.LoadItemIcon(RangeDayUI.BestPreset(tpl[pick]) ?? it, 1, true); iconAsked = true;   // 0.1.156 : taille normale, sinon le jeu garde l icone geante en cache pour l inventaire
                        }
                    }
                }
                catch (Exception ex) { PostersPlugin.Log.LogWarning("[cartes] objet : " + ex.Message); }
            }
            if (iconAsked && itIcon[pick] != null && itIcon[pick].Sprite != null && icon[pick].sprite != Trim(itIcon[pick].Sprite)) { Place(icon[pick], itIcon[pick].Sprite, isW[pick]); icon[pick].enabled = true; }
            // anneau qui pulse autour de la carte choisie
            if (t > 0.9f) { float p = Mathf.Repeat(t - 0.9f, 1.4f) / 1.4f; var c = TC[tiers[pick]]; ping[pick].color = new Color(c.r, c.g, c.b, 0.8f * (1 - p)); ping[pick].rectTransform.localScale = Vector3.one * (1f + 0.25f * p); }
            if (t > 1.3f && !reveal.gameObject.activeSelf) { reveal.gameObject.SetActive(true); TD.Rise(reveal, an.T0 > 0 ? Time.unscaledTime - an.T0 : 0f, an); }
        }

        // 0.1.49 : les 2 cartes perdues se retournent aussi, grisees
        bool othersShown;
        void Others(float t)
        {
            if (t < 1f) return;
            for (int i = 0; i < 3; i++)
            {
                if (i == pick) continue;
                if (!othersShown)
                {
                    back[i].SetActive(false); face[i].SetActive(true);
                    try { if (tpl[i] != null) { var it = Comfort.Common.Singleton<EFT.ItemFactory>.Instance.CreateItem(Guid.NewGuid().ToString("N").Substring(0, 24), tpl[i], null); if (it != null) { isW[i] = it is EFT.InventoryLogic.Weapon; itIcon[i] = EFT.UI.DragAndDrop.ItemViewFactory.LoadItemIcon(RangeDayUI.BestPreset(tpl[i]) ?? it, 1, true); }   /* 0.1.177 : echelle 1 (l'echelle 2 polluait le cache des icones de l'inventaire) */ } } catch { }
                }
                if (itIcon[i] != null && itIcon[i].Sprite != null && icon[i].sprite != Trim(itIcon[i].Sprite)) { Place(icon[i], itIcon[i].Sprite, isW[i]); icon[i].enabled = true; icon[i].color = Color.white; /* 0.1.177 : icone non choisie aussi claire */ }
            }
            othersShown = true;
        }

        // 0.1.173 : icone centree dans la carte, taille selon la taille de l'objet (petit objet = petite icone, gros objet = remplit la carte sans deborder)
        const float BoxX = 23f, BoxY = 130f, BoxW = 210f, BoxH = 130f, Grow = 0.9f;   /* 0.1.177 : armes longues sur presque toute la largeur */   // 0.1.174 : icones moins grosses
        readonly bool[] isW = new bool[3];
        static void Place(Image img, Sprite orig, bool weapon)
        {
            var sp = Trim(orig); img.sprite = sp; if (sp == null) return;
            float tw = Mathf.Max(1f, sp.rect.width), th = Mathf.Max(1f, sp.rect.height);
            float fit = Mathf.Min(BoxW / tw, BoxH / th), k = weapon ? fit : Mathf.Min(Mathf.Min(fit, 110f / Mathf.Max(tw, th)), Mathf.Max(Grow, 90f / Mathf.Max(tw, th)))   /* 0.1.183 : petits objets un peu moins gros */;   /* 0.1.179 : objets (hors armes) entre ~120 et 135 de large/haut : petits agrandis, vetements et sacs pas trop grands */   /* 0.1.179 : un petit objet prend au moins ~la moitie de la largeur de la carte */   /* 0.1.177 : une arme remplit toujours la boite (grande = reduite, petite = agrandie), en entier */ float w = tw * k, h = th * k;
            var rt = img.rectTransform; rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(BoxX + BoxW / 2f - w / 2f, -(BoxY + BoxH / 2f - h / 2f));
            PostersPlugin.Log.LogInfo("[cartes] icone " + tw.ToString("0") + "x" + th.ToString("0") + " affichee " + w.ToString("0") + "x" + h.ToString("0") + " (x" + k.ToString("0.00") + (weapon ? ", arme" : "") + ")");
        }
        // 0.1.172 : l'icone du jeu a des marges vides (case d'inventaire) : on la recadre sur l'objet pour qu'il remplisse la carte, centre
        static readonly Dictionary<Sprite, Sprite> trimmed = new Dictionary<Sprite, Sprite>();
        internal static Sprite Trim(Sprite sp)
        {
            if (sp == null) return null; Sprite r; if (trimmed.TryGetValue(sp, out r)) return r; r = sp;
            try
            {
                var src = sp.texture; var rc = sp.textureRect; int w = Mathf.RoundToInt(rc.width), h = Mathf.RoundToInt(rc.height); if (w < 4 || h < 4) { trimmed[sp] = sp; return sp; }
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32); var prev = RenderTexture.active;
                Graphics.Blit(src, rt); RenderTexture.active = rt;
                var cp = new Texture2D(w, h, TextureFormat.RGBA32, false); cp.ReadPixels(new Rect(rc.x, rc.y, w, h), 0, 0); cp.Apply(false);
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                var px = cp.GetPixels32(); UnityEngine.Object.Destroy(cp); int x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 12) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                if (x1 >= x0 && y1 >= y0)
                {
                    r = Sprite.Create(src, new Rect(rc.x + x0, rc.y + y0, x1 - x0 + 1, y1 - y0 + 1), new Vector2(0.5f, 0.5f));   // on garde la vraie texture (couleurs intactes), juste un cadre plus serre
                    PostersPlugin.Log.LogInfo("[cartes] icone recadree " + w + "x" + h + " -> " + (x1 - x0 + 1) + "x" + (y1 - y0 + 1));
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[cartes] recadrage icone : " + e.Message); r = sp; }
            trimmed[sp] = r; return r;
        }
        internal void Close()
        {
            if (pick < 0) return;   // on ne perd pas la recompense : il faut d'abord choisir
            U.ReleaseTrigger(); RangeDayUI.HoldKeys(); PostersPlugin.Log.LogInfo("[fenetre] cartes fermee"); if (Me == this) Me = null; Cursor.lockState = oldLock; Cursor.visible = oldVis; Destroy(gameObject);
            try { RangeDayUI.OpenNextCards(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[cartes] suivante : " + e.Message); }
            try { if (RangeDayUI.Pending == 0 && !RangeDayUI.IsOpen) { RangeDayUI.Show(); PostersPlugin.Log.LogInfo("[fenetre] retour a la fenetre des defis"); } } catch (Exception e) { PostersPlugin.Log.LogWarning("[cartes] retour : " + e.Message); }   // 0.1.165
        }
        void Update()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }
        void OnDestroy() { if (Me == this) Me = null; }
    }
}
