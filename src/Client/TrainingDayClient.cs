using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using EFT.Hideout;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace PraEDLab.TrainingDay
{
    // tele du stand de tir : la camera qui filme les cibles rend dans une petite image -> on augmente sa resolution
    // carte de resultat : petite fenetre en haut a droite, couleur de la medaille, disparait en fondu
    // photo de l'arme telle que tu l'as utilisee (avec ses accessoires) pour l'ARSENAL
    public class IconSaver : MonoBehaviour
    {
        internal static string Dir { get { var d = Path.Combine(BepInEx.Paths.ConfigPath, "TrainingDay_arsenal"); MoveOld(d); return d; } }
        static bool moved;
        // anciennes photos rangees par erreur dans le dossier des posters : on les deplace
        static void MoveOld(string d) { if (moved) return; moved = true; try { var old = Path.Combine(Path.Combine(BepInEx.Paths.ConfigPath, "HideoutPosters"), "arsenal"); if (!Directory.Exists(old)) return; Directory.CreateDirectory(d); foreach (var f in Directory.GetFiles(old)) { var to = Path.Combine(d, Path.GetFileName(f)); if (!File.Exists(to)) File.Move(f, to); } Directory.Delete(old, true); } catch { } }
        internal static string PathFor(string tpl) { return Path.Combine(Dir, tpl + ".png"); }
        ItemIcon icon; string path; float until;
        internal static void Save(EFT.InventoryLogic.Item weapon, string tpl)
        {
            try { if (weapon == null || string.IsNullOrEmpty(tpl)) return; var go = new GameObject("TrainingDay_IconSaver"); DontDestroyOnLoad(go); var me = go.AddComponent<IconSaver>(); me.icon = EFT.UI.DragAndDrop.ItemViewFactory.LoadItemIcon(weapon, 1, true); me.path = PathFor(tpl); me.until = Time.unscaledTime + 10f; }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] photo arme : " + e.Message); }
        }
        void Update()
        {
            if (Time.unscaledTime > until) { Destroy(gameObject); return; }
            var sp = icon != null ? icon.Sprite : null; if (sp == null) return;
            try
            {
                var tex = sp.texture; var r = sp.textureRect;
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32); Graphics.Blit(tex, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var o = new Texture2D(Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height), TextureFormat.RGBA32, false); o.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0); o.Apply();
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                Directory.CreateDirectory(Dir); File.WriteAllBytes(path, o.EncodeToPNG()); Destroy(o);
                PostersPlugin.Log.LogInfo("[range day] photo de l'arme enregistree : " + Path.GetFileName(path) + " " + r.width + "x" + r.height);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] photo arme : " + e.Message); }
            Destroy(gameObject);
        }
    }
    public class CardsDelay : MonoBehaviour
    {
        float t0;
        void Start() { t0 = Time.unscaledTime; }
        void Update() { if (Time.unscaledTime - t0 < 3.5f) return; RangeDayUI.delaying = false; try { if (!RangeDayUI.IsOpen) RangeDayUI.OpenNextCards(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] cartes : " + e.Message); } Destroy(gameObject); }
    }
    public class RangeTV : MonoBehaviour
    {
        internal static BepInEx.Configuration.ConfigEntry<bool> cClean;
        static readonly System.Collections.Generic.List<Behaviour> tvFx = new System.Collections.Generic.List<Behaviour>();
        // couleur / noir et blanc des teles, applique tout de suite (pas besoin de recharger la planque)
        internal static void ApplyClean()
        {
            bool clean = cClean == null || cClean.Value; tvFx.RemoveAll(x => x == null);
            foreach (var b in tvFx) b.enabled = !clean;
        }
        internal static void Bind(BepInEx.Configuration.ConfigFile c)
        {
            cClean = c.Bind("Training Day", "TVs in color", true, "The range TVs show a clean color picture instead of the black and white striped one");
            cClean.SettingChanged += (a, b) => { try { ApplyClean(); PostersPlugin.Log.LogInfo("[tv] teles " + (cClean.Value ? "en couleur" : "en noir et blanc d'origine") + " (" + tvFx.Count + " effet(s))"); } catch { } };
            SpotterScope.cOn = c.Bind("Training Day", "Spotter scope on TVs", true, "When you hit a target, a range TV zooms on it so you can see your holes, like a spotting scope. It goes back after a while");
            SpotterScope.cZoomCm = c.Bind("Training Day", "Spotter scope close-up (cm)", 25f, new BepInEx.Configuration.ConfigDescription("How much of the target the TV shows around your last hole, in cm (smaller = stronger zoom)", new BepInEx.Configuration.AcceptableValueRange<float>(8f, 100f)));
            cLang = c.Bind("Training Day", "Language", "Auto", new BepInEx.Configuration.ConfigDescription("Training Day language. Auto follows your system language (French if French, otherwise English)", new BepInEx.Configuration.AcceptableValueList<string>(RDTranslate.LangNames)));
            cRewards = c.Bind("Training Day", "Rewards", true, "Training Day sends real game items as rewards. Turn off to play Training Day without touching your game economy");
            cRewardQty = c.Bind("Training Day", "Reward multiplier", 1, new BepInEx.Configuration.ConfigDescription("Number of items sent per reward", new BepInEx.Configuration.AcceptableValueRange<int>(1, 5)));
            cOpenKey = c.Bind("Training Day", "Open key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.F6), "Opens the Training Day window when you are at the shooting range, even with your weapon in hand");
            cNight = c.Bind("Training Day", "Night mode", false, "Turns off the range lights: practice with your flashlight, laser or night vision. The TVs stay on");
            AmmoCard.cOn = c.Bind("Training Day", "Ammo card on TVs", true, "While a range TV is zoomed on your hole, a banner at the bottom shows your ammo, its penetration, its damage and the shot distance");
            SpotterScope.cHold = c.Bind("Training Day", "Spotter scope zoom time (s)", 8f, new BepInEx.Configuration.ConfigDescription("Seconds the TV stays zoomed on your hole after each shot, then it goes back", new BepInEx.Configuration.AcceptableValueRange<float>(1f, 120f)));
        }
        readonly System.Collections.Generic.HashSet<int> seen = new System.Collections.Generic.HashSet<int>();
        float next; static Shader unlit;
        EFT.Hideout.ShootingRange.PaperTargetControl range;
        static string PathOf(Transform t) { var s = t.name; for (t = t.parent; t != null; t = t.parent) s = t.name + "/" + s; return s; }
        // mode nuit au stand : on eteint les lampes du stand (les neons des affiches et les teles restent allumes)
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> cOpenKey;
        internal static BepInEx.Configuration.ConfigEntry<bool> cNight, cRewards; internal static BepInEx.Configuration.ConfigEntry<int> cRewardQty; internal static BepInEx.Configuration.ConfigEntry<string> cLang;
        readonly System.Collections.Generic.List<Light> nightOff = new System.Collections.Generic.List<Light>();
        /* 0.1.237 : NVG : avec les lunettes de vision nocturne, le stand redevient visible (vert), sans : noir */
        bool nvgWas;
        static bool NvgOn() { try { var c = Camera.main; if (c == null) return false; var n = c.GetComponent<BSG.CameraEffects.NightVision>(); return n != null && n.enabled && n.On; } catch { return false; } }
        void Dim(bool nvg)
        {
            /* 0.1.242 : NVG allumees : on remet tout ce qu on avait assombri pour le noir complet (murs, ambiance, brouillard) ; les lampes du stand restent eteintes */
            if (nvg) { foreach (var r in nightDim) if (r != null) r.SetPropertyBlock(null); if (ambSaved >= 0f) { RenderSettings.ambientIntensity = ambSaved; RenderSettings.ambientLight = ambCol; RenderSettings.fogColor = fogSaved; } }
            else
            {
                var mpb = new MaterialPropertyBlock();
                foreach (var r in nightDim) { if (r == null) continue; var m0 = r.sharedMaterial; if (m0 == null || !m0.HasProperty("_Color")) continue; var c0 = m0.GetColor("_Color"); r.GetPropertyBlock(mpb); mpb.SetColor("_Color", new Color(c0.r * 0.02f, c0.g * 0.02f, c0.b * 0.02f, c0.a)); r.SetPropertyBlock(mpb); mpb.Clear(); }
                if (ambSaved >= 0f) { RenderSettings.ambientIntensity = Mathf.Max(0.12f, ambSaved * 0.12f); RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.11f); RenderSettings.fogColor = Color.black; }
            }
            PostersPlugin.Log.LogInfo("[nuit] NVG " + (nvg ? "allumees : murs, ambiance et brouillard remis" : "eteintes : noir complet"));
        }
        float nightNext; bool nightOn; float ambSaved = -1f; Color ambCol, fogSaved; readonly System.Collections.Generic.List<Renderer> nightDim = new System.Collections.Generic.List<Renderer>();
        // tubes et ampoules qui brillent tout seuls (materiau emissif) : copie eteinte, l'original est remis au reveil
        readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Renderer, Material[]>> nightMats = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Renderer, Material[]>>();
        static Material Dark(Material m)
        {
            var d = new Material(m) { name = m.name + " (nuit)" };
            foreach (var pn in new[] { "_EmissionColor", "_EmissiveColor", "_EmissionTint" }) if (d.HasProperty(pn)) d.SetColor(pn, Color.black);
            foreach (var pn in new[] { "_EmissionPower", "_EmissionStrength", "_EmissionIntensity", "_Emission", "_EmissivePower" }) if (d.HasProperty(pn)) { try { d.SetFloat(pn, 0f); } catch { } }
            foreach (var pn in new[] { "_EmissionMap", "_EmissiveMap", "_EmissionTex", "_Illum" }) if (d.HasProperty(pn)) d.SetTexture(pn, Texture2D.blackTexture);
            d.DisableKeyword("_EMISSION"); d.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            return d;
        }
        static bool Glows(Material m)
        {
            if (m == null || m.shader == null) return false;
            var sn = m.shader.name.ToLowerInvariant();
            return sn.Contains("emissive") || sn.Contains("illum") || m.IsKeywordEnabled("_EMISSION");
        }
        void Night()
        {
            bool want = cNight != null && cNight.Value && range != null;
            if (want && nightOn) { bool nv = NvgOn(); if (nv != nvgWas) { nvgWas = nv; try { Dim(nv); } catch (Exception e) { PostersPlugin.Log.LogWarning("[nuit] NVG : " + e.Message); } } }
            if (want == nightOn && (!want || Time.unscaledTime < nightNext)) return;
            nightNext = Time.unscaledTime + 1f;
            try
            {
                if (want && !nightOn)
                {
                    nightOff.Clear(); var names = new System.Collections.Generic.List<string>();
                    foreach (var l in FindObjectsOfType<Light>())
                    {
                        if (l == null || !l.enabled) continue;
                        var path = PathOf(l.transform).ToLowerInvariant();
                        /* 0.1.224 : aussi les lampes autour du pas de tir (neons des murs, plafond), a moins de 30 m du stand */
                        if (!path.Contains("shooting_range") && (range == null || Vector3.Distance(l.transform.position, range.transform.position) > 45f)) continue;
                        if (path.Contains("hideoutposter") || path.Contains("trainingday")) continue;   // nos lumieres d'affiches restent
                        if (l.GetComponentInParent<EFT.Player>() != null) continue;   /* 0.1.224 : jamais la lampe de ton arme ni tes NVG */
                        l.enabled = false; nightOff.Add(l); if (names.Count < 12) names.Add(l.name + " (" + l.type + ")");
                    }
                    nightMats.Clear(); var glow = new System.Collections.Generic.List<string>();
                    foreach (var r in FindObjectsOfType<Renderer>())
                    {
                        if (r == null || !r.enabled) continue;
                        var path = PathOf(r.transform).ToLowerInvariant();
                        if ((!path.Contains("shooting_range") && (range == null || Vector3.Distance(r.bounds.center, range.transform.position) > 30f)) || path.Contains("hideoutposter") || path.Contains("monitor") || path.Contains("laptop_screen") || path.Contains("trainingday") || r.GetComponentInParent<EFT.Player>() != null) continue;   // pas les teles ni nos affiches
                        var ms = r.sharedMaterials; bool any = false;
                        for (int i = 0; i < ms.Length; i++) if (Glows(ms[i])) { any = true; break; }
                        if (!any) continue;
                        var dark = new Material[ms.Length];
                        for (int i = 0; i < ms.Length; i++) dark[i] = Glows(ms[i]) ? Dark(ms[i]) : ms[i];
                        nightMats.Add(new System.Collections.Generic.KeyValuePair<Renderer, Material[]>(r, ms)); r.sharedMaterials = dark;
                        if (glow.Count < 15) glow.Add(r.name + " [" + ms.First(Glows).shader.name + "]");
                    }
                    ambSaved = RenderSettings.ambientIntensity; ambCol = RenderSettings.ambientLight; RenderSettings.ambientIntensity = Mathf.Max(0.12f, ambSaved * 0.12f); RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.11f);   /* 0.1.235 : un filet de lumiere : murs a 2 % restent noirs, les cartons se devinent et ressortent aux NVG */ fogSaved = RenderSettings.fogColor; RenderSettings.fogColor = Color.black;   /* 0.1.231 : noir total, brouillard noir */   /* 0.1.224 : lumiere d ambiance quasi coupee */
                    /* 0.1.229 : murs, sol, plafond assombris (leur lumiere est peinte dans les textures) */
                    try
                    {
                        nightDim.Clear(); var mpb = new MaterialPropertyBlock();
                        foreach (var r in FindObjectsOfType<Renderer>())
                        {
                            if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                            if (Vector3.Distance(r.bounds.center, range.transform.position) > 60f) continue;
                            var pth = PathOf(r.transform).ToLowerInvariant();
                            if (pth.Contains("trainingday") || pth.Contains("monitor") || pth.Contains("laptop_screen") || pth.Contains("hideoutposter") || r.GetComponentInParent<EFT.Player>() != null) continue;
                            var m0 = r.sharedMaterial; if (m0 == null || !m0.HasProperty("_Color")) continue;
                            nightDim.Add(r);
                        }
                        nvgWas = NvgOn(); Dim(nvgWas);
                        PostersPlugin.Log.LogInfo("[nuit] murs assombris : " + nightDim.Count + " objet(s)");
                    }
                    catch (Exception ex) { PostersPlugin.Log.LogWarning("[nuit] murs : " + ex.Message); }
                    /* 0.1.261 : teles et PC portable restent allumes dans le noir : leur image passe en materiau non eclaire le temps de la nuit */
                    try
                    {
                        int ns = 0; var ush = Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
                        foreach (var r in tvs.SelectMany(x => x.screens))
                        {
                            if (r == null || ush == null) continue; var ms = r.sharedMaterials; var nm = new Material[ms.Length]; bool any = false;
                            for (int k = 0; k < ms.Length; k++)
                            {
                                var m0 = ms[k]; Texture tx = null; if (m0 != null) foreach (var pn in m0.GetTexturePropertyNames()) { var tt = m0.GetTexture(pn); if (tt is RenderTexture) { tx = tt; break; } }
                                if (tx == null) { nm[k] = m0; continue; }
                                var um = new Material(ush) { name = "ecran (nuit)", mainTexture = tx }; um.color = Color.white; nm[k] = um; any = true;
                            }
                            if (!any) continue; litScreens.Add(new System.Collections.Generic.KeyValuePair<Renderer, Material[]>(r, ms)); r.sharedMaterials = nm; ns++;
                        }
                        PostersPlugin.Log.LogInfo("[nuit] ecrans allumes : " + ns + " (shader " + (ush != null ? ush.name : "introuvable") + ")");
                    }
                    catch (Exception ex) { PostersPlugin.Log.LogWarning("[nuit] ecrans : " + ex.Message); }
                    nightOn = true;
                    PostersPlugin.Log.LogInfo("[nuit] stand eteint : " + nightOff.Count + " lampe(s) : " + string.Join(", ", names.ToArray()));
                    PostersPlugin.Log.LogInfo("[nuit] lueurs eteintes : " + nightMats.Count + " objet(s) : " + string.Join(", ", glow.ToArray()));
                }
                else if (want)
                {
                    // le jeu peut rallumer (generateur) : on les garde eteintes
                    foreach (var l in nightOff) if (l != null && l.enabled) l.enabled = false;
                }
                else if (nightOn)
                {
                    foreach (var l in nightOff) if (l != null) l.enabled = true;
                    foreach (var kv in nightMats) if (kv.Key != null) { foreach (var dm in kv.Key.sharedMaterials) if (dm != null && dm.name.EndsWith(" (nuit)")) Destroy(dm); kv.Key.sharedMaterials = kv.Value; }
                    foreach (var r in nightDim) if (r != null) r.SetPropertyBlock(null); nightDim.Clear(); foreach (var kv in litScreens) if (kv.Key != null) { foreach (var dm in kv.Key.sharedMaterials) if (dm != null && dm.name == "ecran (nuit)") Destroy(dm); kv.Key.sharedMaterials = kv.Value; } litScreens.Clear();
                    nightMats.Clear(); if (ambSaved >= 0f) { RenderSettings.ambientIntensity = ambSaved; RenderSettings.ambientLight = ambCol; RenderSettings.fogColor = fogSaved; ambSaved = -1f; }
                    PostersPlugin.Log.LogInfo("[nuit] stand rallume : " + nightOff.Count + " lampe(s)");
                    nightOff.Clear(); nightOn = false;
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[nuit] " + e.Message); }
        }
        static readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Renderer, Material[]>> litScreens = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Renderer, Material[]>>();
        class Tv { public RenderTexture rt; public int w0, h0; public bool hi; public System.Collections.Generic.List<Renderer> screens = new System.Collections.Generic.List<Renderer>(); }
        static readonly System.Collections.Generic.List<Tv> tvs = new System.Collections.Generic.List<Tv>();
        float sharpNext; bool distLogged;
        void Sharp() { }   /* resolution des teles fixe (ancien reglage retire) */
        bool wasOut; float lostNext;
        void Update()
        {
            // touche F6 (RangeTV tourne toujours dans la planque)
            try
            {
                var k = cOpenKey != null ? cOpenKey.Value : new BepInEx.Configuration.KeyboardShortcut(KeyCode.F6);
                if (k.MainKey != KeyCode.None && Input.GetKeyDown(k.MainKey) && k.Modifiers.All(Input.GetKey)) RangeDay.KeyOpen();
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] touche : " + e.Message); }
            try { TDHint.Tick(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[rappel] " + e.Message); }
            try { TDPoppers.Tick(range); } catch (Exception e) { PostersPlugin.Log.LogWarning("[poppers] " + e.Message); }
            try { TDSwitch.Tick(range); } catch (Exception e) { PostersPlugin.Log.LogWarning("[interrupteur] " + e.Message); }
            // en raid : rien du tout (avant, un FindObjectOfType toutes les 3 s coutait des perfs)
            bool hid = false; try { hid = Comfort.Common.Singleton<EFT.GameWorld>.Instantiated && Comfort.Common.Singleton<EFT.GameWorld>.Instance is HideoutGameWorld; } catch { }
            if (!hid) { nightOn = false; wasOut = true; return; }
            if (wasOut) { wasOut = false; seen.Clear(); tvs.Clear(); range = null; next = Time.unscaledTime + 2f; PostersPlugin.Log.LogInfo("[tv] retour de raid : teles rebranchees"); }
            // 1.1.23 : ecran du PC seulement dans la planque (en raid, sa recherche toutes les 2 s faisait une micro-saccade)
            try { TDLaptop.Tick(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[pc] " + e.Message); }
            if (range == null) nightOn = false; else { Night(); Sharp(); if (tvs.Count >= 3) RangeDay.Ensure(tvs.SelectMany(x => x.screens).Where(x => x != null).ToList()); StandTargets.Tick(range, nightOn); }   // 0.1.88 : cartons sur les cibles du fond
            // stand ameliore (niveau 2 -> 3) : les teles sont remplacees, on rebranche les nouvelles
            if (tvs.Count > 0 && Time.unscaledTime > lostNext) { lostNext = Time.unscaledTime + 2f; if (tvs.Any(x => x.screens.Any(r => r == null || !r.gameObject.activeInHierarchy))) { seen.Clear(); tvs.Clear(); range = null; next = 0f; PostersPlugin.Log.LogInfo("[tv] stand modifie : teles rebranchees"); } }
            // les 3 teles sont branchees et le stand existe toujours : plus aucun scan (le scan toutes les 3 s faisait un a-coup)
            if (range != null && seen.Count >= 3) return;
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 3f;
            try
            {
                // seulement dans la planque, quand le stand de tir existe (jamais en raid)
                if (range == null) range = FindObjectOfType<EFT.Hideout.ShootingRange.PaperTargetControl>();
                if (range == null) return;
                var swT = System.Diagnostics.Stopwatch.StartNew(); int n0 = seen.Count;
                try {
                // cameras actives OU desactivees (une camera qui rend a la demande n'est pas dans Camera.allCameras)
                foreach (var cam in Resources.FindObjectsOfTypeAll<Camera>())
                {
                    if (cam == null || !cam.gameObject.scene.IsValid() || !cam.gameObject.activeInHierarchy) continue;
                    var rt = cam.targetTexture; if (rt == null) continue;
                    // jamais la lunette ni rien de ce que porte le joueur
                    if (cam.GetComponentInParent<EFT.Player>() != null) continue;
                    var lowp = PathOf(cam.transform).ToLowerInvariant();
                    if (lowp.Contains("weapon") || lowp.Contains("optic") || lowp.Contains("scope") || lowp.Contains("player")) continue;
                    // uniquement les cameras du stand de tir (12_shooting_range/.../target_monitors/cameras/0X_camera_target), pas la camera de securite
                    if (!lowp.Contains("shooting_range") && !lowp.Contains("target_monitors")) continue;
                    if (!seen.Add(rt.GetInstanceID())) continue;
                    var comps = string.Join(",", cam.GetComponents<Component>().Select(x => x == null ? "?" : x.GetType().Name).ToArray());
                    PostersPlugin.Log.LogInfo("[tv] camera " + PathOf(cam.transform) + " enabled=" + cam.enabled + " -> " + rt.name + " " + rt.width + "x" + rt.height + " [" + comps + "]");
                    // les ecrans qui affichent cette image
                    var screens = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Renderer, int>>();
                    foreach (var r in FindObjectsOfType<Renderer>())
                    {
                        var ms = r.sharedMaterials;
                        for (int k = 0; k < ms.Length; k++)
                        {
                            var m = ms[k]; if (m == null) continue;
                            foreach (var pn in m.GetTexturePropertyNames()) if (m.GetTexture(pn) == rt) { screens.Add(new System.Collections.Generic.KeyValuePair<Renderer, int>(r, k)); PostersPlugin.Log.LogInfo("[tv]   ecran " + PathOf(r.transform) + " mat=" + m.name + " shader=" + m.shader.name + " prop=" + pn); break; }
                        }
                    }
                    if (screens.Count == 0) continue;   // pas une tele : on ne touche a rien
                    SpotterScope.Register(cam);
                    /* 0.1.205 : l'image de la camera (1024x512, 2:1) etait ecrasee en largeur sur l'ecran de la tele : on cale le format de la camera sur l'ecran */
                    if (lowp.Contains("target_monitors")) try
                    {
                        var sr0 = screens[0].Key; var mf0 = sr0.GetComponent<MeshFilter>();
                        if (mf0 != null && mf0.sharedMesh != null)
                        {
                            var mesh = mf0.sharedMesh; var bs = Vector3.Scale(mesh.bounds.size, sr0.transform.lossyScale); var dims = new[] { Mathf.Abs(bs.x), Mathf.Abs(bs.y), Mathf.Abs(bs.z) }; System.Array.Sort(dims);
                            float sw = dims[2], sh = dims[1];   /* les 2 plus grandes dimensions de l'ecran : largeur, hauteur */
                            var uv = mesh.uv; float u0 = 1, u1 = 0, v0 = 1, v1 = 0; foreach (var q in uv) { u0 = Mathf.Min(u0, q.x); u1 = Mathf.Max(u1, q.x); v0 = Mathf.Min(v0, q.y); v1 = Mathf.Max(v1, q.y); }
                            float uw = Mathf.Max(0.01f, u1 - u0), vh = Mathf.Max(0.01f, v1 - v0);
                            float a = sw / Mathf.Max(0.001f, sh) * vh / uw;
                            var sp = cam.GetComponent<SpotterScope>(); if (sp != null && a > 0.3f && a < 4f) sp.fixAspect = a;
                            PostersPlugin.Log.LogInfo("[tv]   format : ecran " + sw.ToString("0.000") + " x " + sh.ToString("0.000") + " m, uv " + uw.ToString("0.00") + " x " + vh.ToString("0.00") + ", camera " + cam.aspect.ToString("0.00") + " -> " + a.ToString("0.00"));
                        }
                    }
                    catch (Exception e) { PostersPlugin.Log.LogWarning("[tv] format : " + e.Message); }
                    // haute resolution seulement quand le joueur est au stand (sinon 3 cameras en 2048 tournent pour rien et ca rame en entrant dans la planque)
                    tvs.RemoveAll(x => x.rt == null);
                    var tv = new Tv { rt = rt, w0 = rt.width, h0 = rt.height };
                    foreach (var kv in screens) if (kv.Key != null) tv.screens.Add(kv.Key);
                    tvs.Add(tv);
                    PostersPlugin.Log.LogInfo("[tv]   resolution d'origine " + rt.width + "x" + rt.height + " (haute resolution seulement pres du stand)");
                    {
                        // le noir et blanc + les lignes viennent d'un effet de la camera (CC_AnalogTV), pas de l'ecran : on le garde sous la main pour le couper / remettre en direct
                        int n = 0;
                        foreach (var b in cam.GetComponents<Behaviour>())
                        {
                            if (b == null || b is Camera) continue;
                            var tn = b.GetType().Name;
                            if (tn.IndexOf("AnalogTV", StringComparison.OrdinalIgnoreCase) >= 0 || tn.IndexOf("Grayscale", StringComparison.OrdinalIgnoreCase) >= 0 || tn.IndexOf("Noise", StringComparison.OrdinalIgnoreCase) >= 0)
                            { tvFx.RemoveAll(x => x == null); if (!tvFx.Contains(b)) tvFx.Add(b); n++; }
                        }
                        ApplyClean();
                        PostersPlugin.Log.LogInfo("[tv]   effet tele (" + n + ") : " + (cClean == null || cClean.Value ? "coupe, image en couleur sans lignes" : "garde, noir et blanc d'origine"));
                    }
                }
                } finally { PostersPlugin.Log.LogInfo("[perf] recherche des teles : " + swT.ElapsedMilliseconds + " ms (" + (seen.Count - n0) + " camera(s) branchee(s))"); }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[tv] " + e.Message); }
        }
    }

    // longue-vue : une camera des teles du stand pivote et zoome sur l'affiche touchee (on voit les vrais trous)
    public class SpotterScope : MonoBehaviour
    {
        internal static BepInEx.Configuration.ConfigEntry<bool> cOn;
        internal static BepInEx.Configuration.ConfigEntry<float> cHold, cZoomCm;
        static readonly System.Collections.Generic.List<SpotterScope> cams = new System.Collections.Generic.List<SpotterScope>();
        static int next; internal static Vector3 ShotDir;
        Camera cam; Quaternion homeRot; float homeFov; Transform target; float last; float blend; Quaternion fromRot; float fromFov;
        internal static void Register(Camera c)
        {
            if (c == null || c.GetComponent<SpotterScope>() != null) return;
            var s = c.gameObject.AddComponent<SpotterScope>(); s.cam = c; s.homeRot = c.transform.rotation; s.homeFov = c.fieldOfView;
            cams.Add(s); AmmoCard.Warm();
            PostersPlugin.Log.LogInfo("[longue-vue] camera prete : " + c.name + " (fov " + c.fieldOfView.ToString("0.#") + ")");
        }
        static Vector3 Center(Transform t, out float size)
        {
            var mr = t.GetComponent<Renderer>(); size = 0.6f;
            if (mr == null) return t.position;
            var b = mr.bounds; size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); return b.center;
        }
        static bool Sees(Camera c, Transform t)
        {
            float sz; var p = Center(t, out sz); var o = c.transform.position; var d = p - o; float dist = d.magnitude;
            if (dist < 0.3f || dist > 80f) return false;
            RaycastHit h;
            // rien entre la camera et l'affiche (l'affiche elle-meme n'a pas de collider : on tolere le support juste derriere)
            if (Physics.Raycast(o, d / dist, out h, dist - 0.15f, ~0, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }
        Vector3 hitLocal; bool hasHit;
        // 0.1.117 : fiche munition preparee au chargement (son premier rendu coutait ~95 ms au premier tir)
        internal static void WarmBanners()
        {
            try { var sw = System.Diagnostics.Stopwatch.StartNew(); int n = 0; cams.RemoveAll(x => x == null || x.cam == null); foreach (var s in cams) if (s.banner == null) { s.banner = AmmoCard.Render(null); n++; } PostersPlugin.Log.LogInfo("[longue-vue] fiches munition preparees : " + n + " (" + sw.ElapsedMilliseconds + " ms, au chargement)"); }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[longue-vue] preparation : " + e.Message); }
        }
        internal static void Focus(GameObject poster) { Focus(poster, Vector3.zero, false); }
        internal static void Focus(GameObject poster, Vector3 hitWorld) { Focus(poster, hitWorld, true); }
        static void Focus(GameObject poster, Vector3 hitWorld, bool withHit)
        {
            if (cOn != null && !cOn.Value) return;
            cams.RemoveAll(x => x == null || x.cam == null);
            if (poster == null || cams.Count == 0) return;
            var t = poster.transform;
            // une tele suit deja cette affiche : on prolonge
            foreach (var s in cams) if (s.target == t) { s.last = Time.time; if (withHit) { s.hitLocal = t.InverseTransformPoint(hitWorld); s.hasHit = true; s.banner = AmmoCard.Render(s.banner); } return; }
            // sinon la tele qui voit l'affiche le plus DE FACE (jamais de profil), de preference une tele libre
            float dummy; var center = Center(t, out dummy);
            var front = -t.forward;   // l'affiche regarde vers -forward (cote image)
            SpotterScope best = null; float bestScore = -9f;
            foreach (var s in cams)
            {
                var toCam = (s.cam.transform.position - center).normalized;
                float face = Mathf.Abs(Vector3.Dot(front, toCam));   // 1 = pile en face, 0 = de profil
                if (face < 0.6f) continue;                           // plus de ~53 degres : vue trop rasante
                // la tele doit etre du cote du tireur (cote image) : jamais de dos, sinon elle filme l'envers de la cible
                // test geometrique : la tele et le joueur du meme cote du plan de l'affiche
                var me = Camera.main;
                if (me != null)
                {
                    float sc = Vector3.Dot(t.forward, s.cam.transform.position - center), sp = Vector3.Dot(t.forward, me.transform.position - center);
                    if (sc * sp < 0f) { PostersPlugin.Log.LogInfo("[longue-vue] " + s.cam.name + " ignoree : elle voit l'affiche de dos (tele " + sc.ToString("0.00") + " / joueur " + sp.ToString("0.00") + ")"); continue; }
                }
                if (!Sees(s.cam, t)) continue;
                float score = face - (s.target != null ? 0.25f : 0f) - (Time.time - s.last < 3f && s.target != null ? 0.5f : 0f);
                if (score > bestScore) { bestScore = score; best = s; }
            }
            if (best != null)
            {
                best.fromRot = best.cam.transform.rotation; best.fromFov = best.cam.fieldOfView; best.blend = 0f; best.target = t; best.last = Time.time; best.logged = false; best.hasHit = withHit; if (withHit) { best.hitLocal = t.InverseTransformPoint(hitWorld); best.banner = AmmoCard.Render(best.banner); }
                PostersPlugin.Log.LogInfo("[longue-vue] " + best.cam.name + " -> " + poster.name + " (face " + (bestScore).ToString("0.00") + ")");
                return;
            }
            PostersPlugin.Log.LogInfo("[longue-vue] aucune tele ne voit cette affiche");
        }
        float weight; Quaternion gameRot; float gameFov; bool applied; static bool hooked; internal bool logged;
        void LateUpdate()
        {
            if (cam == null) return;
            float hold = cHold != null ? cHold.Value : 30f;
            if (target != null && (Time.time - last > hold || (cOn != null && !cOn.Value))) target = null;
            weight = Mathf.MoveTowards(weight, target != null ? 1f : 0f, Time.deltaTime * 5f);   // 0,2 s pour zoomer / dezoomer
            if (!hooked)
            {
                hooked = true;
                // juste avant le rendu de la tele : on vise l'affiche ; juste apres : on rend la camera au jeu
                Camera.onPreCull += c => { if (c == null) return; var s2 = c.GetComponent<SpotterScope>(); if (s2 != null) s2.Apply(); };
                Camera.onPostRender += c => { if (c == null) return; var s2 = c.GetComponent<SpotterScope>(); if (s2 != null) s2.Restore(); };
            }
        }
        internal float fixAspect;   /* 0.1.205 : format de l ecran de la tele */
        void Apply()
        {
            applied = false;
            if (fixAspect > 0f && cam != null && Mathf.Abs(cam.aspect - fixAspect) > 0.001f) cam.aspect = fixAspect;
            if (weight <= 0.001f || cam == null) return;
            gameRot = cam.transform.rotation; gameFov = cam.fieldOfView; applied = true;
            var t = target != null ? target : lastTarget; if (t == null) { applied = false; return; }
            float sz; var p = Center(t, out sz);
            if (hasHit && t == target) p = t.TransformPoint(hitLocal);   // gros plan sur le dernier impact
            var d = p - cam.transform.position; float dist = Mathf.Max(0.3f, d.magnitude);
            var wantRot = Quaternion.LookRotation(d, Vector3.up);
            // vraie taille de l'affiche (largeur x hauteur), pas sa boite englobante : elle remplit la hauteur de l'ecran
            float pw = sz, ph = sz; var mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) { var bs = mf.sharedMesh.bounds.size; var ls = t.lossyScale; pw = Mathf.Abs(bs.x * ls.x); ph = Mathf.Abs(bs.y * ls.y); }
            float aspect = Mathf.Max(0.5f, cam.aspect);
            float half = hasHit ? (cZoomCm != null ? cZoomCm.Value : 25f) * 0.005f : Mathf.Max(ph * 0.5f, pw * 0.5f / aspect) * 1.04f;   // hauteur visible : 25 cm autour du trou
            float wantFov = Mathf.Clamp(2f * Mathf.Atan2(half, dist) * Mathf.Rad2Deg, 1.5f, gameFov);
            float k = weight * weight * (3f - 2f * weight);
            cam.transform.rotation = Quaternion.Slerp(gameRot, wantRot, k);
            cam.fieldOfView = Mathf.Lerp(gameFov, wantFov, k);
            if (!logged && k > 0.99f) { logged = true; PostersPlugin.Log.LogInfo("[longue-vue] " + cam.name + " zoome sur " + t.name + " (fov " + gameFov.ToString("0") + " -> " + wantFov.ToString("0.0") + ")"); }
        }
        internal RenderTexture banner;
        void Restore()
        {
            if (!applied || cam == null) return;
            cam.transform.rotation = gameRot; cam.fieldOfView = gameFov; applied = false;
            // fiche munition en bas de l'image, seulement une fois le zoom fini
            if (banner != null && hasHit && target != null && weight > 0.95f && (AmmoCard.cOn == null || AmmoCard.cOn.Value)) AmmoCard.Draw(banner, cam);
        }
        Transform lastTarget;
        void Update() { if (target != null) lastTarget = target; }
    }

    // fiche munition : un bandeau (nom de la balle, penetration, degats, distance) dessine en bas de l'image de la tele
    internal static class AmmoCard
    {
        internal static BepInEx.Configuration.ConfigEntry<bool> cOn;
        internal static string LastName = "?"; internal static int LastPen = -1, LastDmg = -1, LastProj = 1; internal static float LastDist, LastDiam = -1f; internal static string LastCal = "";
        static System.Reflection.MethodInfo loc; static bool locTried;
        // traduction du jeu (nom de la balle dans la langue du joueur), trouvee une fois par reflexion
        internal static void Warm()
        {
            if (locTried) return; locTried = true;
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                System.Type[] ts; try { ts = typeof(EFT.Player).Assembly.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { ts = e.Types.Where(x => x != null).ToArray(); }
                foreach (var t in ts)
                {
                    if (!(t.IsAbstract && t.IsSealed)) continue;
                    foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    {
                        if (m.Name != "Localized" || m.ReturnType != typeof(string)) continue;
                        var ps = m.GetParameters(); if (ps.Length == 0 || ps[0].ParameterType != typeof(string)) continue;
                        bool ok = true; for (int i = 1; i < ps.Length; i++) if (!ps[i].IsOptional) ok = false;
                        if (ok && (loc == null || ps.Length < loc.GetParameters().Length)) loc = m;
                    }
                }
                PostersPlugin.Log.LogInfo("[fiche] traduction du jeu : " + (loc != null ? loc.DeclaringType.Name + "." + loc.Name : "introuvable") + " (" + sw.ElapsedMilliseconds + " ms)");
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[fiche] traduction : " + e.Message); }
        }
        internal static string Loc(string key)
        {
            if (string.IsNullOrEmpty(key)) return "?";
            try
            {
                Warm(); if (loc == null) return key;
                var ps = loc.GetParameters(); var args = new object[ps.Length]; args[0] = key;
                for (int i = 1; i < ps.Length; i++) args[i] = ps[i].DefaultValue == DBNull.Value ? null : ps[i].DefaultValue;
                var r = loc.Invoke(null, args) as string; return string.IsNullOrEmpty(r) ? key : r;
            }
            catch { return key; }
        }
        static GameObject root; static Camera bcam; static TextMeshPro tx;
        const int W = 1024, H = 128;
        static bool Ensure()
        {
            if (bcam != null && tx != null) return true;
            try
            {
                if (root != null) UnityEngine.Object.Destroy(root);
                root = new GameObject("TrainingDay_AmmoCard"); UnityEngine.Object.DontDestroyOnLoad(root);
                root.transform.position = new Vector3(0f, -5000f, 0f);
                bcam = root.AddComponent<Camera>(); bcam.enabled = false; bcam.orthographic = true; bcam.orthographicSize = 0.5f;
                bcam.nearClipPlane = 0.01f; bcam.farClipPlane = 3f; bcam.clearFlags = CameraClearFlags.SolidColor; bcam.backgroundColor = new Color(0.02f, 0.02f, 0.025f, 0.78f);
                bcam.allowHDR = false; bcam.allowMSAA = false; bcam.useOcclusionCulling = false;
                var tgo = new GameObject("Text"); tgo.transform.SetParent(root.transform, false); tgo.transform.localPosition = new Vector3(0f, 0f, 1f);
                tx = tgo.AddComponent<TextMeshPro>();
                var f = FreePlace.Bender(); if (f != null) tx.font = f;
                tx.rectTransform.sizeDelta = new Vector2(7.6f, 0.9f);
                tx.alignment = TextAlignmentOptions.Center; tx.enableWordWrapping = false; tx.richText = true;
                tx.enableAutoSizing = true; tx.fontSizeMin = 0.5f; tx.fontSizeMax = 6f; tx.color = new Color(0.92f, 0.91f, 0.86f);
                root.SetActive(false);
                return true;
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[fiche] " + e.Message); return false; }
        }
        // dessine la fiche de la derniere balle dans une petite image, une fois par tir
        internal static RenderTexture Render(RenderTexture rt)
        {
            if (cOn != null && !cOn.Value) return rt;
            try
            {
                if (!Ensure()) return rt;
                if (rt == null) { rt = new RenderTexture(W, H, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "TrainingDay_AmmoCard" }; rt.Create(); }
                string pc = LastPen >= 40 ? "#7BD35A" : LastPen >= 25 ? "#F0A830" : "#E04A3A";
                string dmg = LastDmg < 0 ? "?" : LastProj > 1 ? LastProj + " x " + LastDmg : LastDmg.ToString();
                tx.text = "<b>" + LastName + "</b>   <color=#8A8A85>|</color>   " + LastDist.ToString("0") + " m\n"
                        + "<color=" + pc + ">PEN " + (LastPen < 0 ? "?" : LastPen.ToString()) + "</color>   <color=#8A8A85>|</color>   DMG " + dmg;
                root.SetActive(true); bcam.targetTexture = rt; bcam.aspect = (float)W / H; bcam.Render(); bcam.targetTexture = null; root.SetActive(false);
                PostersPlugin.Log.LogInfo("[fiche] " + LastName + " | " + LastDist.ToString("0") + " m | PEN " + LastPen + " | DMG " + dmg);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[fiche] " + e.Message); if (root != null) root.SetActive(false); }
            return rt;
        }
        // pose la fiche en bas de l'image de la tele (appele juste apres son rendu)
        internal static void Draw(RenderTexture banner, Camera cam)
        {
            try
            {
                var target = RenderTexture.active; if (target == null) target = cam.targetTexture; if (target == null) return;
                float w = target.width, h = target.height, bh = Mathf.Round(h * 0.17f);
                GL.PushMatrix(); GL.LoadPixelMatrix(0, w, h, 0);
                Graphics.DrawTexture(new Rect(0, h - bh, w, bh), banner);
                GL.PopMatrix();
            }
            catch { }
        }
    }

    // ===== RANGE DAY : l'interrupteur du stand (action du jeu « RANGE DAY » avec la touche d'interaction) =====
    internal static class RangeDay
    {
        static bool patched;
        static bool done;
        internal static void Ensure(System.Collections.Generic.List<Renderer> screens)
        {
            if (done) return; done = true;
            try
            {
                Patch();
                /* 0.1.190 : scan de diagnostic de tous les objets de la planque retire (il bloquait le jeu a l'arrivee) */
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] " + e.Message); }
        }
        static void Patch()
        {
            if (patched) return; patched = true;
            try
            {
                // la boite АРСЕНАЛ = RailTargetControl (vitesse / arreter / inspecter / rabattre) : ses actions viennent de InteractionStates(...)
                /* 0.1.191 : plus aucun branchement sur les menus du jeu (Training Day s'ouvre avec F6) */
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] patch : " + e.Message); }
        }
        // 0.1.185 : touche F6 (reglable) : ouvre Training Day dans la zone du stand, meme arme en main
        static BoxCollider zone; static object zoneWorld;
        internal static BoxCollider Zone { get { return zone; } }
        internal static bool InZone(Camera cam)
        {
            if (cam == null) return false;
            // 1.1.25 : une seule recherche par entree dans la planque (avant : toutes les 5 s = micro-saccades sans stand de tir)
            object w = null; try { w = Comfort.Common.Singleton<EFT.GameWorld>.Instantiated ? (object)Comfort.Common.Singleton<EFT.GameWorld>.Instance : null; } catch { }
            if (zone == null && w != null && !ReferenceEquals(w, zoneWorld))
            {
                zoneWorld = w;
                foreach (var t in UnityEngine.Object.FindObjectsOfType<EFT.Hideout.ShootingRange.ShootingAreaTrigger>()) { var bc = t.GetComponent<BoxCollider>(); if (bc != null) { zone = bc; break; } }
                PostersPlugin.Log.LogInfo("[range day] zone du stand : " + (zone != null ? zone.bounds.size.ToString("F1") : "introuvable"));
            }
            if (zone == null) return false;
            var b = zone.bounds; b.Expand(new Vector3(2f, 4f, 2f)); return b.Contains(cam.transform.position);
        }
        internal static void KeyOpen()
        {
            bool hid = false; try { hid = Comfort.Common.Singleton<EFT.GameWorld>.Instantiated && Comfort.Common.Singleton<EFT.GameWorld>.Instance is HideoutGameWorld; } catch { }
            if (hid && TD.Me != null) { TD.Me.Close(); PostersPlugin.Log.LogInfo("[range day] touche : fermeture de la fenetre"); return; }   // 0.1.198 : F6 ouvre ET ferme
            if (!hid || RangeDayUI.IsOpen || RangeGame.Busy) return;
            try { var pl = Comfort.Common.Singleton<EFT.GameWorld>.Instance.MainPlayer; if (pl == null || pl.Transform == null || pl.Transform.position.y < -100f) return; } catch { return; }   // 0.1.197
            var cam = Camera.main; if (cam == null) return;
            bool inside = InZone(cam);
            if (!inside) { PostersPlugin.Log.LogInfo("[range day] touche : hors de la zone du stand"); return; }
            PostersPlugin.Log.LogInfo("[range day] touche : ouverture de la fenetre");
            try { RangeDayUI.Show(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] fenetre : " + e); }
        }
        static void Open()
        {
            PostersPlugin.Log.LogInfo("[range day] interrupteur actionne : ouverture de la fenetre");
            try { RangeDayUI.Show(); } catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] fenetre : " + e); }
        }
    }

    // ===== RANGE DAY : le defi Groupement (decompte, 5 tirs, mesure, medaille, record) =====
    internal static class RangeGame
    {
        enum St { Idle, Count, Run }
        internal static bool Counting { get { return st == St.Count; } }
        internal static bool RunJustStarted { get { return st == St.Count || (st == St.Run && Time.unscaledTime - t0 < 4f); } }   /* 0.1.219 : diagnostic du premier tir */
        static St st = St.Idle; static float t0; static int shots; static bool hitNow, inShot; static GameObject target; static bool incomplete;
        static readonly System.Collections.Generic.List<Vector3> pts = new System.Collections.Generic.List<Vector3>();
        static float distSum; static EFT.InventoryLogic.Weapon weapon;
        static GameObject hud; static TextMeshProUGUI big, small;
        // sauvegarde : TrainingDay.txt ; l'ancien fichier de Hideout Posters est repris une fois s'il existe
        static string File
        {
            get
            {
                var nf = Path.Combine(BepInEx.Paths.ConfigPath, "TrainingDay.txt"); var of = Path.Combine(BepInEx.Paths.ConfigPath, "HideoutPosters_rangeday.txt");
                try { if (!System.IO.File.Exists(nf) && System.IO.File.Exists(of)) { System.IO.File.Copy(of, nf); PostersPlugin.Log.LogInfo("[sauvegarde] progression reprise depuis HideoutPosters_rangeday.txt"); } } catch { }
                return nf;
            }
        }
        // records : id d'arme -> (nom, MOA)
        static System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<string, float>> recs;
        static void LoadRecs()
        {
            if (recs != null) return; recs = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<string, float>>();
            try
            {
                if (System.IO.File.Exists(File)) foreach (var l in System.IO.File.ReadAllLines(File))
                {
                    var a = l.Split('|'); float v; int iv;
                    if (a.Length == 4 && a[0] == "grp" && float.TryParse(a[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) recs["0:" + a[1]] = new System.Collections.Generic.KeyValuePair<string, float>(a[2], v);
                    else if (a.Length == 5 && a[0] == "rec" && float.TryParse(a[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) recs[a[1] + ":" + a[2]] = new System.Collections.Generic.KeyValuePair<string, float>(a[3], v);
                    else if (a.Length == 2 && a[0] == "xp" && int.TryParse(a[1], out iv)) xp = iv;
                    else if (a.Length == 3 && a[0] == "cap" && int.TryParse(a[2], out iv)) { capDay = a[1]; capXp = iv; }
                    else if (a.Length == 2 && a[0] == "ach" && int.TryParse(a[1], out iv)) ach.Add(iv);
                    else if (a.Length == 2 && a[0] == "night" && int.TryParse(a[1], out iv)) nightWins = iv;
                    else if (a.Length == 3 && a[0] == "streak" && int.TryParse(a[2], out iv)) { streakDay = a[1]; streak = iv; }
                    else if (a.Length == 2 && a[0] == "crate" && int.TryParse(a[1], out iv)) crateGot = iv;   /* 0.1.203 */
                    else if (a.Length == 3 && a[0] == "mst" && int.TryParse(a[2], out iv)) mastery[a[1]] = iv;
                    else if (a.Length >= 2 && a[0] == "gold") goldSet.Add(string.Join("|", a.Skip(1).ToArray()));
                    else if (a.Length == 4 && a[0] == "day" && int.TryParse(a[2], out iv)) { if (a[1] == DateTime.Now.ToString("yyyy-MM-dd")) { dayKeyDone = a[1]; doneToday[iv] = a[3]; } }
                    else if (a.Length == 2 && a[0] == "cartons") cartonsReset = true;
                    else if (a.Length == 4 && a[0] == "dayv" && int.TryParse(a[2], out iv)) { float dv; if (a[1] == DateTime.Now.ToString("yyyy-MM-dd") && float.TryParse(a[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv)) doneVal[iv] = dv; }
                }
            }
            catch { }
            if (xp < 0) xp = 0;
            if (!cartonsReset) { int n0 = recs.Count; recs.Clear(); cartonsReset = true; TDShots.Wipe(); SaveRecs(); PostersPlugin.Log.LogInfo("[range day] records remis a zero pour les nouveaux cartons (" + n0 + " record(s) effaces)"); }   // 0.1.112
        }
        static bool cartonsReset;
        static void SaveRecs()
        {
            try { System.IO.File.WriteAllLines(File, new[] { "xp|" + Math.Max(0, xp), "cap|" + capDay + "|" + capXp, "cartons|1" }.Concat(goldSet.Select(g => "gold|" + g)).Concat(mastery.Select(kv => "mst|" + kv.Key + "|" + kv.Value)).Concat(new[] { "streak|" + streakDay + "|" + streak, "crate|" + crateGot, "night|" + nightWins }).Concat(ach.Select(x => "ach|" + x)).Concat(doneToday.Select(kv => "day|" + dayKeyDone + "|" + kv.Key + "|" + kv.Value)).Concat(doneVal.Select(kv => "dayv|" + dayKeyDone + "|" + kv.Key + "|" + kv.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))).Concat(recs.Select(kv => { var i = kv.Key.IndexOf(':'); return "rec|" + kv.Key.Substring(0, i) + "|" + kv.Key.Substring(i + 1) + "|" + kv.Value.Key.Replace("|", "/") + "|" + kv.Value.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); })).ToArray()); } catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] records : " + e.Message); }
        }
        // ---------- progression : XP, rangs (100), grades (25 x 4 niveaux) ----------
        static int xp = -1; static string capDay = ""; static int capXp;
        internal static readonly string[] Common = { "Scav", "Scav tireur d'élite", "Cultiste", "Garde de boss", "Raider", "Rogue", "Prêtre cultiste" };
        internal static readonly string[] Bear = { "Soldat", "Efreïtor", "Sergent subalterne", "Sergent", "Sergent-chef", "Starchina", "Praporchtchik", "Praporchtchik-chef", "Sous-lieutenant", "Lieutenant", "Lieutenant-chef", "Capitaine", "Major", "Lieutenant-colonel", "Colonel", "Général-major", "Général-colonel", "Maréchal" };
        internal static readonly string[] Usec = { "Private", "Private First Class", "Specialist", "Corporal", "Sergeant", "Staff Sergeant", "Sergeant First Class", "Master Sergeant", "Sergeant Major", "Warrant Officer", "Second Lieutenant", "First Lieutenant", "Captain", "Major", "Lieutenant Colonel", "Colonel", "Brigadier General", "General" };
        internal static int Need(int rank) { return 500 + 50 * (rank - 1); }      // XP pour passer de rank a rank+1
        internal static int Xp() { LoadRecs(); return Math.Max(0, xp); }
        internal static int Rank() { int r = 1, x = Xp(); while (r < 100 && x >= Need(r)) { x -= Need(r); r++; } return r; }
        internal static int Into() { int r = 1, x = Xp(); while (r < 100 && x >= Need(r)) { x -= Need(r); r++; } return x; }
        internal static float Frac() { int r = Rank(); return r >= 100 ? 1f : Mathf.Clamp01(Into() / (float)Need(r)); }
        internal static bool IsUsec()
        {
            try { var gw = Comfort.Common.Singleton<EFT.GameWorld>.Instance; var pl = gw != null ? gw.MainPlayer : null; return pl != null && pl.Side == EFT.EPlayerSide.Usec; } catch { return false; }
        }
        internal static string GradeName()
        {
            int r = Rank(), g = (r - 1) / 4, lv = (r - 1) % 4; string[] roman = { "I", "II", "III", "IV" };
            string n = g < Common.Length ? Common[g] : (IsUsec() ? Usec : Bear)[Math.Min(17, g - Common.Length)];
            return n.ToUpperInvariant() + "  " + roman[lv];
        }
        internal static void RankReward(int rk, out string txt, out Color c)
        {
            if (rk >= 100) { txt = "Épique"; c = new Color(0.76f, 0.64f, 0.96f); return; }   // 1.1.16 : le rang 100 donne un objet epique (plus de legendaire)
            if ((rk - 1) % 4 == 0) { int g = (rk - 1) / 4; var all = Common.Concat((IsUsec() ? Usec : Bear).Take(18)).ToArray(); txt = "Épique · " + (g < all.Length ? all[g] : ""); c = new Color(0.76f, 0.64f, 0.96f); return; }
            if (rk % 10 == 0) { txt = "?"; c = new Color(0.73f, 0.64f, 0.92f); return; }
            txt = "Commun"; c = new Color(0.62f, 0.89f, 0.69f);   // 1.1.16 : le jeu donne un commun (plus de peu commun)
        }
        internal static string DoneLine() { var l = Today(); int n = 0; for (int i = 0; i < l.Count; i++) if (DoneMedal(i) != null) n++; return n + " / " + l.Count; }
        internal static string XpLine() { int r = Rank(); return r >= 100 ? "RANG MAXIMUM" : Into() + " / " + Need(r) + " XP vers le rang " + (r + 1); }
        static int missN; static float voiceAt, railNext; static bool railMoving; static EFT.Hideout.ShootingRange.RailTargetControl railCtl;
        // cibles mobiles (designation) : on pilote le rail du jeu, ca roule quelques secondes puis ca s'arrete
        static void Rail(string what)
        {
            try
            {
                if (railCtl == null) railCtl = UnityEngine.Object.FindObjectOfType<EFT.Hideout.ShootingRange.RailTargetControl>(); if (railCtl == null) return;
                var t = typeof(EFT.Hideout.ShootingRange.RailTargetControl); var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                if (what == "Shooting") { var e = t.GetMethod("TurnOnEnergy", fl); if (e != null) e.Invoke(railCtl, null); }
                var m = t.GetMethod(what, fl); if (m != null) m.Invoke(railCtl, null);
                PostersPlugin.Log.LogInfo("[range day] rail : " + what);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] rail : " + e.Message); }
        }
        // voix du jeu (celle de ton perso) : annonces de la designation et petite moquerie quand tu te trompes
        static void Voice(EPhraseTrigger tr, bool taunt)
        {
            try { if (taunt && Time.unscaledTime - voiceAt < 2.5f) return; var gw = Comfort.Common.Singleton<EFT.GameWorld>.Instance; var pl = gw != null ? gw.MainPlayer : null; if (pl == null) return; voiceAt = Time.unscaledTime; pl.Say(tr, true, 0f, (ETagStatus)0, 100, false); }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] voix : " + e.Message); }
        }
        static float xpMul = 1f;   // bonus de maitrise de l'arme du defi en cours (+3 % par niveau)
        static int AddXp(int amount, bool permanent)
        {
            amount = Mathf.RoundToInt(amount * xpMul);
            LoadRecs(); var today = DateTime.Now.ToString("yyyy-MM-dd");
            if (capDay != today) { capDay = today; capXp = 0; }
            if (permanent) { amount = Math.Min(amount, Math.Max(0, 300 - capXp)); capXp += amount; PostersPlugin.Log.LogInfo("[xp] entrainement : +" + amount + " XP (" + capXp + " / 300 aujourd'hui)"); }
            int before = Rank(); xp = Xp() + amount; SaveRecs(); int after = Rank();
            if (after > before) { Snd(EFT.UI.EUISoundType.QuestFinished); PostersPlugin.Log.LogInfo("[range day] rang " + after + " : " + GradeName()); for (int rk = before + 1; rk <= after; rk++) { if (rk >= 100) SendReward(5, "rang 100"); else if ((rk - 1) % 4 == 0) RangeDayUI.ShowCards(4, "nouveau grade " + GradeName()); else if (rk % 10 == 0) RangeDayUI.ShowCards(4, "rang " + rk + " · surprise"); else SendReward(2, "rang " + rk); } }
            return amount;
        }
        // ---------- les 4 defis permanents ----------
        internal static readonly string[] Names = { "TIR GROUPÉ", "DANS LE MILLE", "TIR RAPIDE", "UNE BALLE, UNE CIBLE", "COUP UNIQUE", "SUR ORDRE", "CHASSE DE NUIT" };
        internal static readonly string[] Quick = { "5 balles dans la même cible, le plus serré possible", "3 balles au plus près du centre de la cible", "Touche 3 cibles différentes le plus vite possible", "10 balles : touche, vise le centre, ne rate pas", "Une seule balle, au plus près du centre", "20 s : tire sur la cible suspendue annoncée (gauche, milieu, droite)", "30 s dans le noir : touche le carton qui s'allume" };
        internal static readonly string[] Kick = { "5 BALLES  ·  15 M MINIMUM", "3 BALLES  ·  15 M MINIMUM", "3 CIBLES  ·  AU PLUS VITE", "10 BALLES  ·  POINTS", "1 BALLE  ·  15 M MINIMUM", "20 SECONDES  ·  RÉFLEXES", "30 SECONDES  ·  NUIT" };
        internal static readonly string[] Desc = {
            "Tire 5 balles sur une même cible : une de tes affiches ou une cible du stand. On mesure l'écart entre tes deux trous les plus éloignés, ramené à la distance (MOA). Une balle à côté rend le tir incomplet.",
            "Tire 3 balles au plus près du centre de la cible. On mesure la distance moyenne de tes trous au centre, ramenée à la distance (MOA). Une balle à côté rend le tir incomplet.",
            "Touche 3 cibles différentes du stand le plus vite possible. Le chrono part à ton premier tir et s'arrête quand la 3e cible est touchée. 15 balles maximum.",
            "10 balles. +10 points par cible touchée, +5 en bonus à moins de 5 cm du centre, −5 par balle à côté. Fais le meilleur score.",
            "Une seule balle, le plus près possible du centre de la cible. Pas le droit à l'erreur : toute la pression est sur un tir.",
            "20 secondes. Tire sur les 3 cibles suspendues au rail. L'écran annonce laquelle : GAUCHE, MILIEU ou DROITE, et elle change toutes les 1,5 s. +10 sur la bonne, −10 sur la mauvaise, −5 à côté.",
            "30 secondes, lumières coupées. Un des 3 cartons du fond s'allume, puis un autre toutes les 1,6 s. +10 sur le carton allumé, −5 sur un carton éteint ou à côté. L'otage reste interdit. Les NVG sont tes amies." };
        internal static readonly string[][] Med = { new[] { "BRONZE  ≤ 16 MOA", "ARGENT  ≤ 9 MOA", "OR  ≤ 4 MOA", "PLATINE  ≤ 3 MOA" }, new[] { "BRONZE  ≤ 15 MOA", "ARGENT  ≤ 8 MOA", "OR  ≤ 3,5 MOA", "PLATINE  ≤ 2,6 MOA" }, new[] { "BRONZE  ≤ 6 s", "ARGENT  ≤ 3,5 s", "OR  ≤ 2 s", "PLATINE  ≤ 1,6 s" }, new[] { "BRONZE  ≥ 80 pts", "ARGENT  ≥ 110 pts", "OR  ≥ 130 pts", "PLATINE  ≥ 140 pts" }, new[] { "BRONZE  ≤ 10 MOA", "ARGENT  ≤ 5 MOA", "OR  ≤ 2 MOA", "PLATINE  ≤ 1,4 MOA" }, new[] { "BRONZE  ≥ 60 pts", "ARGENT  ≥ 100 pts", "OR  ≥ 140 pts", "PLATINE  ≥ 180 pts" }, new[] { "BRONZE  ≥ 40 pts", "ARGENT  ≥ 80 pts", "OR  ≥ 120 pts", "PLATINE  ≥ 150 pts" } };
        static readonly float[][] Thr = { new[] { 16f, 9f, 4f, 3f }, new[] { 15f, 8f, 3.5f, 2.6f }, new[] { 6f, 3.5f, 2f, 1.6f }, new[] { 80f, 110f, 130f, 140f }, new[] { 10f, 5f, 2f, 1.4f }, new[] { 60f, 100f, 140f, 180f }, new[] { 40f, 80f, 120f, 150f } };
        internal static readonly float[] Diff = { 1.3f, 1.3f, 1f, 0.6f, 1.6f, 1f, 1.2f };
        internal static readonly string[] DiffName = { "DIFFICILE", "DIFFICILE", "MOYEN", "FACILE", "TRÈS DIFFICILE", "MOYEN", "DIFFICILE" };
        static readonly string[] Unit = { "MOA", "MOA", "s", "pts", "MOA", "pts", "pts" };
        static int mode;
        static bool Lower(int m) { return m != 3 && m != 5 && m != 6; }
        internal static string RecordsText(int m)
        {
            LoadRecs(); var mine = recs.Where(kv => kv.Key.StartsWith(m + ":") && kv.Value.Key != "?" && !kv.Key.EndsWith(":?")).ToList();
            if (mine.Count == 0) return "<color=#7fa9a3>TES RECORDS</color>\n\nAucun pour l'instant.\nChaque arme garde son meilleur résultat.";
            var ord = Lower(m) ? mine.OrderBy(kv => kv.Value.Value) : mine.OrderByDescending(kv => kv.Value.Value);
            return "<color=#7fa9a3>TES RECORDS</color>\n\n" + string.Join("\n", ord.Take(8).Select(kv => kv.Value.Key + "  <color=#d9b46a>" + kv.Value.Value.ToString(m == 3 || m == 5 ? "0" : "0.0") + " " + Unit[m] + "</color>").ToArray());
        }
        static float ClassK(EFT.InventoryLogic.Weapon w, out string fam)
        {
            fam = "fusil d'assaut"; if (w == null) return 1f;
            var n = w.GetType().Name.ToLowerInvariant(); var cal = (w.AmmoCaliber ?? "").ToLowerInvariant();
            if (n.Contains("pistol") && !n.Contains("machine")) { fam = "pistolet"; return 3f; }
            if (n.Contains("smg") || n.Contains("submachine")) { fam = "pistolet-mitrailleur"; return 2f; }
            if (n.Contains("shotgun") || cal.Contains("12g") || cal.Contains("20g") || cal.Contains("23x75")) { fam = "fusil à pompe"; return 2f; }
            if (n.Contains("sniper")) { fam = "fusil à verrou"; return 1f / 1.5f; }
            if (n.Contains("marksman")) { fam = "DMR"; return 1f; }
            return 1f;
        }
        static readonly System.Collections.Generic.HashSet<Transform> touched = new System.Collections.Generic.HashSet<Transform>();
        static string rewardTxt = ""; static int lastBeep = -1, lastDesig = -1;
        static string streakDay = ""; static int streak;
        internal static bool StreakToday() { LoadRecs(); return streakDay == DateTime.Now.ToString("yyyy-MM-dd"); }   // 0.1.56 : serie deja gardee aujourd hui
        internal static int Streak() { LoadRecs(); string y = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd"), t = DateTime.Now.ToString("yyyy-MM-dd"); return streakDay == t || streakDay == y ? streak : 0; }
        static void MarkStreak() { var t = DateTime.Now.ToString("yyyy-MM-dd"); if (streakDay == t) return; streak = streakDay == DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd") ? streak + 1 : 1; streakDay = t; SaveRecs();
            /* 0.1.203 : jours 1 a 6 de la semaine = XP de serie (jour 7 = coffre-fort) */
            int w = ((streak - 1) % 7) + 1; if (w <= 6) { int g = AddXp(TDSerie.DayXp[w - 1], false); PostersPlugin.Log.LogInfo("[serie] jour " + w + " / 7 : +" + g + " XP"); } else PostersPlugin.Log.LogInfo("[serie] jour 7 / 7 : coffre pret"); }
        static int crateGot = -1;
        internal static bool CrateReady() { int s = Streak(); return s > 0 && s % 7 == 0 && crateGot != s; }
        internal static void ClaimCrate(string[] tpls) { int s = Streak(); if (s <= 0 || s % 7 != 0 || crateGot == s) return; crateGot = s; SaveRecs(); for (int i = 0; i < 2; i++) SendReward(4, "coffre-fort · 7 jours", tpls != null && i < tpls.Length ? tpls[i] : null);   /* 0.1.217 : les 2 objets tires avant, pour les afficher */ PostersPlugin.Log.LogInfo("[serie] coffre ouvert : 2 recompenses epiques envoyees (serie " + s + ")"); }   /* 0.1.204 : 2 legendaires */
        static readonly System.Collections.Generic.HashSet<int> junkGiven = new System.Collections.Generic.HashSet<int>();
        internal static readonly string[] AchName = { "PREMIER PAS", "CHIRURGIEN", "PLUS VITE QUE TON OMBRE", "PAS UNE BALLE PERDUE", "NOCTAMBULE", "SANS VISER", "FIDÈLE", "COLLECTIONNEUR", "TOUT L'OR DU STAND", "GROS CALIBRE", "MAÎTRE ARMURIER", "ŒIL DE LYNX" };
        internal static readonly string[] AchDesc = { "Une première médaille", "Groupement ≤ 0,5 MOA", "Chrono en 1,5 s ou moins", "Économie à 140 points ou plus", "10 défis réussis en mode nuit", "Un or en tir au jugé", "30 jours de série", "Des défis avec 20 armes", "L'or sur les 6 défis permanents", "Un or au 12,7 mm", "Une arme en maîtrise 10", "Désignation à 180 points ou plus" };
        internal static readonly System.Collections.Generic.HashSet<int> ach = new System.Collections.Generic.HashSet<int>(); static int nightWins, missRun;
        internal static int AchCount() { LoadRecs(); return ach.Count; }
        static string Unlock(int id) { if (!ach.Add(id)) return ""; SaveRecs(); RangeDayUI.ShowCards(3, "succès " + AchName[id]); PostersPlugin.Log.LogInfo("[range day] succes : " + AchName[id]); return "\n<color=#f0cd86>SUCCÈS DÉBLOQUÉ : " + AchName[id] + "</color>"; }
        internal static readonly System.Collections.Generic.Dictionary<string, int> mastery = new System.Collections.Generic.Dictionary<string, int>();
        internal static int MLevel(int n) { int l = 1, need = 3; while (l < 10 && n >= need) { n -= need; l++; need += 2; } return l; }
        internal static readonly string[] UnitA = { " MOA", " MOA", " s", " pts", " MOA", " pts", " pts" };
        internal static System.Collections.Generic.List<string[]> ArsenalRows()
        {
            LoadRecs(); var byW = new System.Collections.Generic.Dictionary<string, string[]>();
            foreach (var kv in recs)
            {
                int c = kv.Key.IndexOf(':'); if (c < 0) continue; int m; if (!int.TryParse(kv.Key.Substring(0, c), out m) || m < 0 || m > 5) continue;
                var w = kv.Key.Substring(c + 1); if (w == "?" || kv.Value.Key == "?") continue; string[] row; if (!byW.TryGetValue(w, out row)) { row = new string[8]; row[0] = kv.Value.Key; row[7] = w; byW[w] = row; }
                row[m + 1] = kv.Value.Value.ToString(m == 3 || m == 5 ? "0" : "0.0") + UnitA[m] + (goldSet.Contains(kv.Key) ? " ★" : "");
            }
            return byW.Values.OrderByDescending(r => { int n; mastery.TryGetValue(r[7], out n); return n; }).ToList();
        }
        static readonly System.Collections.Generic.HashSet<string> goldSet = new System.Collections.Generic.HashSet<string>();
        // la partie serveur du mod tire un objet du jeu dans le palier et l'envoie par message
        internal static void SendRewardPub(int tier, string label, string tpl = null) { SendReward(tier, label, tpl); }
        internal static string Post(string path, string json)
        {
            Type rh = null; foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) { rh = asm.GetType("SPT.Common.Http.RequestHandler", false); if (rh != null) break; }
            var m = rh != null ? rh.GetMethod("PostJson", new[] { typeof(string), typeof(string) }) : null;
            return m != null ? m.Invoke(null, new object[] { path, json }) as string : null;
        }
        internal static string PreviewTpl(int tier)
        {
            tier = Tier(tier);   /* 0.1.280 : absurde, commun, rare, epique */
            try { var r = Post("/trainingday/reward", "{\"tier\":" + tier + ",\"preview\":true}"); if (r == null) return null; int i = r.IndexOf("\"tpl\":\""); return i < 0 ? null : r.Substring(i + 7, 24); }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] apercu : " + e.Message); return null; }
        }
        internal static System.Collections.Generic.List<Transform> Stands() { return FindStands() ? stands : null; }
        static readonly string[] Taunts = { "t'as eu ce que tu mérites.", "même un Scav aveugle fait mieux.", "le stand a porté plainte.", "voilà ta récompense, champion.", "les cibles se moquent encore de toi.", "c'est pas la taille du flingue qui compte… apparemment si.", "garde ça, ça te servira plus que ton arme.", "Ragman lui-même a ri.", "tes balles sont parties en vacances ?", "ce lot de consolation est déjà trop généreux." };
        static void SendReward(int tier, string label, string tpl = null)
        {
            tier = Tier(tier);   /* 0.1.280 : absurde, commun, rare, epique */
            if (RangeTV.cRewards != null && !RangeTV.cRewards.Value) { PostersPlugin.Log.LogInfo("[range day] recompenses coupees (F12)"); return; }
            if (tpl == null && tier < 4 && UnityEngine.Random.value < 0.05f) { tier = Tier(tier == 1 ? 3 : tier + 1); label += " · SURPRISE"; }   // 1.1.16 : la surprise saute aussi le peu commun, jamais de legendaire
            int qty = RangeTV.cRewardQty != null ? RangeTV.cRewardQty.Value : 1; label = RDTranslate.Tr(label);
            /* 1.1.18 : le message de la boite aux lettres est ecrit ici, dans la langue choisie (avant : anglais pour toutes les langues sauf le francais) */
            string[] tn6 = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" };
            string head = tier == 0 ? "Training Day · " + label + " : " + RDTranslate.Tr(Taunts[UnityEngine.Random.Range(0, Taunts.Length)]) : RDTranslate.Tr("Training Day : récompense") + " " + RDTranslate.Tr(tn6[Mathf.Clamp(tier, 0, 5)]) + (string.IsNullOrEmpty(label) ? "" : " (" + label + ")");
            head = head.Replace("\\", "").Replace("\"", "");
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    Type rh = null;
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) { rh = asm.GetType("SPT.Common.Http.RequestHandler", false); if (rh != null) break; }
                    var m = rh != null ? rh.GetMethod("PostJson", new[] { typeof(string), typeof(string) }) : null;
                    if (m == null) { PostersPlugin.Log.LogWarning("[range day] recompense : RequestHandler introuvable"); return; }
                    var res = m.Invoke(null, new object[] { "/trainingday/reward", "{\"tier\":" + tier + ",\"qty\":" + qty + ",\"tpl\":\"" + (tpl ?? "") + "\",\"lang\":\"" + RDTranslate.Code + "\",\"label\":\"" + label.Replace("\\", "").Replace("\"", "") + "\",\"head\":\"" + head + "\"}" }) as string;
                    PostersPlugin.Log.LogInfo("[range day] recompense palier " + tier + " -> " + (res ?? "(vide)"));
                }
                catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] recompense : " + (e.InnerException ?? e).Message + " (partie serveur installee ?)"); }
            });
        }
        static float firstShot, centerSum; static int score, hitsN; static Transform lastHitT;
        static int MaxShots() { return mode == 0 ? 5 : mode == 1 ? 3 : mode == 2 ? 15 : mode == 4 ? 1 : mode == 5 || mode == 6 ? 9999 : 10; }
        static bool Precise() { return mode <= 1 || mode == 4; }
        static string L(string m) { return "[range day] " + Names[mode].ToLowerInvariant() + " : " + m; }
        // fenetre Training Day : decompte deja fait dans la fenetre, on part direct sur « TIREZ ! »
        internal static void StartDailyNow(int i) { StartDaily(i); if (st == St.Count) t0 = Time.unscaledTime - 3f; }
        internal static void StartFree(int m) { if (st == St.Idle) daily = -1; Start(m); }
        internal static void StartNow(int m) { if (st == St.Idle) daily = -1; Start(m); if (st == St.Count) t0 = Time.unscaledTime - 3f; }
        internal static bool Best(int m, out float v)
        {
            LoadRecs(); v = 0f; if (recs == null) return false;
            var mine = recs.Where(kv => kv.Key.StartsWith(m + ":") && kv.Value.Key != "?" && !kv.Key.EndsWith(":?")).Select(kv => kv.Value.Value).ToList();
            if (mine.Count == 0) return false; v = Lower(m) ? mine.Min() : mine.Max(); return true;
        }
        internal static string BestWeapon(int m)   // 0.1.56 : arme du record (fenetre des defis)
        {
            LoadRecs(); if (recs == null) return null; bool lo = Lower(m); string w = null; float bv = 0f;
            foreach (var kv in recs) { if (!kv.Key.StartsWith(m + ":") || kv.Value.Key == "?" || kv.Key.EndsWith(":?")) continue; if (w == null || (lo ? kv.Value.Value < bv : kv.Value.Value > bv)) { w = kv.Value.Key; bv = kv.Value.Value; } }
            return w;
        }
        internal static float[] Thresh(int m) { return Thr[m]; }
        internal static bool LowerBetter(int m) { return Lower(m); }
        internal static string UnitOf(int m) { return Unit[m]; }
        internal static bool Busy { get { return st != St.Idle; } }
        internal static void Start(int m = 0)
        {
            if (st != St.Idle) return; mode = Mathf.Clamp(m, 0, 6);
            if (mode == 5 && !FindRail()) { Show("INDISPONIBLE", "Les 3 cibles suspendues du stand sont introuvables", 6f); return; }
            st = St.Count; t0 = Time.unscaledTime; shots = 0; missN = 0; if (band != null) band.enabled = false; pts.Clear(); desPts.Clear(); hitRound.Clear(); hitBack.Clear(); hitBackIds.Clear(); hitPer.Clear(); whiteOrder = null; target = null; incomplete = false; distSum = 0f; weapon = null;
            touched.Clear(); firstShot = 0f; centerSum = 0f; score = 0; hitsN = 0;
            if (mode == 6) NightHuntBegin();
            Hud(); PostersPlugin.Log.LogInfo(L("decompte"));
        }
        // ================= DEFIS DU JOUR =================
        internal class Daily { public int Mode, Diff; public string[] Cons; public bool Mystery; }
        static readonly string[] ConsKeys = { "fam:pistolet", "fam:pistolet-mitrailleur", "fam:fusil d'assaut", "fam:DMR", "fam:fusil à verrou", "fam:fusil à pompe", "fire:single", "fire:auto", "pose:crouch", "pose:stand", "hip", "night", "dist:25", "dist:35" };
        internal static string ConsLabel(string c)
        {
            if (c.StartsWith("fam:")) { var f = c.Substring(4); return f.Substring(0, 1).ToUpperInvariant() + f.Substring(1); }
            switch (c)
            {
                case "fire:single": return "Coup par coup"; case "fire:auto": return "Automatique";
                case "pose:crouch": return "Accroupi"; case "pose:prone": return "Couché"; case "pose:stand": return "Debout";
                case "hip": return "Tir au jugé"; case "night": return "Mode nuit"; case "dist:25": return "25 m minimum"; case "dist:35": return "35 m minimum";
            }
            return c;
        }
        static bool Compatible(int mode, string c, System.Collections.Generic.List<string> have)
        {
            if (have.Contains(c)) return false;
            string fam = have.FirstOrDefault(x => x.StartsWith("fam:"));
            if (c.StartsWith("fam:") && fam != null) return false;
            if (c.StartsWith("fire:") && have.Any(x => x.StartsWith("fire:"))) return false;
            if (c.StartsWith("pose:") && have.Any(x => x.StartsWith("pose:"))) return false;
            if (c.StartsWith("dist:") && have.Any(x => x.StartsWith("dist:"))) return false;
            if (c == "fam:fusil à pompe" && (mode == 0 || mode == 1 || mode == 4)) return false;
            if (c == "fire:auto" && (fam == "fam:pistolet" || fam == "fam:fusil à verrou" || fam == "fam:fusil à pompe")) return false;
            if (c.StartsWith("fam:") && have.Contains("fire:auto") && (c == "fam:pistolet" || c == "fam:fusil à verrou" || c == "fam:fusil à pompe")) return false;
            if (c.StartsWith("dist:") && (mode == 2 || mode == 5 || mode == 6)) return false;
            if (c == "night" && mode == 6) return false;
            if (c == "fire:auto" && mode == 4) return false;
            return true;
        }
        static string dayKey; static System.Collections.Generic.List<Daily> today; static Daily flash; static bool flashRolled; internal static float flashUntil;
        // defi eclair : peut surgir une fois par session, 60 s pour le reussir une fois lance
        internal static bool HasFlash() { return flash != null && DoneMedal(Today().IndexOf(flash)) == null; }
        internal static System.Collections.Generic.List<Daily> Today()
        {
            var key = DateTime.Now.ToString("yyyy-MM-dd");
            if (today != null && dayKey == key) return today;
            dayKey = key; today = new System.Collections.Generic.List<Daily>();
            int seed = 17; foreach (var ch in "RangeDay" + key) seed = seed * 31 + ch;
            var r = new System.Random(seed);
            int n = 2 + r.Next(4);
            for (int i = 0; i < n; i++)
            {
                var d = new Daily { Mode = r.Next(7), Diff = i == 0 ? 0 : i == n - 1 ? 2 : r.Next(3) };
                var cons = new System.Collections.Generic.List<string>(); int want = d.Diff + 1, guard = 0;
                while (cons.Count < want && guard++ < 60) { var c = ConsKeys[r.Next(ConsKeys.Length)]; if (Compatible(d.Mode, c, cons)) cons.Add(c); }
                d.Cons = cons.ToArray(); today.Add(d);
            }
            // defi de la semaine : un jour different chaque semaine
            var wk = new System.Random(seed ^ (DateTime.Now.DayOfYear / 7 + DateTime.Now.Year * 53) * 7919);
            int wday = new System.Random(DateTime.Now.Year * 100 + System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(DateTime.Now, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday)).Next(7);
            // mega defi du jour : tous les jours maintenant (avant : un jour par semaine)
            if (true)
            {
                var d = new Daily { Mode = r.Next(7), Diff = 3 }; var cons = new System.Collections.Generic.List<string>(); int guard = 0;
                while (cons.Count < 3 && guard++ < 80) { var c = ConsKeys[r.Next(ConsKeys.Length)]; if (Compatible(d.Mode, c, cons)) cons.Add(c); }
                d.Cons = cons.ToArray(); today.Add(d);
            }
            var mr2 = new System.Random(seed + 77);
            // un defi mystere (3 cartes) tous les jours, jamais sur le defi de la semaine qui a deja ses cartes
            { var pool = today.Where(x => x.Diff != 3).ToList(); if (pool.Count >= 3 && mr2.NextDouble() < 0.6) pool[mr2.Next(pool.Count)].Mystery = true; }
            if (flash != null) today.Add(flash);
            return today;
        }
        internal static readonly string[] DiffDay = { "FACILE", "MOYEN", "DIFFICILE", "DÉFI DU JOUR", "DÉFI ÉCLAIR · 60 S" };
        internal static readonly int[] DayXp = { 100, 200, 350, 500, 150 };
        internal static readonly string[] TierBase = { "COMMUN", "COMMUN", "RARE", "RARE", "COMMUN" };
        static readonly int[] TierIdx = { 1, 1, 3, 3, 1 };
        /* 0.1.280 : 4 paliers seulement : absurde (0), commun (1), rare (3), epique (4) ; ni peu commun (2) ni legendaire (5) */
        internal static int Tier(int t) { t = Mathf.Clamp(t, 0, 4); return t == 2 ? 1 : t; }
        static readonly System.Collections.Generic.Dictionary<int, string> doneToday = new System.Collections.Generic.Dictionary<int, string>();
        static readonly System.Collections.Generic.Dictionary<int, float> doneVal = new System.Collections.Generic.Dictionary<int, float>();
        internal static bool DoneVal(int i, out float v) { LoadRecs(); v = 0f; return dayKeyDone == DateTime.Now.ToString("yyyy-MM-dd") && doneVal.TryGetValue(i, out v); }
        // 0.1.76 : recompense d'un palier du defi du jour (XP x2 compris), comme a la fin du tir
        internal static string DailyReward(int i, int m)
        {
            try
            {
                var d = Today()[i]; float[] fk = { 0.5f, 0.75f, 1f, 1.25f }; string[] tiers = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" };
                int x = Mathf.RoundToInt(DayXp[d.Diff] * fk[m]); int ti = RangeGame.Tier(TierIdx[d.Diff] + (m - 1));
                return "+" + x + " XP · CARTE " + tiers[ti].Replace("COMMUN", "COMMUNE");   // 0.1.154 : carte (feminin)
            }
            catch { return ""; }
        }
        internal static int TrainXpToday() { LoadRecs(); return capDay == DateTime.Now.ToString("yyyy-MM-dd") ? capXp : 0; }   // 0.1.132
        internal static int DailyDone() { LoadRecs(); if (dayKeyDone != DateTime.Now.ToString("yyyy-MM-dd")) return 0; int n = 0; foreach (var v in doneToday.Values) if (!string.IsNullOrEmpty(v)) n++; return n; }
        internal static string DoneMedal(int i) { LoadRecs(); string m; return doneToday.TryGetValue(i, out m) && dayKeyDone == DateTime.Now.ToString("yyyy-MM-dd") ? m : null; }
        static string dayKeyDone = ""; static int daily = -1; static bool nightBefore;
        internal static void StartDaily(int i)
        {
            var list = Today(); if (i < 0 || i >= list.Count || st != St.Idle) return;
            var d = list[i];
            if (d.Cons.Contains("night") && RangeTV.cNight != null) { nightBefore = RangeTV.cNight.Value; RangeTV.cNight.Value = true; }
            Start(d.Mode); if (st == St.Idle) return; daily = i;
            PostersPlugin.Log.LogInfo("[range day] defi du jour " + (i + 1) + " : " + Names[d.Mode] + " + " + string.Join(", ", d.Cons));
        }
        // contrainte non respectee au moment du tir ?
        static string Broken(EFT.InventoryLogic.Weapon w, float dist)
        {
            if (daily < 0) return null; var d = Today()[daily];
            EFT.Player pl = null; try { var gw = Comfort.Common.Singleton<EFT.GameWorld>.Instance; pl = gw != null ? gw.MainPlayer : null; } catch { }
            foreach (var c in d.Cons)
            {
                try
                {
                    if (c.StartsWith("fam:")) { string fam; ClassK(w, out fam); if (fam != c.Substring(4)) return ConsLabel(c); }
                    else if (c == "fire:single" && w != null && w.SelectedFireMode != EFT.InventoryLogic.Weapon.EFireMode.single && w.SelectedFireMode != EFT.InventoryLogic.Weapon.EFireMode.semiauto && w.SelectedFireMode != EFT.InventoryLogic.Weapon.EFireMode.doubleaction) return ConsLabel(c);
                    else if (c == "fire:auto" && w != null && w.SelectedFireMode != EFT.InventoryLogic.Weapon.EFireMode.fullauto) return ConsLabel(c);
                    else if (c == "pose:prone" && pl != null && !pl.IsInPronePose) return ConsLabel(c);
                    else if (c == "pose:crouch" && pl != null && (pl.IsInPronePose || pl.PoseLevel > 0.6f)) return ConsLabel(c);
                    else if (c == "pose:stand" && pl != null && (pl.IsInPronePose || pl.PoseLevel < 0.9f)) return ConsLabel(c);
                    else if (c == "hip" && pl != null) { var fc = pl.HandsController as EFT.Player.FirearmController; if (fc != null && fc.IsAiming) return ConsLabel(c); }
                    else if (c == "dist:25" && dist < 25f) return ConsLabel(c);
                    else if (c == "dist:35" && dist < 35f) return ConsLabel(c);
                }
                catch { }
            }
            return null;
        }
        static void EndDaily(int medalRank, float v = float.NaN)
        {
            if (daily < 0) return; int i = daily; daily = -1;
            var d = Today()[i];
            if (d.Cons.Contains("night") && RangeTV.cNight != null) RangeTV.cNight.Value = nightBefore;
            if (medalRank < 0) return;
            var key = DateTime.Now.ToString("yyyy-MM-dd"); if (dayKeyDone != key) { dayKeyDone = key; doneToday.Clear(); doneVal.Clear(); }
            string[] names = { "BRONZE", "ARGENT", "OR", "PLATINE" }; string prev; int prevRank = -1;
            if (doneToday.TryGetValue(i, out prev)) prevRank = Array.IndexOf(names, prev);
            if (medalRank < prevRank) return;
            float pv; bool lo = Lower(Today()[i].Mode);
            if (!float.IsNaN(v) && (!doneVal.TryGetValue(i, out pv) || (lo ? v < pv : v > pv))) doneVal[i] = v;   // 0.1.76 : meilleur resultat du defi du jour
            doneToday[i] = names[medalRank]; SaveRecs();
        }
        static readonly System.Collections.Generic.List<Transform> stands = new System.Collections.Generic.List<Transform>();
        static int desig, good; static float nextDesig;
        // 0.1.258 : CHASSE DE NUIT : lumieres coupees, un carton du fond s'allume a la fois
        static bool huntOn, huntNightPrev, huntScored; static int huntLit = -1, huntPrev = -1; static float huntNext, huntAt;
        static void NightHuntBegin()
        {
            huntOn = true; huntLit = -1; huntPrev = -1; huntScored = false; huntNext = 0f;
            if (RangeTV.cNight != null) { huntNightPrev = RangeTV.cNight.Value; RangeTV.cNight.Value = true; }
            StandTargets.Glow(-1); PostersPlugin.Log.LogInfo("[chasse] debut : lumieres coupees");
        }
        static void NightHuntEnd()
        {
            huntOn = false; huntLit = -1; StandTargets.Glow(-2);
            if (RangeTV.cNight != null) RangeTV.cNight.Value = huntNightPrev;
            PostersPlugin.Log.LogInfo("[chasse] fin : lumieres remises, " + good + " cartons allumes touches");
        }
        static readonly string[] Side = { "GAUCHE", "MILIEU", "DROITE" };
        static readonly System.Collections.Generic.List<Vector3> hang = new System.Collections.Generic.List<Vector3>();
        // Designation : les 3 cibles suspendues au rail (celles qu'on voit), de gauche a droite
        static bool FindHanging()
        {
            hang.Clear(); var cam = Camera.main; if (cam == null) return false;
            var pts = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Vector3, string>>();
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Collider>())
            {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                bool tgt = false, bad = false;
                for (var x = c.transform; x != null; x = x.parent) { var n = x.name.ToLowerInvariant(); if (n.Contains("target")) tgt = true; if (n.Contains("stand") || n.Contains("monitor") || n.Contains("camera") || n.Contains("control") || n.Contains("area")) bad = true; }
                if (!tgt || bad) continue;
                var b = c.bounds; if (b.size.y < 0.15f || b.size.y > 1.6f || b.size.x > 2f) continue;
                if ((b.center - cam.transform.position).magnitude > 80f) continue;
                if (pts.Any(p0 => (p0.Key - b.center).magnitude < 0.8f)) continue;
                pts.Add(new System.Collections.Generic.KeyValuePair<Vector3, string>(b.center, c.name));
            }
            PostersPlugin.Log.LogInfo("[range day] designation : cibles suspendues trouvees " + pts.Count + " : " + string.Join(", ", pts.Select(p0 => p0.Value + "@" + p0.Key.ToString("0.0")).ToArray()));
            if (pts.Count < 3) return false;
            var right = cam.transform.right; var o = cam.transform.position;
            var three = pts.OrderByDescending(p0 => p0.Key.y).Take(3).OrderBy(p0 => Vector3.Dot(p0.Key - o, right)).ToList();
            hang.AddRange(three.Select(p0 => p0.Key)); return true;
        }
        static readonly System.Collections.Generic.List<Transform> rail = new System.Collections.Generic.List<Transform>();
        // d'apres le log : les cibles suspendues s'appellent Target_stand_changed (1), (2) et (3)
        static bool FindRail()
        {
            rail.Clear(); var cam = Camera.main; if (cam == null) return false;
            foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>())
                if (t.gameObject.activeInHierarchy && (t.name == "Target_stand_changed (1)" || t.name == "Target_stand_changed (2)" || t.name == "Target_stand_changed (3)") && !rail.Any(r => r.name == t.name)) rail.Add(t);
            PostersPlugin.Log.LogInfo("[range day] designation : cibles suspendues " + rail.Count + " : " + string.Join(", ", rail.Select(r => r.name).ToArray()));
            if (rail.Count < 3) return FindHanging() && false;
            var right = cam.transform.right; var o = cam.transform.position;
            rail.Sort((a, b) => Vector3.Dot(a.position - o, right).CompareTo(Vector3.Dot(b.position - o, right)));
            return true;
        }
        // chaque balle qui touche : position sur sa cible + type (ronde ou cible du fond), pour la fenetre de resultat
        internal static readonly System.Collections.Generic.List<Vector2> hitRound = new System.Collections.Generic.List<Vector2>(), hitBack = new System.Collections.Generic.List<Vector2>();
        static readonly System.Collections.Generic.Dictionary<string, int> hitBackIds = new System.Collections.Generic.Dictionary<string, int>();
        static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Vector2>> hitPer = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Vector2>>();   // 0.1.123
        static void RecordHit(Transform hitT, Vector3 world)
        {
            try
            {
                string path = ""; Transform root = hitT; for (var x = hitT; x != null; x = x.parent) { path += x.name + "<"; if (x.name.StartsWith("Target")) root = x; }
                string lp = path.ToLowerInvariant(); bool round = lp.Contains("white") || lp.Contains("round") || lp.Contains("paper");
                // la zone touchee elle-meme (son collider) : pas le pied entier, qui decalait les impacts vers le bas
                var cam = Camera.main; if (cam == null) return; var col = hitT.GetComponent<Collider>(); var rd = hitT.GetComponent<Renderer>() ?? root.GetComponentInChildren<Renderer>();
                Vector2 v;
                if (hitT.name == "TrainingDay_zone10") { var qz = world - hitT.position; float hz = StandTargets.HalfOf(hitT); v = new Vector2(Mathf.Clamp(Vector3.Dot(qz, hitT.right) / hz, -1f, 1f), Mathf.Clamp(Vector3.Dot(qz, hitT.up) / hz, -1f, 1f)); }   // 0.1.112 : impact mesure depuis la zone 10 du carton
                else
                {
                if (col == null && rd == null) return; var bb = col != null ? col.bounds : rd.bounds; var q = world - bb.center; float half = Mathf.Max(0.01f, bb.extents.y);
                Vector3 eo, er, ef; Eye(out eo, out er, out ef); v = new Vector2(Mathf.Clamp(Vector3.Dot(q, er) / half, -1f, 1f), Mathf.Clamp(q.y / half, -1f, 1f));
                }
                (round ? hitRound : hitBack).Add(v);
                if (!round) { string cid = StandTargets.CartonOf(hitT); if (cid != null) { int c0; hitBackIds.TryGetValue(cid, out c0); hitBackIds[cid] = c0 + 1; System.Collections.Generic.List<Vector2> pl; if (!hitPer.TryGetValue(cid, out pl)) hitPer[cid] = pl = new System.Collections.Generic.List<Vector2>(); pl.Add(v); PostersPlugin.Log.LogInfo("[impacts] carton touche : " + cid); } }   // 0.1.106
                PostersPlugin.Log.LogInfo("[impacts] " + (round ? "cible ronde" : "cible du fond") + " : " + path.TrimEnd('<'));
            }
            catch { }
        }
        // la vue du joueur : Camera.main peut etre une camera des teles du stand, tournee dans l'autre sens
        static bool Eye(out Vector3 pos, out Vector3 right, out Vector3 fwd)
        {
            pos = Vector3.zero; right = Vector3.right; fwd = Vector3.forward;
            try
            {
                var gw = Comfort.Common.Singleton<EFT.GameWorld>.Instance; var pl = gw != null ? gw.MainPlayer : null;
                if (pl != null) { var t = pl.Transform.Original; pos = t.position + Vector3.up * 1.5f; fwd = t.forward; right = t.right; return true; }
            }
            catch { }
            var cam = Camera.main; if (cam == null) return false; pos = cam.transform.position; right = cam.transform.right; fwd = cam.transform.forward; return true;
        }
        static bool desigScored; static float desigAt; static int prevDesig = -1; static readonly System.Collections.Generic.List<Vector2> desPts = new System.Collections.Generic.List<Vector2>();
        static int LaneOf(Vector3 world)
        {
            var cam = Camera.main; if (cam == null || rail.Count < 3) return -1;
            var o = cam.transform.position; var r = cam.transform.right; var f = cam.transform.forward;
            System.Func<Vector3, float> ang = v => { var d = v - o; return Mathf.Atan2(Vector3.Dot(d, r), Mathf.Max(0.1f, Vector3.Dot(d, f))); };
            float a = ang(world); int best = -1; float bd = 999f;
            for (int i = 0; i < rail.Count; i++) { float d = Mathf.Abs(ang(rail[i].position) - a); if (d < bd) { bd = d; best = i; } }
            return best;
        }
        static readonly System.Collections.Generic.List<Transform> whites = new System.Collections.Generic.List<Transform>(); static System.Collections.Generic.List<Transform> whiteOrder;
        static int WhiteOf(Transform t)
        {
            // 0.1.45 : la colonne se lit sur le rail du jeu (01 = gauche, 02 = milieu, 03 = droite), vu depuis le poste de tir
            for (var x = t; x != null; x = x.parent) { var n = x.name; if (n == "01_rail_target") return 0; if (n == "02_rail_target") return 1; if (n == "03_rail_target") return 2; }
            var cam = Camera.main; if (cam == null) return -1;
            if (whites.Count < 3 || whites.Any(w => w == null))
            {
                whites.Clear();
                foreach (var w in UnityEngine.Object.FindObjectsOfType<Transform>()) if (w.gameObject.activeInHierarchy && w.name.StartsWith("Target_white_changed")) whites.Add(w);
                PostersPlugin.Log.LogInfo("[range day] designation : plaques blanches " + whites.Count);
            }
            if (whites.Count != 3) return -1;
            // ordre fige au debut du defi (vu depuis le poste de tir) : les plaques sont a des distances differentes,
            // l'ordre vu de l'ecran s'inversait selon l'endroit ou on se place
            if (whiteOrder == null || whiteOrder.Count != 3 || whiteOrder.Any(w => w == null))
            {
                Vector3 o, r, f; Eye(out o, out r, out f);
                whiteOrder = whites.OrderBy(w => { var cc = w.GetComponentInChildren<Collider>(); var pp = cc != null ? cc.bounds.center : w.position; return Vector3.Dot(pp - o, r); }).ToList();
                PostersPlugin.Log.LogInfo("[range day] designation : ordre des plaques fixe (gauche -> droite)");
            }
            var sorted = whiteOrder;
            for (var x = t; x != null; x = x.parent) { int i = sorted.IndexOf(x); if (i >= 0) return i; }
            return -1;
        }
        static string WhiteDbg()
        {
            var cam = Camera.main; if (cam == null) return "?";
            return string.Join(" ", whites.Where(w => w != null).Select(w => { var b = w.GetComponentInChildren<Renderer>(); var p = b != null ? b.bounds.center : w.position; return w.name.Replace("Target_white_changed", "B") + "@" + Vector3.Dot(p - cam.transform.position, cam.transform.right).ToString("0.00"); }).ToArray()) + " | " + string.Join(" ", rail.Where(r => r != null).Select(r => r.name.Replace("Target_stand_changed", "R") + "@" + Vector3.Dot(r.position - cam.transform.position, cam.transform.right).ToString("0.00")).ToArray());
        }
        static int RailOf(Transform t) { for (var x = t; x != null; x = x.parent) { int i = rail.IndexOf(x); if (i >= 0) return RankNow(i); } return -1; }
        // les cibles du rail bougent : la colonne (gauche / milieu / droite) se calcule a l'instant du tir, pas au depart
        static int RankNow(int i)
        {
            var cam = Camera.main; if (cam == null || i < 0 || i >= rail.Count || rail[i] == null) return i;
            Vector3 o = cam.transform.position, r = cam.transform.right; float me = Vector3.Dot(rail[i].position - o, r); int rank = 0;
            for (int j = 0; j < rail.Count; j++) if (j != i && rail[j] != null && Vector3.Dot(rail[j].position - o, r) < me) rank++;
            return rank;
        }
        static bool FindStands()
        {
            stands.Clear(); good = 0;
            foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>())
                if (t.name.StartsWith("Target_stand") && t.gameObject.activeInHierarchy && (t.parent == null || !t.parent.name.StartsWith("Target_stand")) && !stands.Any(o2 => (o2.position - t.position).sqrMagnitude < 0.5f)) stands.Add(t);
            var cam = Camera.main; if (stands.Count < 3 || cam == null) { PostersPlugin.Log.LogInfo("[range day] designation : " + stands.Count + " cible(s) sur pied trouvee(s)"); return false; }
            var right = cam.transform.right; var o = cam.transform.position;
            stands.Sort((a, b) => Vector3.Dot(a.position - o, right).CompareTo(Vector3.Dot(b.position - o, right)));
            if (stands.Count > 3) stands.RemoveRange(3, stands.Count - 3);
            PostersPlugin.Log.LogInfo("[range day] designation : " + string.Join(", ", stands.Select(x => x.name).ToArray()));
            return true;
        }
        // la cible touchee peut etre une variante (cassee, changee) du meme pied : on prend le pied le plus proche
        static bool IsTarget(Transform t) { for (; t != null; t = t.parent) if (t.name.ToLowerInvariant().Contains("target")) return true; return false; }
        static float CenterOff(Transform t, Vector3 world, Vector3 dir)
        {
            var c = t.GetComponent<Collider>(); var ctr = c != null ? c.bounds.center : t.position;
            var v = world - ctr; v -= Vector3.Project(v, dir); return v.magnitude;
        }
        static Vector3 shotDir;
        internal static void BeginShot(EFT.InventoryLogic.Weapon w, float L0, Transform hitT, Vector3 world)
        {
            /* 0.1.221 : tir parti des la sonnerie mais avant le tour suivant du decompte : il compte */
            if (st == St.Count && Time.unscaledTime - t0 >= 2.9f) { PostersPlugin.Log.LogInfo(L("premier tir pendant le passage au GO : compte")); GoNow(Time.unscaledTime); }
            if (st == St.Count) PostersPlugin.Log.LogInfo(L("tir avant la sonnerie : ignore (" + (Time.unscaledTime - t0).ToString("0.00") + " s du decompte)"));
            if (st != St.Run) return;
            // 0.1.160 : balle dans l'otage = tir rate d'office (0 point, pas de medaille)
            if (hitT != null && StandTargets.LastHostage && StandTargets.LastHostageT == hitT)
            {
                Snd(EFT.UI.EUISoundType.QuestFailed); st = St.Idle; inShot = false; if (mode == 5 && railMoving) { railMoving = false; Rail("Stop"); }
                PostersPlugin.Log.LogInfo(L("OTAGE TOUCHE : tir rate, 0 point, pas de medaille (" + StandTargets.CartonOf(hitT) + ")"));
                Show("OTAGE TOUCHÉ", "Tu as touché l'otage · tir raté, pas de médaille", 7f); failBack = Time.unscaledTime + 3f; EndDaily(-1); return;
            }
            if (Precise() && L0 < 15f) { tooCloseUntil = Time.unscaledTime + 2.5f; PostersPlugin.Log.LogInfo(L("tir a " + L0.ToString("0.0") + " m ignore (15 m minimum)")); return; }
            var br = Broken(w, L0);
            if (br != null) { Snd(EFT.UI.EUISoundType.ErrorMessage); st = St.Idle; inShot = false; if (mode == 5 && railMoving) { railMoving = false; Rail("Stop"); }   /* 1.1.16 : le rail s arrete aussi */ PostersPlugin.Log.LogInfo(L("contrainte non respectee : " + br)); Show("RATÉ", "Contrainte non respectée : " + br + "  ·  change d'arme dans l'inventaire", 7f); EndDaily(-1); return; }
            inShot = true; hitNow = false; weapon = w ?? weapon; distSum += L0; lastHitT = hitT;
            if (shots == 0) firstShot = Time.unscaledTime;
            if (hitT == null) return;
            RecordHit(hitT, world);
            if (mode == 6)
            {
                int ci = StandTargets.IndexOfZone(hitT); if (ci < 0) return;
                hitNow = true;
                if (ci == huntLit) { if (!huntScored) { score += 10; good++; huntScored = true; huntNext = Mathf.Min(huntNext, Time.unscaledTime + 0.25f); } }
                else if (ci == huntPrev && Time.unscaledTime - huntAt < 0.5f) { }
                else score -= 5;
                PostersPlugin.Log.LogInfo("[chasse] carton " + ci + " touche (allume " + huntLit + ") · score " + score);
                return;
            }
            if (mode == 5)
            {
                int k = RailOf(hitT);
                // cibles papier blanches suspendues (Target_white_changed) : on prend la colonne la plus proche (gauche / milieu / droite)
                int wk = WhiteOf(hitT); if (wk >= 0) k = wk; else if (IsTarget(hitT) || k < 0) { int l = LaneOf(world); if (l >= 0) k = l; }
                if (k < 0) { PostersPlugin.Log.LogInfo("[range day] designation : touche " + hitT.name + " < " + (hitT.parent != null ? hitT.parent.name : "-")); return; }
                try
                {
                    Transform wt = null; for (var x = hitT; x != null; x = x.parent) if (x.name.StartsWith("Target_white_changed")) { wt = x; break; }
                    var rd = wt != null ? wt.GetComponentInChildren<Renderer>() : hitT.GetComponentInChildren<Renderer>(); var cam = Camera.main;
                    if (rd != null && cam != null)
                    {
                        var bb = rd.bounds; var q = world - bb.center; float hx = Mathf.Max(0.01f, Mathf.Abs(Vector3.Dot(bb.extents, cam.transform.right)) + Mathf.Abs(Vector3.Dot(new Vector3(bb.extents.x, 0, 0), Vector3.zero))); float hy = Mathf.Max(0.01f, bb.extents.y);
                        float half = Mathf.Max(hy, 0.01f);
                        desPts.Add(new Vector2(Mathf.Clamp(Vector3.Dot(q, cam.transform.right) / half, -1f, 1f), Mathf.Clamp(q.y / half, -1f, 1f)));
                    }
                }
                catch { }
                hitNow = true; if (k == desig) { if (!desigScored) { score += 10; good++; desigScored = true; nextDesig = Mathf.Min(nextDesig, Time.unscaledTime + 0.15f); } } else if (k == prevDesig && Time.unscaledTime - desigAt < 0.7f) { PostersPlugin.Log.LogInfo("[range day] designation : balle sur l'ancienne cible juste apres le changement, pas de penalite"); } else if (Time.unscaledTime - desigAt > 0.3f) { score -= 10; if (UnityEngine.Random.value < 0.35f) Voice(UnityEngine.Random.value < 0.5f ? EPhraseTrigger.BadWork : EPhraseTrigger.Negative, true); } PostersPlugin.Log.LogInfo("[range day] designation : colonne " + k + " (annoncee " + desig + ") · touche " + hitT.name + " < " + (hitT.parent != null ? hitT.parent.name : "-") + " · blanche " + wk + " · rail " + RailOf(hitT) + " · impact x=" + (Camera.main != null ? Vector3.Dot(world - Camera.main.transform.position, Camera.main.transform.right).ToString("0.00") : "?") + " · plaques " + WhiteDbg());
                return;
            }
            if (Precise())
            {
                if (!IsTarget(hitT)) return;   // 1.1.10 : balle dans le mur = ratee, pas de MOA
                if (target == null) { target = hitT.gameObject; PostersPlugin.Log.LogInfo(L("cible = " + hitT.name)); }
                if (hitT.gameObject != target) return;
                hitNow = true; pts.Add(hitT.InverseTransformPoint(world));
                if (mode == 1 || mode == 4) centerSum += CenterOff(hitT, world, SpotterScope.ShotDir.sqrMagnitude > 0.5f ? SpotterScope.ShotDir : Vector3.forward);
            }
            else if (IsTarget(hitT))
            {
                hitNow = true;
                if (mode == 2) touched.Add(hitT);
                else { hitsN++; score += 10; if (CenterOff(hitT, world, SpotterScope.ShotDir.sqrMagnitude > 0.5f ? SpotterScope.ShotDir : Vector3.forward) < 0.05f) score += 5; }
            }
        }
        internal static void EndShot()
        {
            if (st != St.Run || !inShot) return; inShot = false; shots++;
            if (!hitNow) { missN++; incomplete = true; if (mode == 3 || mode == 5 || mode == 6) score -= 5; if (++missRun == 10) SendReward(0, "10 ratés d'affilée", "5c13cef886f774072e618e82"); } else missRun = 0;
            PostersPlugin.Log.LogInfo(L("tir " + shots + "/" + MaxShots() + (hitNow ? "" : " (hors cible)") + (mode == 2 ? ", cibles " + touched.Count + "/3" : mode == 3 ? ", score " + score : "")));
            if (mode == 2 && touched.Count >= 3) { Finish(); return; }
            if (mode == 5 || mode == 6) return;
            if (shots >= MaxShots()) Finish();
        }
        static void Finish()
        {
            st = St.Idle; if (mode == 5 && railMoving) { railMoving = false; Rail("Stop"); }
            string fam; float k = ClassK(weapon, out fam); if (mode == 2 || mode == 3 || mode == 5 || mode == 6) k = 1f;
            float dist = shots > 0 ? distSum / shots : 0f;
            string wname = weapon != null ? AmmoCard.Loc(weapon.ShortName) : "?"; string wid = weapon != null ? weapon.TemplateId.ToString() : "?";
            float val; string detail;
            if (Precise())
            {
                int need = MaxShots();
                if (incomplete || pts.Count < need || target == null) { Show("INCOMPLET", "Une balle a manqué la cible · pas de médaille  ·  <color=#9fc47a>+" + AddXp(daily >= 0 ? 0 : 10, true) + " XP</color>", 7f); failBack = Time.unscaledTime + 3f; EndDaily(-1); PostersPlugin.Log.LogInfo(L("incomplet (" + pts.Count + "/" + need + " sur la cible)")); return; }
                float len;
                if (mode == 0) { len = 0f; var w = pts.Select(p => target.transform.TransformPoint(p)).ToList(); for (int i = 0; i < w.Count; i++) for (int j = i + 1; j < w.Count; j++) len = Mathf.Max(len, Vector3.Distance(w[i], w[j])); }
                else len = centerSum / pts.Count;
                val = dist > 0.1f ? len / dist * 3437.75f : 99f;
                detail = val.ToString("0.0") + " MOA  ·  " + (len * 100f).ToString("0.0") + " cm " + (mode != 0 ? "du centre " : "") + "à " + dist.ToString("0") + " m";
            }
            else if (mode == 2)
            {
                if (touched.Count < 3) { Show("RATÉ", "3 cibles en 15 balles maximum  ·  <color=#9fc47a>+" + AddXp(daily >= 0 ? 0 : 10, true) + " XP</color>", 7f); failBack = Time.unscaledTime + 3f; EndDaily(-1); PostersPlugin.Log.LogInfo(L("rate (" + touched.Count + "/3 cibles)")); return; }
                val = Time.unscaledTime - firstShot; detail = val.ToString("0.00") + " s  ·  " + shots + " balles";
            }
            else if (mode == 5) { val = score; detail = score + " points  ·  " + good + " bonnes cibles"; }
            else if (mode == 6) { val = score; detail = score + " points  ·  " + good + " cartons allumés touchés"; }
            else { val = score; detail = score + " points  ·  " + hitsN + "/10 touchées"; }
            var th = Thr[mode]; float b = th[0] * k, s2 = th[1] * k, g = th[2] * k, pl = th[3] * k; bool lo = Lower(mode);
            System.Func<float, float, bool> ok = (v, t) => lo ? v <= t : v >= t;
            string medal = ok(val, pl) ? "PLATINE" : ok(val, g) ? "OR" : ok(val, s2) ? "ARGENT" : ok(val, b) ? "BRONZE" : "PAS DE MÉDAILLE";
            string col = ok(val, pl) ? "#bfe8f2" : ok(val, g) ? "#f0cd86" : ok(val, s2) ? "#d8dcdf" : ok(val, b) ? "#d28c5c" : "#a9a693";
            string u = Unit[mode], f = mode == 3 || mode == 5 || mode == 6 ? "0" : "0.0";
            System.Func<float, string> gap = t => Mathf.Abs(val - t).ToString(f) + " " + u;
            string next = !ok(val, b) ? string.Format(RDTranslate.Tr("À {0} du bronze"), gap(b)) : !ok(val, s2) ? string.Format(RDTranslate.Tr("À {0} de l'argent"), gap(s2)) : !ok(val, g) ? string.Format(RDTranslate.Tr("À {0} de l'or"), gap(g)) : !ok(val, pl) ? string.Format(RDTranslate.Tr("À {0} du platine"), gap(pl)) : "Parfait.";   // 1.1.16 : phrase entiere traduite
            LoadRecs(); bool rec = false; int rankBefore = Rank(); var key = mode + ":" + wid; string mstTxt = ""; rewardTxt = "";
            { int mn; mastery.TryGetValue(wid, out mn); int ml0 = MLevel(mn); mastery[wid] = mn + 1; int ml1 = MLevel(mn + 1); xpMul = 1f + 0.03f * ml1; if (ml1 > ml0) { mstTxt = "  ·  <color=#f0cd86>MAÎTRISE " + ml1 + "</color>"; if (ml1 == 5 || ml1 == 10) { SendReward(ml1 == 10 ? 4 : 3, "maîtrise " + ml1 + " · " + wname); mstTxt += " <color=#8cc0f0>· récompense dans tes messages</color>"; } } }
            System.Collections.Generic.KeyValuePair<string, float> old;
            bool hadOld0 = recs.ContainsKey(key); float old0 = hadOld0 ? recs[key].Value : 0f;
            if (wid != "?" && (!recs.TryGetValue(key, out old) || (lo ? val < old.Value : val > old.Value))) { recs[key] = new System.Collections.Generic.KeyValuePair<string, float>(wname, val); SaveRecs(); rec = true; }
            int mr = ok(val, pl) ? 3 : ok(val, g) ? 2 : ok(val, s2) ? 1 : ok(val, b) ? 0 : -1, gain;
            string[] dCons = daily >= 0 ? Today()[daily].Cons : new string[0];
            string achTxt = "";
            try
            {
                if (mr >= 0) achTxt += Unlock(0);
                if (mode == 0 && val <= 0.5f) achTxt += Unlock(1);
                if (mode == 2 && val <= 1.5f) achTxt += Unlock(2);
                if (mode == 3 && val >= 140f) achTxt += Unlock(3);
                if (mr >= 0 && RangeTV.cNight != null && RangeTV.cNight.Value && ++nightWins >= 10) achTxt += Unlock(4);
                if (mr >= 2 && dCons.Contains("hip")) achTxt += Unlock(5);
                if (Streak() >= 30) achTxt += Unlock(6);
                if (mastery.Count >= 20) achTxt += Unlock(7);
                if (mr >= 2 && weapon != null && (weapon.AmmoCaliber ?? "").Contains("127")) achTxt += Unlock(9);
                if (mastery.Values.Any(n => MLevel(n) >= 10)) achTxt += Unlock(10);
                if (mode == 5 && val >= 180f) achTxt += Unlock(11);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] succes : " + e.Message); }
            int dayIdx = daily;   // 0.1.131 : garde l'index (EndDaily le remet a -1)
            if (daily >= 0)
            {
                var dd = Today()[daily]; LoadRecs(); string prev = DoneMedal(daily); int pr = prev == null ? -1 : Array.IndexOf(new[] { "BRONZE", "ARGENT", "OR", "PLATINE" }, prev);
                float[] fk = { 0.5f, 0.75f, 1f, 1.25f }; int full = DayXp[dd.Diff];
                int now2 = mr >= 0 ? Mathf.RoundToInt(full * fk[mr]) : 0, was = pr >= 0 ? Mathf.RoundToInt(full * fk[pr]) : 0;
                if (mr >= 0) MarkStreak();
                int bonus = Math.Min(10, Streak()) * 10;
                gain = AddXp(Mathf.RoundToInt(Math.Max(0, now2 - was) * (1f + bonus / 100f)) + (rec ? 50 : 0), false);
                string[] tiers = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" }; int tb = TierIdx[dd.Diff], ti = mr < 0 ? 0 : RangeGame.Tier(tb + (mr - 1));
                if (mr < 0 && pr < 0 && junkGiven.Add(daily)) { SendReward(0, Names[dd.Mode] + " raté"); rewardTxt = "  ·  lot de consolation <color=#eceef0>BASIQUE</color> dans tes messages"; }
                if (mr > pr) { string[] mn5 = { "bronze", "argent", "or", "platine" }; for (int m5 = Math.Max(0, pr + 1); m5 <= mr; m5++) RangeDayUI.ShowCards(RangeGame.Tier(tb + (m5 - 1)), (dd.Mystery ? "défi mystère" : "défi du jour") + " · médaille " + mn5[m5]); rewardTxt = "\n<color=#f0cd86>" + (dd.Mystery ? "DÉFI MYSTÈRE" : "DÉFI DU JOUR") + " : choisis ta carte !</color>"; PostersPlugin.Log.LogInfo("[defi] cartes : " + (mr - Math.Max(0, pr + 1) + 1) + " (" + DiffDay[dd.Diff] + ")"); }   // 0.1.143 : tous les defis du jour donnent une carte par medaille
                EndDaily(mr, val);
            }
            else if (mr == 3 && goldSet.Add("P:" + key)) { goldSet.Add(key); SaveRecs(); gain = AddXp(Mathf.RoundToInt(200 * Diff[mode]) + (rec ? 50 : 0), true); }   // 0.1.124 : plus de carte en entrainement (cartes = defi du jour)
            else if (mr >= 2 && goldSet.Add(key)) { SaveRecs(); gain = AddXp(Mathf.RoundToInt(120 * Diff[mode]) + (rec ? 50 : 0), true); }
            else gain = AddXp(Mathf.RoundToInt((mr == 3 ? 160 : mr == 2 ? 120 : mr == 1 ? 60 : mr == 0 ? 30 : 10) * Diff[mode]) + (rec ? 50 : 0), true);
            if (Enumerable.Range(0, 6).All(m => goldSet.Any(k2 => k2.StartsWith(m + ":")))) achTxt += Unlock(8);
            if (mode == 2 && val > 60f) { SendReward(0, "Chrono de plus de 60 s", "5bc9c29cd4351e003562b8a3"); achTxt += "\n<color=#8a9aa6>Plus de 60 s… une boîte de sprats t'attend dans tes messages</color>"; }
            string xpTxt = (gain > 0 ? "  ·  <color=#9fc47a>+" + gain + " XP</color>" : "") + mstTxt + rewardTxt + achTxt + (Rank() > rankBefore ? "\n<color=#f0cd86>NOUVEAU RANG " + Rank() + " · " + GradeName() + "</color>" : "");
            xpMul = 1f;
            if (mr >= 0) RangeDayUI.Freeze(2.5f);
            Snd(mr >= 2 ? EFT.UI.EUISoundType.AchievementCompleted : mr == 1 ? EFT.UI.EUISoundType.QuestCompleted : mr == 0 ? EFT.UI.EUISoundType.QuestSubTrackComplete : EFT.UI.EUISoundType.QuestFailed);
            if (achTxt.Length > 0) Snd(EFT.UI.EUISoundType.AchievementCompleted);
            // rapport de tir
            float dur = Mathf.Max(0.1f, Time.unscaledTime - firstShot); int acc = shots > 0 ? Mathf.RoundToInt(100f * (shots - missN) / shots) : 0;
            string grade = mr == 3 ? "S" : mr == 2 ? "A" : mr == 1 ? "B" : mr == 0 ? "C" : "D"; string gc = mr == 3 ? "#bfe8f2" : mr == 2 ? "#f0cd86" : mr == 1 ? "#d8dcdf" : mr == 0 ? "#d28c5c" : "#a9a693";
            string report = "<color=#8a9aa6>NOTE</color> <color=" + gc + "><b>" + grade + "</b></color>  ·  " + acc + " %";
            {
                string main = detail.Contains("  ·  ") ? detail.Substring(0, detail.IndexOf("  ·  ")) : detail, sub = detail.Contains("  ·  ") ? detail.Substring(detail.IndexOf("  ·  ") + 5) : "";
                string tierTxt = ""; var tm = System.Text.RegularExpressions.Regex.Match(rewardTxt + achTxt + mstTxt, "(BASIQUE|COMMUN|PEU COMMUN|RARE|ÉPIQUE|LÉGENDAIRE)"); if (tm.Success) tierTxt = tm.Value; else if ((rewardTxt + achTxt).Contains("carte")) tierTxt = "CARTES";
                string foot = Rank() > rankBefore ? "▲ RANG " + Rank() + " · " + GradeName() : (rewardTxt + achTxt + mstTxt).Contains("MAÎTRISE") ? "MAÎTRISE " + MLevel(mastery.ContainsKey(wid) ? mastery[wid] : 0) : "";
                float[] thr4 = { b, s2, g, pl }; string[] tn4 = { "BRONZE", "ARGENT", "OR", "PLATINE" };
                int lI = Mathf.Min(mr, 2), rI = Mathf.Min(mr + 1, 3); float lv = lI >= 0 ? thr4[lI] : (lo ? b * 2f : 0f), rv = thr4[rI];
                float frac = mr >= 3 ? 1f : Mathf.Clamp01(Mathf.Abs(lv - rv) < 1e-4f ? 1f : (val - lv) / (rv - lv));
                string barL = lI >= 0 ? tn4[lI] + " " + lv.ToString(f) + " " + u : "", barR = tn4[rI] + " " + rv.ToString(f) + " " + u;
                var td = new TDResult.Data { Day = dayIdx, Mode = mode, Medal = mr, Val = val, Old = old0, HadOld = hadOld0, Rec = rec, Shots = shots, Hits = Precise() ? pts.Count : (mode == 3 ? hitsN : shots - missN), Dur = dur, Dist = dist, Weapon = wname, Xp = gain, Cards = RangeDayUI.Pending > 0 };
                try
                {
                    td.Round.AddRange(hitRound); td.Back.AddRange(hitBack); { int bn = 0; foreach (var kv in hitBackIds) if (kv.Value > bn) { bn = kv.Value; td.Tgt = kv.Key; } }   // 0.1.106 : le carton le plus touche
                    foreach (var kv in hitPer) td.Per[kv.Key] = new System.Collections.Generic.List<Vector2>(kv.Value);
                }
                catch { }
                try { TDShots.Remember(td); } catch (Exception e) { PostersPlugin.Log.LogWarning("[tirs] " + e.Message); }   // 0.1.56 : impacts du record et du dernier tir
                TDResult.Show(td); showUntil = 0f; if (hud != null) hud.SetActive(false);
            }
            PostersPlugin.Log.LogInfo(L(detail.Replace("à", "a") + ", " + fam + " x" + k.ToString("0.00") + ", " + medal + (rec ? ", record " + wname : "")));
        }
        static float showUntil, tooCloseUntil;
        // sons de l'interface du jeu (aucun son copie dans le mod)
        // 0.1.125 : bip de shot timer au GO (son fabrique, aucun fichier)
        static AudioSource beepSrc; static AudioClip beepClip, gameSig;
        internal static void Beep()
        {
            try
            {
                if (beepClip == null)
                {
                    int sr = 44100, n = (int)(sr * 0.3f); /* replique de shot timer : 2350 Hz, 0,3 s */ var d = new float[n];
                    for (int i = 0; i < n; i++) { float t = i / (float)sr, env = Mathf.Min(1f, t / 0.015f) * Mathf.Min(1f, (0.3f - t) / 0.02f); float w = 2f * Mathf.PI * 1400f * t; d[i] = env * 0.8f * Mathf.Sin(w); /* 0.1.128 : plus grave et pur, moins strident */ }
                    beepClip = AudioClip.Create("TrainingDay_beep", n, 1, sr, false); beepClip.SetData(d, 0);
                }
                if (beepSrc == null) { var go = new GameObject("TrainingDay_beep"); UnityEngine.Object.DontDestroyOnLoad(go); beepSrc = go.AddComponent<AudioSource>(); beepSrc.spatialBlend = 0f; beepSrc.playOnAwake = false; beepSrc.ignoreListenerPause = true; }
                // 0.1.129 : le vrai signal de depart du stand du jeu (celui du portable des poppers)
                if (gameSig == null) { try { var si = UnityEngine.Object.FindObjectOfType<EFT.Hideout.ShootingRange.ShootingScoreInterface>(); if (si != null && si._audioSignal != null) gameSig = si._audioSignal.clip; } catch { } }
                if (gameSig != null) { beepSrc.PlayOneShot(gameSig, 0.25f); PostersPlugin.Log.LogInfo("[range day] signal du GO : son du stand (" + gameSig.name + ", " + gameSig.length.ToString("0.00") + " s)"); }
                else { beepSrc.PlayOneShot(beepClip, 0.25f); PostersPlugin.Log.LogInfo("[range day] signal du GO : son du stand introuvable, bip de secours"); }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] bip : " + e.Message); Snd(EFT.UI.EUISoundType.MenuInstallMag); }
        }
        internal static void Snd(EFT.UI.EUISoundType t) { try { var g = Comfort.Common.Singleton<EFT.UI.GUISounds>.Instance; if (g != null) g.PlayUISound(t); } catch { } }
        static RawImage band;
        static void Show(string a, string b, float secs)
        {
            Hud(); if (band != null) band.enabled = true; big.text = a; small.text = b; showUntil = Time.unscaledTime + secs; hud.SetActive(true);
        }
        static void Hud()
        {
            if (hud != null) { hud.SetActive(true); return; }
            hud = new GameObject("TrainingDay_RangeHud"); UnityEngine.Object.DontDestroyOnLoad(hud);
            var cv = hud.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 31990;
            var sc = hud.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            hud.gameObject.AddComponent<RDTranslate>();
            // bandeau sombre degrade derriere le resultat : lisible meme devant un mur clair
            { var bt = new Texture2D(256, 1, TextureFormat.RGBA32, false); for (int x = 0; x < 256; x++) { float u = Mathf.Abs(x / 255f - 0.5f) * 2f; bt.SetPixel(x, 0, new Color(0.03f, 0.05f, 0.06f, 0.78f * (1f - u * u))); } bt.Apply(); bt.wrapMode = TextureWrapMode.Clamp;
              var bgo = new GameObject("Band"); bgo.transform.SetParent(hud.transform, false); band = bgo.AddComponent<RawImage>(); band.texture = bt; band.raycastTarget = false; band.enabled = false; FreePlace.Rt(bgo, hud.transform, new Vector2(0.15f, 0.6f), new Vector2(0.85f, 0.86f), Vector2.zero, Vector2.zero); }
            big = FreePlace.Txt("Big", hud.transform, "", 72, new Color(0.94f, 0.80f, 0.53f), TextAlignmentOptions.Center, true); FreePlace.Rt(big.gameObject, hud.transform, new Vector2(0, 0.73f), new Vector2(1, 0.85f), Vector2.zero, Vector2.zero);
            small = FreePlace.Txt("Small", hud.transform, "", 26, new Color(0.91f, 0.89f, 0.82f), TextAlignmentOptions.Top, false); FreePlace.Rt(small.gameObject, hud.transform, new Vector2(0, 0.62f), new Vector2(1, 0.73f), Vector2.zero, Vector2.zero);
            small.enableWordWrapping = true; big.outlineWidth = 0.15f; big.outlineColor = new Color32(0, 0, 0, 200);
            hud.AddComponent<RangeHudTick>();
        }
        /* 0.1.221 : passage au GO dans une seule fonction : appelee par le decompte, et par le premier tir s'il arrive avant le prochain tour du decompte */
        static void GoNow(float now) { if (st != St.Count) return; if (lastBeep != 0) { lastBeep = 0; Beep(); } st = St.Run; t0 = now; firstShot = now; desig = UnityEngine.Random.Range(0, 3); prevDesig = -1; nextDesig = now + 1.5f; desigScored = false; desigAt = now + 0.5f; good = 0; railMoving = false; railNext = now + 3f; PostersPlugin.Log.LogInfo(L("go")); }
        static float failBack;   // 0.1.181 : apres un defi rate, la fenetre de base revient toute seule (plus besoin de ranger l'arme)
        internal static void Tick()
        {
            if (failBack > 0f && Time.unscaledTime > failBack) { failBack = 0f; try { if (st == St.Idle && !RangeDayUI.IsOpen) { RangeDayUI.Show(); PostersPlugin.Log.LogInfo("[fenetre] defi rate : retour a la fenetre des defis"); } } catch (Exception e) { PostersPlugin.Log.LogWarning("[fenetre] retour apres echec : " + e.Message); } }
            if (big == null) return;
            float now = Time.unscaledTime;
            if (st == St.Count)
            {
                float e = now - t0; int n = 3 - Mathf.FloorToInt(e);
                if (e < 3f && n != lastBeep) { lastBeep = n; Snd(EFT.UI.EUISoundType.MenuCheckBox); }
                if (e < 3f) { big.text = n.ToString(); small.text = ""; big.transform.localScale = Vector3.one * (1.25f - 0.25f * (e - Mathf.Floor(e))); }
                else if (e < 3.7f) { if (lastBeep != 0) { lastBeep = 0; Beep(); } big.text = "TIREZ !"; small.text = ""; big.transform.localScale = Vector3.one; if (shots == 0 && st == St.Count) { } }
                if (e >= 3f && st == St.Count) GoNow(now);
                return;
            }
            if (huntOn && st == St.Idle) NightHuntEnd();
            if (st == St.Run)
            {
                if (mode == 6)
                {
                    if (now >= huntNext) { huntPrev = huntLit; int n3 = UnityEngine.Random.Range(1, 3); huntLit = huntLit < 0 ? UnityEngine.Random.Range(0, 3) : (huntLit + n3) % 3; huntNext = now + 1.6f; huntScored = false; huntAt = now; StandTargets.Glow(huntLit); Snd(EFT.UI.EUISoundType.MenuCheckBox); }
                    big.text = score + " pts"; big.transform.localScale = Vector3.one * 0.6f;
                    small.text = Mathf.Max(0f, 30f - (now - t0)).ToString("0") + " s";
                    if (now - t0 >= 30f) Finish();
                    return;
                }
                if (mode == 5)
                {
                    if (now >= nextDesig) { int nd = UnityEngine.Random.Range(0, 2); prevDesig = desig; desig = (desig + 1 + nd) % 3; nextDesig = now + 1.5f; desigScored = false; }
                    if (now >= railNext) { railMoving = !railMoving; railNext = now + (railMoving ? UnityEngine.Random.Range(2.5f, 4.5f) : UnityEngine.Random.Range(2f, 3.5f)); Rail(railMoving ? "Shooting" : "Stop"); }
                    if (desig != lastDesig) { lastDesig = desig; desigAt = Time.unscaledTime; Voice(desig == 0 ? EPhraseTrigger.LeftFlank : desig == 1 ? EPhraseTrigger.InTheFront : EPhraseTrigger.RightFlank, false); Snd(EFT.UI.EUISoundType.MenuCheckBox); }
                    big.text = RDTranslate.Tr(Side[desig]); big.transform.localScale = Vector3.one * 0.8f;
                    small.text = score + " pts  ·  " + Mathf.Max(0f, 20f - (now - t0)).ToString("0") + " s";
                    if (now - t0 >= 20f) Finish();
                    return;
                }
                if (now - t0 > 0.7f)
                {
                    big.text = mode == 2 ? (shots > 0 ? (now - firstShot).ToString("0.0") + " s" : "0.0 s") : mode == 3 ? score + " pts" : shots + " / " + MaxShots();
                    big.transform.localScale = Vector3.one * 0.5f;
                    small.text = now < tooCloseUntil ? "<color=#ef8f6e>Trop près : recule à 15 m minimum</color>" : mode == 2 ? touched.Count + " / 3" : mode == 3 ? shots + " / 10" : "";
                }
                if (daily >= 0 && daily < Today().Count && Today()[daily].Diff == 4 && now - t0 > 60f) { st = St.Idle; Show("TROP TARD", "Le défi éclair dure 60 secondes", 6f); failBack = Time.unscaledTime + 3f; EndDaily(-1); }
                else if (now - t0 > 120f) { st = St.Idle; Show("TEMPS ÉCOULÉ", "Défi annulé au bout de 2 minutes", 5f); failBack = Time.unscaledTime + 3f; EndDaily(-1); }
                return;
            }
            big.transform.localScale = Vector3.one * 0.7f;
            if (now > showUntil && hud != null) hud.SetActive(false);
        }
    }
    public class RangeHudTick : MonoBehaviour { void Update() { try { RangeGame.Tick(); } catch { } } }

    // ===== RANGE DAY : la fenetre (etape 2 : la coque, sans les defis) =====
    public class RangeDayUI : MonoBehaviour
    {
        internal static bool IsOpen { get { return TDResult.Me != null || TDCards.Me != null || TDSerie.Me != null; } }
        internal static bool CardsOpen { get { return false; } }
        static bool inputPatched; static int blockUntil; static float freezeUntil;
        // fin de defi avec medaille : on fige le joueur un instant pour qu'il voie son resultat
        internal static void Freeze(float secs) { freezeUntil = Time.unscaledTime + secs; }
        // apres fermeture : quelques images sans touches, pour qu'Echap ne « traverse » pas vers le menu du jeu
        internal static void HoldKeys() { blockUntil = Time.frameCount + 12; }   // 0.1.198 : 12 images au lieu de 3
        // fenetre ouverte : le jeu ne recoit plus aucune touche (Echap ne fait pas quitter la planque, le clic ne tire pas, on ne bouge pas)
        static bool BlockInput(EFT.InputSystem.InputNodeAbstract __instance, System.Collections.Generic.List<EFT.InputSystem.ECommand> commands, ref float[] axes, ref EFT.InputSystem.ECursorResult shouldLockCursor)
        {
            bool frozen = Time.unscaledTime < freezeUntil;
            /* 0.1.249 : F sur l interrupteur : rien ne part au jeu, a aucun noeud (avant : seulement l arbre, l arme sortait quand meme) */
            if (TDSwitch.Looking && (Input.GetKey(KeyCode.F) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyUp(KeyCode.F)))
            {
                try { if (commands != null && commands.Count > 0) PostersPlugin.Log.LogInfo("[interrupteur] F bloquee pour le jeu : " + string.Join(",", commands.Select(c => c.ToString()).ToArray()) + " (" + __instance.GetType().Name + ")"); commands.RemoveAll(c => !c.ToString().Contains("End")); } catch { }
                return __instance is EFT.InputSystem.InputTree || (commands != null && commands.Count > 0);
            }
            if (!(__instance is EFT.InputSystem.InputTree))
            {
                if (!(TD.Open || Time.frameCount <= blockUntil)) return true;
                /* 0.1.222 : les relachements (EndShooting...) passent quand meme : sinon le jeu croyait la detente encore tenue apres le clic sur COMMENCER, et le premier vrai tir ne partait pas */
                try { if (commands != null && commands.Exists(c => c.ToString().Contains("End"))) { commands.RemoveAll(c => !c.ToString().Contains("End")); if (axes != null) for (int i = 0; i < axes.Length; i++) axes[i] = 0f; return true; } } catch { }
                return false;
            }   // 0.1.198 : fenetre ouverte ou juste fermee : aucune touche (Echap compris) n'arrive aux menus du jeu
            // pose d'affiche ou fin de defi : on retire seulement le debut du tir (et le mouvement si fige), le relachement passe toujours -> plus d'arme bloquee en tir
            if (!TD.Open && Time.frameCount > blockUntil && (frozen || FreePlace.Placing))
            {
                try { commands.RemoveAll(c => c == EFT.InputSystem.ECommand.ToggleShooting || c == EFT.InputSystem.ECommand.ToggleAlternativeShooting || (frozen && !c.ToString().StartsWith("End") && !c.ToString().Contains("End"))); if (frozen && axes != null) for (int i = 0; i < axes.Length; i++) axes[i] = 0f; } catch { }
                return true;
            }
            /* 0.1.223 : pendant le decompte, la detente ne part pas (le relachement passe toujours) */
            if (!TD.Open && Time.frameCount > blockUntil && RangeGame.Counting) { try { commands.RemoveAll(c => c == EFT.InputSystem.ECommand.ToggleShooting); } catch { } return true; }
            if (!TD.Open && Time.frameCount > blockUntil) return true;
            try { commands.RemoveAll(c => !c.ToString().Contains("End")); if (axes != null) for (int i = 0; i < axes.Length; i++) axes[i] = 0f; if (TD.Open || Time.frameCount <= blockUntil) shouldLockCursor = EFT.InputSystem.ECursorResult.ShowCursor; } catch { }
            return false;
        }
        // ---------- defi mystere : 3 cartes a choisir a la souris ----------
        static int[] pendTiers; static string pendLabel;
        static readonly System.Collections.Generic.Queue<System.Collections.Generic.KeyValuePair<int, string>> cardQueue = new System.Collections.Generic.Queue<System.Collections.Generic.KeyValuePair<int, string>>();
        // plusieurs tirages peuvent tomber en meme temps (defi + rang + succes) : on les enchaine
        internal static void ShowCards(int baseTier, string label)
        {
            cardQueue.Enqueue(new System.Collections.Generic.KeyValuePair<int, string>(baseTier, label));
            // les cartes attendent : jamais par-dessus la fenetre de resultat, elles s'ouvrent a sa fermeture
            if (!IsOpen) new GameObject("TrainingDay_CartesApres").AddComponent<NextCards>();
        }
        internal static bool delaying;
        internal static int Pending { get { return cardQueue.Count; } }
        internal static void OpenNextCards()
        {
            if (cardQueue.Count == 0 || TDResult.Me != null || TDCards.Me != null || TD.Me != null || TDSerie.Me != null) return;
            var nx = cardQueue.Dequeue(); int baseTier = nx.Key; string label = nx.Value;
            var r = new System.Random(); pendTiers = new int[3]; pendLabel = label;
            for (int i = 0; i < 3; i++) { int roll = r.Next(100), d = roll < 15 ? -2 : roll < 40 ? -1 : roll < 70 ? 0 : roll < 90 ? 1 : roll < 98 ? 2 : 3; pendTiers[i] = RangeGame.Tier(baseTier + d); }
            PostersPlugin.Log.LogInfo("[range day] cartes (" + label + ") : " + string.Join(" / ", pendTiers.Select(t => CardTN[t]).ToArray()));
            var tz = pendTiers; pendTiers = null; TDCards.Show(tz, label);
        }
        static readonly string[] CardTN = { "BASIQUE", "COMMUN", "PEU COMMUN", "RARE", "ÉPIQUE", "LÉGENDAIRE" };
        internal static void Show()
        {
            TD.Show(); return;
        }
        internal static void PatchInput()
        {
            if (!inputPatched)
            {
                inputPatched = true;
                try
                {
                    var m = typeof(EFT.InputSystem.InputNodeAbstract).GetMethod("TranslateInput", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    new HarmonyLib.Harmony("praedlab.trainingday.range.input").Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(RangeDayUI).GetMethod("BlockInput", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
                    PostersPlugin.Log.LogInfo("[range day] touches du jeu bloquees pendant la fenetre");
                }
                catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] blocage des touches : " + e.Message); }
            }
        }
        // version complete d'une arme / d'un equipement (la plus equipee que connait le jeu), gardee en memoire
        internal static EFT.InventoryLogic.Item BestPreset(string tpl)
        {
            EFT.InventoryLogic.Item best; if (presetCache.TryGetValue(tpl, out best)) return best;
            try { var fp = typeof(EFT.ItemFactory).GetField("_itemPresets", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var dict = fp != null ? fp.GetValue(Comfort.Common.Singleton<EFT.ItemFactory>.Instance) as System.Collections.IDictionary : null; if (dict != null) foreach (var v in dict.Values) { var pi = v as EFT.InventoryLogic.Item; if (pi != null && pi.TemplateId.ToString() == tpl && (best == null || pi.GetAllItems().Count() > best.GetAllItems().Count())) best = pi; } } catch { }
            presetCache[tpl] = best; return best;
        }
        static readonly System.Collections.Generic.Dictionary<string, EFT.InventoryLogic.Item> presetCache = new System.Collections.Generic.Dictionary<string, EFT.InventoryLogic.Item>();
    }
    public class NextCards : MonoBehaviour { float t0; void Start() { t0 = Time.unscaledTime; } void Update() { if (Time.unscaledTime - t0 > 0.5f) { RangeDayUI.OpenNextCards(); Destroy(gameObject); } } }


    // ================= traduction de Range Day : le texte est ecrit en francais puis traduit a l'affichage =================
    // dos des cartes (rd_verso*.jpg) : seule partie encore utilisee de l ancien defi mystere 3D
    internal static class MysteryCards
    {
        static Texture2D verso; static readonly System.Collections.Generic.Dictionary<int, Texture2D> versos = new System.Collections.Generic.Dictionary<int, Texture2D>();
        // plusieurs dos de cartes : un au hasard a chaque tirage
        static readonly System.Collections.Generic.List<int> bag = new System.Collections.Generic.List<int>();
        internal static Texture2D RandomVerso()
        {
            int n = typeof(MysteryCards).Assembly.GetManifestResourceNames().Count(x => x.StartsWith("rd_verso"));
            // on pioche sans remise : jamais deux fois le meme avant d'avoir vu tous les autres
            if (bag.Count == 0) { for (int q = 1; q <= Math.Max(1, n); q++) bag.Add(q); }
            int pick = UnityEngine.Random.Range(0, bag.Count), k = bag[pick]; bag.RemoveAt(pick); Texture2D t;
            if (versos.TryGetValue(k, out t)) return t;
            try
            {
                using (var st = typeof(MysteryCards).Assembly.GetManifestResourceStream(k == 1 ? "rd_verso.jpg" : "rd_verso" + k + ".jpg"))
                {
                    if (st == null) return Verso();
                    var b = new byte[st.Length]; st.Read(b, 0, b.Length);
                    t = new Texture2D(2, 2, TextureFormat.RGB24, true); ImageConversion.LoadImage(t, b); versos[k] = t; return t;
                }
            }
            catch { return Verso(); }
        }
        internal static Texture2D Verso()
        {
            if (verso != null) return verso;
            try
            {
                using (var st = typeof(MysteryCards).Assembly.GetManifestResourceStream("rd_verso.jpg"))
                {
                    var b = new byte[st.Length]; st.Read(b, 0, b.Length);
                    verso = new Texture2D(2, 2, TextureFormat.RGB24, true); ImageConversion.LoadImage(verso, b);
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] verso : " + e.Message); }
            return verso;
        }
    }
    public class RDTranslate : MonoBehaviour
    {
        static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<System.Text.RegularExpressions.Regex, string>> table;
        static readonly System.Collections.Generic.Dictionary<string, string> cache = new System.Collections.Generic.Dictionary<string, string>();
        readonly System.Collections.Generic.Dictionary<TMP_Text, string> done = new System.Collections.Generic.Dictionary<TMP_Text, string>(); float next;
        internal static readonly string[] Codes = { "fr", "en", "de", "es", "it", "pt", "pl", "ru", "cs", "tr", "hu", "ro", "sk", "zh", "ja", "ko" };
        internal static readonly string[] LangNames = { "Auto", "Français", "English", "Deutsch", "Español", "Italiano", "Português", "Polski", "Русский", "Čeština", "Türkçe", "Magyar", "Română", "Slovenčina", "中文", "日本語", "한국어" };
        static string loaded;
        internal static string Code
        {
            get
            {
                var v = RangeTV.cLang != null ? RangeTV.cLang.Value : "Auto"; int i = Array.IndexOf(LangNames, v);
                if (i > 0) return Codes[i - 1]; if (v == "English") return "en";
                string c = "en"; try { c = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; } catch { }
                if (Array.IndexOf(Codes, c) < 0) c = "en";
                if (typeof(RDTranslate).Assembly.GetManifestResourceInfo("rd_" + c + ".txt") == null && c != "fr") c = "en";
                return c;
            }
        }
        internal static bool En { get { return Code != "fr"; } }
        static void Load()
        {
            table = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<System.Text.RegularExpressions.Regex, string>>();
            try
            {
                loaded = Code; var st0 = typeof(RDTranslate).Assembly.GetManifestResourceStream("rd_" + loaded + ".txt") ?? typeof(RDTranslate).Assembly.GetManifestResourceStream("rd_en.txt");
                using (var st = st0) using (var rd = new StreamReader(st, System.Text.Encoding.UTF8))
                {
                    var pairs = new System.Collections.Generic.List<string[]>(); string line;
                    while ((line = rd.ReadLine()) != null) { int k = line.IndexOf('='); if (k > 0) pairs.Add(new[] { line.Substring(0, k), line.Substring(k + 1) }); }
                    foreach (var pr in pairs.OrderByDescending(x => x[0].Length))
                        table.Add(new System.Collections.Generic.KeyValuePair<System.Text.RegularExpressions.Regex, string>(new System.Text.RegularExpressions.Regex("(?<![\\p{L}])" + System.Text.RegularExpressions.Regex.Escape(pr[0]) + "(?![\\p{L}])", System.Text.RegularExpressions.RegexOptions.CultureInvariant), pr[1]));
                }
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] traduction : " + e.Message); }
        }
        // le MOA devient un ecart en cm ramene a 100 m, plus parlant (1 MOA = 2,9 cm a 100 m)
        static readonly System.Text.RegularExpressions.Regex moa = new System.Text.RegularExpressions.Regex("(\\d+(?:[.,]\\d+)?)\\s*MOA");
        static string Moa(string s)
        {
            if (s.IndexOf("MOA", StringComparison.Ordinal) < 0) return s;
            s = moa.Replace(s, m => { float v; if (!float.TryParse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return m.Value; float cm = v * 2.91f; return (cm < 10f ? cm.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') : cm.ToString("0")) + " cm"; });
            return s.Replace("(MOA)", "(100 m)").Replace("MOA", "cm");
        }
        internal static string Tr(string s)
        {
            if (string.IsNullOrEmpty(s)) return s; if (!En) return Moa(s);
            if (table == null || loaded != Code) { cache.Clear(); Load(); }
            string o; if (cache.TryGetValue(s, out o)) return o;
            o = s; foreach (var kv in table) o = kv.Key.Replace(o, kv.Value.Replace("$", "$$"));
            var cd = Code; if (cd == "en" || cd == "zh" || cd == "ja" || cd == "ko") o = System.Text.RegularExpressions.Regex.Replace(o, "(\\d),(\\d)", "$1.$2");
            o = Moa(o);
            if (cache.Count > 4000) cache.Clear(); cache[s] = o; return o;
        }
        static readonly System.Collections.Generic.HashSet<TMP_FontAsset> cjkDone = new System.Collections.Generic.HashSet<TMP_FontAsset>(); static TMP_FontAsset[] cjkFonts; static string cjkFor;
        // chinois / japonais / coreen : on ajoute en secours les polices du jeu qui ont ces caracteres
        internal static void CjkFor(TMP_FontAsset f) { var c = Code; if (c == "zh" || c == "ja" || c == "ko") Cjk(f, c); }   // 1.1.16 : aussi pour les fenetres et le PC
        static void Cjk(TMP_FontAsset f, string code)
        {
            try
            {
                if (f == null) return;
                if (cjkFonts == null || cjkFor != code)
                {
                    cjkFor = code; cjkDone.Clear();
                    string want = code == "ja" ? "japan" : code == "ko" ? "kore" : "chin";
                    var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                    cjkFonts = all.Where(x => x != null && x.name.ToLowerInvariant().Contains(want)).Concat(all.Where(x => x != null && (x.name.ToLowerInvariant().Contains("cjk") || x.name.ToLowerInvariant().Contains("noto")))).Distinct().ToArray();
                    PostersPlugin.Log.LogInfo("[range day] polices " + code + " : " + string.Join(", ", cjkFonts.Select(x => x.name).ToArray()));
                }
                if (!cjkDone.Add(f)) return;
                if (f.fallbackFontAssetTable == null) f.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                foreach (var c in cjkFonts) if (c != f && !f.fallbackFontAssetTable.Contains(c)) f.fallbackFontAssetTable.Insert(0, c);
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[range day] police cjk : " + e.Message); }
        }
        void LateUpdate()
        {
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.1f;
            var cdc = Code; bool cjk = cdc == "zh" || cdc == "ja" || cdc == "ko";
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (cjk) Cjk(t.font, cdc);
                string last; var cur = t.text; if (done.TryGetValue(t, out last) && last == cur) continue;
                var tr = Tr(cur); if (tr != cur) t.text = tr; done[t] = tr;
            }
        }
    }
}