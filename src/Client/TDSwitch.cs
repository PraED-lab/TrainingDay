using System;
using System.Collections.Generic;
using UnityEngine;

namespace PraEDLab.TrainingDay
{
    // ===== interrupteur de la lumiere du stand, au mur a cote du pas de tir =====
    // 0.1.247 : vrai modele 3D de PraED-lab (boitier, vis, bascule qui pivote, LED), converti du GLB en switch3d.bin
    internal static class TDSwitch
    {
        static GameObject sw; static Transform rocker; static Collider col; static Material led; static UnityEngine.Object builtFor; static bool tried;
        static float animT0 = -1f, nextTry, fromA, toA; static bool lastNight;
        const float OnA = -16f, OffA = 16f;
        internal static bool Looking;   /* 0.1.248 : on regarde l interrupteur : la touche F ne va pas au jeu (sortait l arme) */

        static bool Night { get { return RangeTV.cNight != null && RangeTV.cNight.Value; } }

        internal static void Tick(UnityEngine.Object range)
        {
            if (range == null) { Looking = false; if (sw != null) { UnityEngine.Object.Destroy(sw); sw = null; } return; }
            if (sw == null && (builtFor != range || !tried) && Time.unscaledTime > nextTry) { nextTry = Time.unscaledTime + 2f; if (RangeDay.Zone != null) { builtFor = range; tried = true; Build(((Component)range).transform); } }
            if (sw == null) return;
            bool n = Night;
            if (n != lastNight && animT0 < 0f) { fromA = lastNight ? OffA : OnA; toA = n ? OffA : OnA; animT0 = Time.unscaledTime; lastNight = n; }   /* bascule aussi si la lune du PDA change */
            float a = n ? OffA : OnA;
            if (animT0 >= 0f) { float k = Mathf.Clamp01((Time.unscaledTime - animT0) / 0.4f); a = Mathf.Lerp(fromA, toA, 1f - (1f - k) * (1f - k)); if (k >= 1f) animT0 = -1f; }
            rocker.localRotation = Quaternion.Euler(a, 0f, 0f);
            if (led != null) led.color = n && animT0 < 0f ? new Color(0.25f, 1f, 0.3f, 1f) : new Color(0.02f, 0.06f, 0.02f, 1f);
            var cam = Camera.main; bool look = false;
            if (cam != null && !RangeDayUI.IsOpen) { RaycastHit h; if (col.Raycast(new Ray(cam.transform.position, cam.transform.forward), out h, 2.5f)) look = true; }
            Looking = look;
            if (look && Input.GetKeyDown(KeyCode.F))
            {
                bool to = !n; RangeTV.cNight.Value = to;
                try { RangeGame.Snd(EFT.UI.EUISoundType.MenuCheckBox); } catch { }
                PostersPlugin.Log.LogInfo("[interrupteur] lumiere du stand " + (to ? "coupee" : "allumee"));
            }
        }

        static void Build(Transform rangeT)
        {
            try
            {
                var zone = RangeDay.Zone; if (zone == null) return;
                var c = zone.bounds.center; var fwd = rangeT.position - c; fwd.y = 0; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
                var right = Vector3.Cross(Vector3.up, fwd); float y = zone.bounds.min.y + 1.75f; var o = new Vector3(c.x, y, c.z);
                RaycastHit best = default(RaycastHit); bool ok = false;
                foreach (var d in new[] { -right, right })
                    foreach (var h in Physics.RaycastAll(o, d, 10f))
                    {
                        if (h.collider == null || h.collider.isTrigger || h.collider.GetComponentInParent<EFT.Player>() != null) continue;
                        if (Mathf.Abs(h.normal.y) > 0.3f) continue;
                        if (!ok || h.distance < best.distance) { best = h; ok = true; }
                    }
                if (!ok) { PostersPlugin.Log.LogWarning("[interrupteur] pas de mur trouve a cote du pas de tir"); return; }
                // meme emplacement valide : 80 cm a gauche sur le mur vert, au-dessus du support de la rambarde
                var rgt = Quaternion.LookRotation(-best.normal, Vector3.up) * Vector3.right;
                Vector3 p = best.point, nrm = best.normal; var want = best.point - rgt * 0.8f; RaycastHit h2;
                if (Physics.Raycast(want + best.normal * 1.2f, -best.normal, out h2, 2.5f) && !h2.collider.isTrigger) { p = h2.point; nrm = h2.normal; } else p = want;
                /* 0.1.250 : recule de 1,2 m (vers l arriere du pas de tir), hors de la zone du message « essayer votre arme » */
                { var back = Vector3.ProjectOnPlane(-fwd, nrm).normalized; var w2 = p + back * 1.2f; RaycastHit h3;
                  if (Physics.Raycast(w2 + nrm * 1.2f, -nrm, out h3, 2.5f) && !h3.collider.isTrigger && Mathf.Abs(h3.normal.y) < 0.3f) { p = h3.point; nrm = h3.normal; } else p = w2; }

                sw = new GameObject("TrainingDay_interrupteur"); sw.transform.position = p + nrm * 0.002f; sw.transform.rotation = Quaternion.LookRotation(nrm, Vector3.up);
                var pv = new GameObject("bascule").transform; pv.SetParent(sw.transform, false);
                var shL = StandTargets.LitShader ?? Shader.Find("Legacy Shaders/Diffuse");
                var data = Res.Bytes("switch3d.bin"); int q = 0;
                Func<int> I = () => { int v = BitConverter.ToInt32(data, q); q += 4; return v; };
                Func<float> F = () => { float v = BitConverter.ToSingle(data, q); q += 4; return v; };
                int nm = I(); var mats = new Material[nm];
                for (int i = 0; i < nm; i++)
                {
                    var col4 = new Color(F(), F(), F(), F());
                    if (i == 1) { led = new Material(Shader.Find("Unlit/Color") ?? shL); led.color = col4; mats[i] = led; continue; }   /* la LED : couleur pilotee, visible dans le noir */
                    var m = new Material(shL); m.color = col4 * 1.6f; m.mainTexture = Texture2D.whiteTexture; if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0f); mats[i] = m;
                }
                pv.localPosition = new Vector3(F(), F(), F());
                int ng = I(), tris = 0;
                for (int g = 0; g < ng; g++)
                {
                    bool rk = I() == 1; int mi = I(), nv = I(), ni = I();
                    var v = new Vector3[nv]; var nn = new Vector3[nv]; var ix = new int[ni];
                    for (int i = 0; i < nv; i++) v[i] = new Vector3(F(), F(), F());
                    for (int i = 0; i < nv; i++) nn[i] = new Vector3(F(), F(), F());
                    for (int i = 0; i < ni; i++) ix[i] = I();
                    var mesh = new Mesh(); if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.vertices = v; mesh.normals = nn; mesh.triangles = ix; mesh.RecalculateBounds();
                    var go = new GameObject("piece" + g); go.transform.SetParent(rk ? pv : sw.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[mi]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; tris += ni / 3;
                }
                rocker = pv; lastNight = Night; rocker.localRotation = Quaternion.Euler(lastNight ? OffA : OnA, 0, 0);
                var bc = sw.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0, 0.018f); bc.size = new Vector3(0.14f, 0.2f, 0.04f); bc.isTrigger = true; col = bc;
                PostersPlugin.Log.LogInfo("[interrupteur] modele 3D pose (" + ng + " pieces, " + tris + " triangles) sur " + (h2.collider != null ? h2.collider.name : best.collider.name));
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[interrupteur] pose : " + e); if (sw != null) UnityEngine.Object.Destroy(sw); sw = null; }
        }
    }
}
