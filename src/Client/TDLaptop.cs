using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using EFT.Hideout.ShootingRange;

namespace PraEDLab.TrainingDay
{
    // 0.1.251 : ecran de fin du parcours sur le PC portable (score / nouveau record + piratage du score)
    internal static class TDLaptop
    {
        internal static bool Running; internal static int Shots, Hits; static float t0;
        static readonly Color GOLD = new Color(240 / 255f, 160 / 255f, 64 / 255f), CREAM = new Color(243 / 255f, 217 / 255f, 176 / 255f), GREEN = new Color(159 / 255f, 227 / 255f, 176 / 255f), GREY = new Color(125 / 255f, 128 / 255f, 132 / 255f), DIM = new Color(40 / 255f, 42 / 255f, 46 / 255f);
        const float W = 1024, H = 640;

        internal static void Patch()
        {
            try
            {
                var h = new HarmonyLib.Harmony("praedlab.trainingday.laptop"); var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                var me = typeof(TDLaptop); var sf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
                h.Patch(typeof(PopperTargetControl).GetMethod("HandlePhasedTrainingStart", fl), prefix: new HarmonyLib.HarmonyMethod(me.GetMethod("OnStart", sf)));
                h.Patch(typeof(PopperTargetControl).GetMethod("HandlePhasedTrainingComplete", fl), prefix: new HarmonyLib.HarmonyMethod(me.GetMethod("OnComplete", sf)));
                h.Patch(typeof(PopperTargetControl).GetMethod("HandlePhasedTrainingCancel", fl), prefix: new HarmonyLib.HarmonyMethod(me.GetMethod("OnCancel", sf)));
                h.Patch(typeof(PopperPhaseTraining).GetMethod("AddShotScore", fl), postfix: new HarmonyLib.HarmonyMethod(me.GetMethod("OnHit", sf)));
                h.Patch(typeof(PopperTargetControl).GetMethod("InteractionStates", fl), prefix: new HarmonyLib.HarmonyMethod(me.GetMethod("MenuPre", sf)), postfix: new HarmonyLib.HarmonyMethod(me.GetMethod("MenuPost", sf)));
                h.Patch(typeof(PopperTargetControl).GetMethod("UpdateBestScore", fl), prefix: new HarmonyLib.HarmonyMethod(me.GetMethod("BestPre", sf)));
                PostersPlugin.Log.LogInfo("[pc] ecran de fin branche");
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] " + e.Message); }
        }
        static void OnStart(PopperTargetControl __instance)
        {
            Running = true; Shots = 0; Hits = 0; t0 = Time.time;
            NightRun = nightPending; nightPending = false;
            if (NightRun && RangeTV.cNight != null) { nightPrev = RangeTV.cNight.Value; RangeTV.cNight.Value = true; }
            PostersPlugin.Log.LogInfo("[pc] parcours " + (NightRun ? "de nuit (record " + NightBest + ")" : "normal"));
            try { var s = HarmonyLib.Traverse.Create(__instance).Field("_shootTrainingSettings").Field("Delay").GetValue(); if (s != null) t0 += Convert.ToSingle(s); } catch { }
            try { var si = HarmonyLib.Traverse.Create(__instance).Field("_shootingScoreInterface").GetValue<ShootingScoreInterface>(); if (si != null) Live(si); } catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] " + e.Message); }
        }
        // 0.1.255 : « DEMARRER ENTRAINEMENT NUIT » dans le menu du PC portable : lumieres coupees, record a part
        internal static bool NightRun; static bool nightPending, skipBest, nightPrev, lastNight; static int nightBest = -1; static EFT.UI.InteractionAction ours; static bool wantOurs;
        static string NightFile { get { return System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "TrainingDay_nuit.txt"); } }
        static int NightBest { get { if (nightBest < 0) { nightBest = 0; try { if (System.IO.File.Exists(NightFile)) int.TryParse(System.IO.File.ReadAllText(NightFile).Trim(), out nightBest); } catch { } } return nightBest; } }
        static void MenuPre(PopperTargetControl __instance)
        {
            try
            {
                var prev = HarmonyLib.Traverse.Create(__instance).Field("_prevAvailableInteractionState").GetValue<EFT.UI.AvailableInteractionState>(); wantOurs = false;
                if (prev == null || ours == null) return;
                if (prev.SelectedAction == ours) { wantOurs = true; prev.SelectedAction = prev.Actions.Count > 0 ? prev.Actions[0] : null; }
                prev.Actions.Remove(ours);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] menu : " + e.Message); }
        }
        static void MenuPost(PopperTargetControl __instance, EFT.UI.AvailableInteractionState __result, EFT.HideoutPlayerOwner owner)
        {
            try
            {
                if (__result == null) return;
                int i = __result.Actions.FindIndex(a => a != null && a.Name == "hideout/Turn on training"); if (i < 0) return;
                var ctl = __instance;
                ours = new EFT.UI.InteractionAction { Name = L("Démarrer l'entraînement de nuit"), Action = () =>
                {
                    try { Comfort.Common.Singleton<EFT.Hideout.HideoutRepresentation>.Instance?.ActivateWeapon(owner); } catch { }
                    nightPending = true; ctl.TurnOnTraining();
                } };
                __result.Actions.Insert(i + 1, ours);
                if (wantOurs) __result.SelectedAction = ours;
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] menu : " + e.Message); }
        }
        static bool BestPre() { if (skipBest) { skipBest = false; return false; } return true; }
        static void LightsBack() { if (NightRun && RangeTV.cNight != null) RangeTV.cNight.Value = nightPrev; NightRun = false; }
        static void OnHit() { if (Running) Hits++; }
        static void OnCancel(PopperTargetControl __instance)
        {
            if (NightRun)
            {
                skipBest = true;
                try { var sc = HarmonyLib.Traverse.Create(__instance).Field("_shootTrainingScenario").GetValue<ShootTrainingScenario>(); int v = sc != null ? sc.Score() : 0; if (v > NightBest) { nightBest = v; System.IO.File.WriteAllText(NightFile, v.ToString()); } } catch { }
            }
            LightsBack(); Running = false; if (root != null) UnityEngine.Object.Destroy(root); root = null; nextTry = 0f; }
        // 0.1.252 : ecran affiche en permanence hors parcours (dernier resultat, sinon le record)
        static bool has; static int lScore, lBest, lHits, lShots; static float lSecs, nextTry;
        internal static void Tick()
        {
            if (Running || root || Time.unscaledTime < nextTry) return; nextTry = Time.unscaledTime + 2f;
            var si = UnityEngine.Object.FindObjectOfType<ShootingScoreInterface>(); if (si == null) return;
            if (has) { Show(si, lScore, lBest, lSecs, lHits, lShots, true); return; }
            int best = 0; try { var hr = Comfort.Common.Singleton<EFT.Hideout.HideoutRepresentation>.Instance; if (hr != null) best = hr.GetShootingRangeScore(); } catch { }
            Show(si, best, best, -1f, -1, -1, true);
        }
        static void OnComplete(PopperTargetControl __instance)
        {
            if (!Running) return; Running = false; if (root != null) UnityEngine.Object.Destroy(root); root = null;
            try
            {
                var tr = HarmonyLib.Traverse.Create(__instance);
                int best = tr.Field("_bestScore").GetValue<int>();
                var sc = tr.Field("_shootTrainingScenario").GetValue<ShootTrainingScenario>();
                int score = sc != null ? sc.Score() : 0;
                var si = tr.Field("_shootingScoreInterface").GetValue<ShootingScoreInterface>();
                float secs = Mathf.Max(0f, Time.time - t0);
                lastNight = NightRun;
                if (NightRun)
                {
                    best = NightBest; skipBest = true;
                    if (score > best) { nightBest = score; try { System.IO.File.WriteAllText(NightFile, score.ToString()); } catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] record nuit : " + e.Message); } }
                }
                LightsBack();
                PostersPlugin.Log.LogInfo("[pc] fin : score " + score + " (record " + best + "), " + Hits + " touchees / " + Shots + " tirs, " + secs.ToString("0.0") + " s");
                has = true; lScore = score; lBest = best; lSecs = secs; lHits = Hits; lShots = Shots;
                if (si != null) Show(si, score, best, secs, Hits, Shots, false);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] " + e.Message); }
        }

        static GameObject root;
        // 0.1.252 : l'ecran vanilla est toujours cache sous le notre ; pendant le parcours, on affiche le chrono et le score a notre facon
        static RectTransform Root(ShootingScoreInterface si, out TMP_FontAsset font, out float k)
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            RectTransform parent = null; var cv = si._training != null ? si._training.GetComponentInParent<Canvas>() : si.GetComponentInChildren<Canvas>(true);
            if (cv != null) parent = cv.transform as RectTransform; if (parent == null && si._training != null) parent = si._training.transform.parent as RectTransform;
            if (parent == null) throw new Exception("pas de canvas sur l'ecran du PC");
            PostersPlugin.Log.LogInfo("[pc] pose sur " + parent.name + (cv != null ? " (canvas " + cv.renderMode + ")" : "")); font = si._currentScoreValue != null ? si._currentScoreValue.font : null;
            var pr = parent.rect; PostersPlugin.Log.LogInfo("[pc] ecran " + pr.width.ToString("0") + " x " + pr.height.ToString("0"));
            root = new GameObject("td_fin", typeof(RectTransform)); var rr = (RectTransform)root.transform; rr.SetParent(parent, false);
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.pivot = new Vector2(0.5f, 0.5f); rr.sizeDelta = new Vector2(W, H); rr.anchoredPosition = Vector2.zero;
            k = Mathf.Min(pr.width / W, pr.height / H); if (k <= 0f || float.IsNaN(k)) k = 1f; rr.localScale = new Vector3(k, k, 1f);
            rr.SetAsLastSibling();
            var bg = new GameObject("fond", typeof(RectTransform)); var br = (RectTransform)bg.transform; br.SetParent(rr, false); br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f); br.sizeDelta = new Vector2(pr.width / k + 4, pr.height / k + 4);
            bg.AddComponent<Image>().color = new Color(9 / 255f, 10 / 255f, 11 / 255f, 1f);
            return rr;
        }
        static void Live(ShootingScoreInterface si)
        {
            TMP_FontAsset font; float k; var rr = Root(si, out font, out k); var c = Box("contenu", rr, 0, 0, W, H);
            var lv = root.AddComponent<LiveView>(); lv.si = si; lv.night = NightRun;
            lv.lab = Txt(c, font, 24, 60, GREEN, 2, L("TEMPS RESTANT"));
            lv.big = Txt(c, font, 92, 220, Color.white, 6, "");
            for (int i = 0; i < 2; i++)
            {
                float x = 340 + i * 344; Color col = i == 0 ? GREEN : GOLD;
                Rect(c, x - 150, 400, 300, 210, new Color(15 / 255f, 16 / 255f, 18 / 255f)); Rect(c, x - 150, 400, 8, 210, col);
                TxtAt(c, font, x - 140, 414, 290, 50, GREY, 1, i == 0 ? L("SCORE") : L("RECORD"));
                var v = TxtAt(c, font, x - 140, 470, 290, 110, Color.white, 0, ""); if (i == 0) lv.cur = v; else lv.best = v;
            }
        }
        internal class LiveView : MonoBehaviour
        {
            internal ShootingScoreInterface si; internal TextMeshProUGUI lab, big, cur, best; string mode; internal bool night;
            void Update()
            {
                if (si == null) return;
                bool before = si._beforeTraining != null && si._beforeTraining.activeSelf;
                string m = before ? "b" : "t"; if (m != mode) { mode = m; lab.text = (before ? L("DÉPART DANS") : L("TEMPS RESTANT")) + (night ? " · " + L("NUIT") : ""); }
                var src = before ? si._countdownValue : si._timeLeftValue;
                if (src != null) { big.text = src.text; big.color = !before && src.color == si._finalCountdownColor ? new Color(1f, 0.23f, 0.18f) : Color.white; }
                if (si._currentScoreValue != null) cur.text = si._currentScoreValue.text;
                if (night) best.text = NightBest.ToString("D2"); else if (si._bestScoreValue != null) best.text = si._bestScoreValue.text;
            }
        }
        static void Show(ShootingScoreInterface si, int score, int best, float secs, int hits, int shots, bool idle)
        {
            TMP_FontAsset font; float k; var rr = Root(si, out font, out k);
            var content = Box("contenu", rr, 0, 0, W, H);
            bool rec = !idle && score > best;
            var hk = root.AddComponent<Hack>();
            if (!rec)
            {
                Txt(content, font, 24, 60, GREEN, 2, lastNight ? L("SCORE NUIT") : L("SCORE"));
                hk.Build(content, font, score.ToString(), 84, 220);
                float y = 340, f = best > 0 ? Mathf.Clamp01(score / (float)best) : 1f;
                Rect(content, 212, y, 600, 16, DIM); Rect(content, 212, y, 600 * f, 16, GOLD);
                Txt(content, font, y + 28, 54, CREAM, 1, L("RECORD") + " " + best + "   ·   " + string.Format(L("ENCORE {0} PTS"), Mathf.Max(0, best - score)));
            }
            else
            {
                Txt(content, font, 24, 60, GOLD, 2, "★ " + (lastNight ? L("NOUVEAU RECORD NUIT") : L("NOUVEAU RECORD")) + " ★");
                hk.Build(content, font, score.ToString(), 84, 220);
                float y = 340; Rect(content, 212, y, 600, 16, GOLD);
                Txt(content, font, y + 28, 54, CREAM, 1, L("ANCIEN") + " " + best + "   ·   +" + (score - best) + " PTS");
            }
            int pc = shots > 0 ? Mathf.RoundToInt(100f * Mathf.Min(hits, shots) / shots) : 0;
            string[] lab = { L("TOUCHÉES"), L("TEMPS"), L("PRÉCISION") }; string[] val = hits < 0 ? new[] { "—", "—", "—" } : new[] { hits.ToString(), secs.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")) + " s", pc + " %" }; Color[] col = { GREEN, CREAM, GOLD };
            for (int i = 0; i < 3; i++)
            {
                float x = 170 + i * 342;
                Rect(content, x - 160, 440, 320, 180, new Color(15 / 255f, 16 / 255f, 18 / 255f)); Rect(content, x - 160, 440, 8, 180, col[i]);
                TxtAt(content, font, x - 148, 452, 300, 44, GREY, 1, lab[i]); TxtAt(content, font, x - 148, 502, 300, 90, Color.white, 0, val[i]);
            }
            hk.content = content; root.SetActive(true);
        }
        // textes : les 16 langues viendront ici
        static string L(string s) { return RDTranslate.Tr(s); }

        internal static RectTransform Box(string n, Transform p, float x, float y, float w, float h) { return U.Box(n, p, x, y, w, h); }
        internal static void Rect(Transform p, float x, float y, float w, float h, Color c) { var r = Box("r", p, x, y, w, h); r.gameObject.AddComponent<Image>().color = c; }
        internal static TextMeshProUGUI TxtAt(Transform p, TMP_FontAsset font, float x, float y, float w, float size, Color c, float ls, string s)
        {
            var r = Box("t", p, x, y, w, size * 1.3f); var t = r.gameObject.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
            t.fontSize = size; t.color = c; t.characterSpacing = size > 0 ? ls / size * 100f : 0; t.alignment = TextAlignmentOptions.Top; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.5f; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; if (RDTranslate.En) RDTranslate.CjkFor(t.font); t.text = s; return t;
        }
        static TextMeshProUGUI Txt(Transform p, TMP_FontAsset font, float y, float size, Color c, float ls, string s) { return TxtAt(p, font, 40, y, W - 80, size, c, ls, s); }

        // piratage du score, comme l'ecran eteint de la fenetre de base : toutes les 70 ms, 100 images normales puis 15 de runes qui se verrouillent une a une
        internal class Hack : MonoBehaviour
        {
            internal RectTransform content; RectTransform row; readonly List<Slot>[] ghosts = new List<Slot>[3]; RectTransform[] gRow = new RectTransform[3];
            class Slot { public TextMeshProUGUI T; public Image R; }
            string txt; int f; float next;
            internal void Build(Transform p, TMP_FontAsset font, string s, float y, float size)
            {
                txt = s; Color[] tint = { Color.white, new Color(1f, 0.165f, 0.165f, 0.6f), new Color(0f, 0.9f, 1f, 0.4f) };
                float cw = size * 0.62f, x0 = W / 2f - cw * s.Length / 2f;
                for (int g = 2; g >= 0; g--)
                {
                    var r = Box(g == 0 ? "score" : "fantome" + g, p, 0, 0, W, H); gRow[g] = r; ghosts[g] = new List<Slot>();
                    for (int i = 0; i < s.Length; i++)
                    {
                        var t = TxtAt(r, font, x0 + i * cw, y, cw, size, tint[g], 0, s[i].ToString()); t.enableAutoSizing = false;
                        var im = Box("rune", r, x0 + i * cw + cw * 0.1f, y + size * 0.2f, cw * 0.8f, size * 0.75f).gameObject.AddComponent<Image>(); im.color = tint[g]; im.preserveAspect = true; im.gameObject.SetActive(false);
                        ghosts[g].Add(new Slot { T = t, R = im });
                    }
                    if (g > 0) r.gameObject.SetActive(false);
                }
            }
            void Update()
            {
                if (content == null || txt == null || Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.07f; f = (f + 1) % 115;
                bool hack = f >= 100; int locked = hack ? (f - 100) / 3 : txt.Length; bool on = hack && locked < txt.Length;
                for (int i = 0; i < txt.Length; i++)
                {
                    bool rune = i >= locked; Sprite sp = rune ? Res.Spr("z_r" + UnityEngine.Random.Range(0, 17) + ".png") : null;
                    for (int g = 0; g < 3; g++) { var sl = ghosts[g][i]; sl.T.enabled = !rune; sl.R.gameObject.SetActive(rune); if (rune) sl.R.sprite = sp; }
                }
                float jx = on ? UnityEngine.Random.Range(-4f, 4f) : 0f;
                content.anchoredPosition = new Vector2(jx, 0);
                gRow[0].anchoredPosition = Vector2.zero;
                for (int g = 1; g < 3; g++) { gRow[g].gameObject.SetActive(on); gRow[g].anchoredPosition = new Vector2(g == 1 ? 5f : -5f, 0); }
                var hc = on ? new Color(1f, 0.82f, 0.82f, 1f) : Color.white; foreach (var sl in ghosts[0]) { sl.T.color = hc; sl.R.color = hc; }
            }
        }
    }
}
