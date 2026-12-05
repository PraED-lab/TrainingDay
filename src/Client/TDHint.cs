using System;
using UnityEngine;
using UnityEngine.UI;

namespace PraEDLab.TrainingDay
{
    // 0.1.192 : rappel « F6 · TRAINING DAY » (0.1.279 : petit PDA en bas a gauche) quand on est dans la zone du stand (modele R4 : touche dans son propre bloc a rayures)
    internal static class TDHint
    {
        static GameObject root; static CanvasGroup cg; static RawImage[] strips; static BText keyT; static float alpha, scroll, hidSince = -1f; static bool wasWant; static string keyShown;

        internal static void Tick()
        {
            bool hid = false; try { hid = Comfort.Common.Singleton<EFT.GameWorld>.Instantiated && Comfort.Common.Singleton<EFT.GameWorld>.Instance is HideoutGameWorld; } catch { }
            // 0.1.196 : rien pendant les 4 premieres secondes dans la planque (au chargement la camera passe par le stand : le bandeau clignotait)
            // 0.1.197 : rien tant que ton perso n'est pas vraiment dans la planque (au chargement il est a -500 m sous la carte)
            if (hid) { try { var pl = Comfort.Common.Singleton<EFT.GameWorld>.Instance.MainPlayer; if (pl == null || pl.Transform == null || pl.Transform.position.y < -100f) hid = false; } catch { hid = false; } }
            if (!hid) { hidSince = -1f; } else if (hidSince < 0f) hidSince = Time.unscaledTime;
            bool want = false;
            if (hid && Time.unscaledTime - hidSince > 4f && !TD.Open && !RangeDayUI.IsOpen && !RangeGame.Busy) { try { want = RangeDay.InZone(Camera.main); } catch { want = false; } }
            if (want != wasWant) { wasWant = want; PostersPlugin.Log.LogInfo("[rappel] petit PDA F6 " + (want ? "affiche" : "cache")); }
            if (want && root == null) Build();
            if (root == null) return;
            alpha = Mathf.MoveTowards(alpha, want ? 1f : 0f, Time.unscaledDeltaTime / 0.25f);
            cg.alpha = alpha;
            if (alpha <= 0f) { if (root.activeSelf) root.SetActive(false); return; }
            if (!root.activeSelf) root.SetActive(true);
            string k = KeyLabel(); if (k != keyShown) { keyShown = k; keyT.Set(k); }
            scroll += Time.unscaledDeltaTime * 0.6f;
            for (int i = 0; i < strips.Length; i += 4)
            {
                var u = strips[i].uvRect; u.x = -scroll; strips[i].uvRect = u;
                u = strips[i + 1].uvRect; u.x = scroll; strips[i + 1].uvRect = u;
                u = strips[i + 2].uvRect; u.y = -scroll; strips[i + 2].uvRect = u;
                u = strips[i + 3].uvRect; u.y = scroll; strips[i + 3].uvRect = u;
            }
        }

        static string KeyLabel()
        {
            try { var s = RangeTV.cOpenKey != null ? RangeTV.cOpenKey.Value.ToString() : "F6"; return string.IsNullOrEmpty(s) || s == "None" ? "F6" : s.ToUpperInvariant(); } catch { return "F6"; }
        }

        static void Build()
        {
            root = new GameObject("TrainingDay_rappel"); UnityEngine.Object.DontDestroyOnLoad(root);
            var cv = root.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 200;
            var sc = root.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1350, 800); sc.matchWidthOrHeight = 1f;
            cg = root.AddComponent<CanvasGroup>(); cg.alpha = 0f; cg.interactable = false; cg.blocksRaycasts = false;
            /* 0.1.279 : petit PDA Fony en bas a gauche, au-dessus de la silhouette du perso (remplace le bandeau du bas) */
            const float PW = 220f; float k = PW / 1670f, PH = 941f * k;
            var box = U.Box("rappel", root.transform, 0, 0, PW, PH); box.anchorMin = box.anchorMax = new Vector2(0f, 0f); box.pivot = new Vector2(0f, 0f); box.anchoredPosition = new Vector2(14, 190);
            float sx = 200f * k, sy = 132f * k, sw = 1252f * k, sh = 668f * k;
            var scr = U.Img("ecran", box, sx, sy, sw, sh, null, Res.C("#0c0e10")); scr.raycastTarget = false;
            var fr = U.Img("pda", box, 0, 0, PW, PH, Res.Spr("pda.png"), Color.white); fr.raycastTarget = false;
            var list = new System.Collections.Generic.List<RawImage>();
            TD.T("titre", scr.transform, 0, sh * 0.40f, sw, "russo", 16, 0.5f, Color.white, "TRAINING DAY", 1);
            {   // touche
                /* 0.1.283 : touche de clavier creme en relief (prototype D) */
                float kw = 30f, kh = 19.5f, kx = (sw - kw) / 2f, ky = sh * 0.70f - kh / 2f;
                var sd = U.Img("ombre", scr.transform, kx, ky + 2.6f, kw, kh, Res.Round(4), Res.C("#786850")); sd.type = Image.Type.Sliced; sd.raycastTarget = false;
                var body = U.Img("touche", scr.transform, kx, ky, kw, kh, Res.Round(4), Res.C("#ecd6b2")); body.type = Image.Type.Sliced; body.raycastTarget = false;
                var top = U.Img("reflet", body.transform, 1.8f, 1.3f, kw - 3.6f, kh - 4.7f, Res.Round(3), Res.C("#faecd2")); top.type = Image.Type.Sliced; top.raycastTarget = false;
                keyT = TD.T("lettre", body.transform, 0, kh / 2f - 0.8f, kw, "russo", 10, 0, Res.C("#1c1a18"), KeyLabel(), 1); keyShown = KeyLabel();
            }
            strips = list.ToArray();
            root.SetActive(false);
            PostersPlugin.Log.LogInfo("[rappel] petit PDA F6 cree (bas gauche)");
        }
    }
}
