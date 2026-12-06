using System;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PraEDLab.TrainingDay
{
    [BepInPlugin("praedlab.trainingday", "Training Day", TrainingDayPlugin.Ver)]
    public class TrainingDayPlugin : BaseUnityPlugin
    {
        static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> cClean;
        void Update()
        {
            try { if (cClean == null || !cClean.Value.IsDown() || TD.Open) return; if (!(Comfort.Common.Singleton<EFT.GameWorld>.Instance is HideoutGameWorld)) return; CleanRange(); } catch (Exception e) { Logger.LogWarning("[nettoyage] " + e.Message); }
        }
        // touche de nettoyage : papier neuf sur les cibles, et plus aucun trou de balle sur le stand
        static void CleanRange()
        {
            var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            int paper = 0, painted = 0, sys = 0;
            foreach (var pt in UnityEngine.Object.FindObjectsOfType<EFT.Hideout.ShootingRange.PaperTarget>()) { try { var m = typeof(EFT.Hideout.ShootingRange.PaperTarget).GetMethod("Replace", fl); if (m != null) { m.Invoke(pt, null); paper++; } } catch { } }
            foreach (var tp in UnityEngine.Object.FindObjectsOfType<TextureDecalsPainter>()) { try { tp.Clear(); painted++; } catch { } }
            foreach (var ds in UnityEngine.Object.FindObjectsOfType<DecalSystem>()) { try { ds.Clear(); sys++; } catch { } }
            foreach (var dr in UnityEngine.Object.FindObjectsOfType<DeferredDecals.DeferredDecalRenderer>()) { try { dr.Clear(); sys++; } catch { } }
            int cart = 0; try { cart = StandTargets.ClearHoles(); } catch { }   // 0.1.110 : les trous des cartons du fond aussi
            PostersPlugin.Log.LogInfo("[nettoyage] cibles papier remplacees : " + paper + ", surfaces peintes nettoyees : " + painted + ", systemes d'impacts vides : " + sys + ", trous des cartons enleves : " + cart);
            try { RangeGame.Snd(EFT.UI.EUISoundType.MenuInspectorWindowOpen); } catch { }
        }
        internal const string Ver = "1.1.24";
        void Awake()
        {
            DLog.cDebug = Config.Bind("Training Day", "Debug logs", false, "Writes Training Day diagnostic lines in the BepInEx log (for bug reports). Warnings and errors are always written");
            PostersPlugin.Log = new DLog(Logger);
            BulletHoles.cHoleSize = Config.Bind("Training Day", "Bullet hole size", 1.5f, new BepInEx.Configuration.ConfigDescription("Size of bullet holes on the range targets (1 = real size)", new BepInEx.Configuration.AcceptableValueRange<float>(0.5f, 4f)));
            try { RangeTV.Bind(Config); gameObject.AddComponent<RangeTV>(); } catch (Exception e) { Logger.LogWarning("[tv] " + e.Message); }
            ShotHook.Patch(); TDLaptop.Patch();
            cClean = Config.Bind("Training Day", "Clean targets key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.F9), "In your hideout: puts fresh paper on every shooting range target and removes the bullet holes (also on the moving targets and the ones at the back)");
            Logger.LogInfo("Training Day " + Ver + " charge");
        }
    }

    internal static class PostersPlugin { internal static DLog Log; }
    // 0.1.191 : journal du mod : les lignes de diagnostic (Info) ne sont ecrites que si « Debug logs » est active ; avertissements et erreurs toujours
    internal class DLog
    {
        readonly ManualLogSource src; internal static BepInEx.Configuration.ConfigEntry<bool> cDebug;
        internal DLog(ManualLogSource s) { src = s; }
        internal static bool On { get { return cDebug == null || cDebug.Value; } }
        internal void LogInfo(object m) { if (On) src.LogInfo(m); }
        internal void LogWarning(object m) { src.LogWarning(m); }
        internal void LogError(object m) { src.LogError(m); }
    }
    internal static class BulletHoles { internal static BepInEx.Configuration.ConfigEntry<float> cHoleSize; }

    // petits outils d'interface (repris de Hideout Posters)
    internal static class FreePlace
    {
        internal static bool Placing { get { return false; } }
        static Texture2D solid; static Sprite white;
        static Texture2D Solid() { if (solid == null) { solid = new Texture2D(1, 1); solid.SetPixel(0, 0, Color.white); solid.Apply(); solid.hideFlags = HideFlags.DontUnloadUnusedAsset; } return solid; }
        static Sprite White() { if (white == null) white = Sprite.Create(Solid(), new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f)); return white; }
        internal static RectTransform Rt(GameObject go, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var r = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = oMin; r.offsetMax = oMax; return r;
        }
        internal static Image Img(string n, Transform parent, Color c)
        {
            var go = new GameObject(n); Rt(go, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var im = go.AddComponent<Image>(); im.sprite = White(); im.color = c; return im;
        }
        internal static TextMeshProUGUI Txt(string n, Transform parent, string text, float size, Color c, TextAlignmentOptions al, bool bold)
        {
            var go = new GameObject(n); Rt(go, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var t = go.AddComponent<TextMeshProUGUI>();
            var f = Bender(); if (f != null) t.font = f;
            t.text = text; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis; if (bold) t.fontStyle = FontStyles.Bold; t.richText = true;
            return t;
        }
        static TMP_FontAsset bender; static bool benderSearched;
        internal static TMP_FontAsset Bender()
        {
            if (benderSearched) return bender;
            try
            {
                var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>(); if (all.Length == 0) return null;
                benderSearched = true;
                foreach (var f in all) if (f != null && f.name.IndexOf("bender", StringComparison.OrdinalIgnoreCase) >= 0 && f.name.IndexOf("bold", StringComparison.OrdinalIgnoreCase) < 0 && f.name.IndexOf("italic", StringComparison.OrdinalIgnoreCase) < 0) { bender = f; break; }
                if (bender == null) foreach (var f in all) if (f != null && f.name.IndexOf("bender", StringComparison.OrdinalIgnoreCase) >= 0) { bender = f; break; }
            }
            catch { }
            return bender;
        }
    }

    // tirs du jeu : on suit chaque balle pour les defis du stand
    internal static class ShotHook
    {
        internal static void Patch()
        {
            try
            {
                var h = new HarmonyLib.Harmony("praedlab.trainingday.shots");
                var post = new HarmonyLib.HarmonyMethod(typeof(ShotHook).GetMethod("ShotPostfix", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
                Type[] types; try { types = typeof(EFT.GameWorld).Assembly.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                int n = 0;
                foreach (var t in types.Where(t => typeof(EFT.GameWorld).IsAssignableFrom(t)))
                {
                    var m = t.GetMethod("ShotDelegate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
                    if (m != null && !m.IsAbstract) { h.Patch(m, postfix: post); n++; }
                }
                PostersPlugin.Log.LogInfo("[tirs] branche sur les tirs du jeu (" + n + ")");
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[tirs] " + e.Message); }
        }
        static int lastFrame = -1; static Vector3 lastHit;
        static void ShotPostfix(EFT.Ballistics.Shot shotResult)
        {
            try
            {
                if (shotResult == null || !shotResult.IsFirstHit) return;
                // 1.1.24 : tirs ignores hors de la planque (en raid, chaque tir, bots compris, etait traite pour rien)
                if (!(Comfort.Common.Singleton<EFT.GameWorld>.Instance is HideoutGameWorld)) return;
                var swT = System.Diagnostics.Stopwatch.StartNew();   // 0.1.114 : chrono du traitement d'un tir
                if (Time.frameCount == lastFrame && (shotResult.HitPoint - lastHit).sqrMagnitude < 1e-6f) return;
                lastFrame = Time.frameCount; lastHit = shotResult.HitPoint; if (TDLaptop.Running) TDLaptop.Shots++;
                var hit = shotResult.HitPoint; float L = (hit - shotResult.StartPosition).magnitude; if (L < 0.2f) return;
                AmmoCard.LastDist = L;
                var w = shotResult.Weapon as EFT.InventoryLogic.Weapon;
                long tA0 = swT.ElapsedMilliseconds; AmmoInfo(shotResult.Ammo); long tAmmo = swT.ElapsedMilliseconds - tA0; StandTargets.HollowMs = 0; StandTargets.FocusMs = 0;
                var dirHit = shotResult.CurrentDirection; if (dirHit.sqrMagnitude < 0.01f) dirHit = (hit - shotResult.StartPosition) / L; dirHit.Normalize();
                SpotterScope.ShotDir = dirHit;
                Transform ct = null; Vector3 at = hit;
                try { ct = StandTargets.Hole(shotResult.StartPosition, hit, dirHit, out at); } catch (Exception e) { PostersPlugin.Log.LogWarning("[trous] " + e.Message); }   // 0.1.99
                // 0.1.111 : balle dans un carton = touche sur ce carton, meme si le jeu la voit passer jusqu'au mur
                if (ct != null) PostersPlugin.Log.LogInfo("[impacts] balle dans le carton " + StandTargets.CartonOf(ct) + (shotResult.HittedBallisticCollider != null ? " (le jeu voit : " + shotResult.HittedBallisticCollider.name + ")" : ""));
                long tHole = swT.ElapsedMilliseconds;
                RangeGame.BeginShot(w, L, ct != null ? ct : (shotResult.HittedBallisticCollider != null ? shotResult.HittedBallisticCollider.transform : null), ct != null ? at : hit);
                RangeGame.EndShot();
                if (swT.ElapsedMilliseconds >= 8) PostersPlugin.Log.LogInfo("[perf] tir traite en " + swT.ElapsedMilliseconds + " ms (fiche munition " + tAmmo + " ms, trou " + StandTargets.HollowMs + " ms, tele " + StandTargets.FocusMs + " ms, avant le defi " + tHole + " ms)");
            }
            catch { }
        }
        static object Member(object o, string name)
        {
            if (o == null) return null; var t = o.GetType(); var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.FlattenHierarchy;
            var f = t.GetField(name, fl); if (f != null) return f.GetValue(o);
            var p = t.GetProperty(name, fl); return p != null ? p.GetValue(o, null) : null;
        }
        static void AmmoInfo(EFT.InventoryLogic.Item ammo)
        {
            try
            {
                var tpl = Member(ammo, "Template"); if (tpl == null) return;
                int proj = 1; var pc = Member(tpl, "ProjectileCount"); if (pc != null) proj = Convert.ToInt32(pc);
                // 0.1.136 : buckshotBullets vaut 8 meme pour les slugs -> seul ProjectileCount compte
                var pen = Member(tpl, "PenetrationPower"); var dmg = Member(tpl, "Damage");
                var dia = Member(tpl, "BulletDiameterMilimeters"); AmmoCard.LastDiam = dia != null ? Convert.ToSingle(dia) : -1f;   // 0.1.103 : taille du trou
                var cal = Member(tpl, "Caliber"); AmmoCard.LastCal = cal != null ? cal.ToString() : "";   // 0.1.134 : calibre reel
                AmmoCard.LastPen = pen != null ? Convert.ToInt32(pen) : -1; AmmoCard.LastDmg = dmg != null ? Convert.ToInt32(dmg) : -1; AmmoCard.LastProj = proj;
                AmmoCard.LastName = ammo != null ? AmmoCard.Loc(ammo.Name) : "?";
            }
            catch { }
        }
    }
}
