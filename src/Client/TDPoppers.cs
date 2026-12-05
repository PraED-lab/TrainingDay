using System;
using System.Collections.Generic;
using UnityEngine;
using EFT.Hideout.ShootingRange;

namespace PraEDLab.TrainingDay
{
    // 0.1.264 : poppers du parcours remplaces par le popper rouge 3D de PraED-lab (popper3d.bin, converti du GLB).
    // Le popper du jeu garde sa logique et ses colliders (invisibles) ; notre palette suit sa rotation.
    internal static class TDPoppers
    {
        class P { public FoldingPopperTarget fp; public Transform root, pivot; }
        static readonly List<P> list = new List<P>();
        static UnityEngine.Object builtFor; static float nextTry; static Material[] mats; static List<KeyValuePair<bool, KeyValuePair<Mesh, int>>> meshes; static Vector3 pivPos;

        internal static void Tick(UnityEngine.Object range)
        {
            if (range == null) { list.Clear(); builtFor = null; return; }
            if (builtFor != range && Time.unscaledTime > nextTry) { nextTry = Time.unscaledTime + 2f; Build((Component)range); }
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i]; if (p.fp == null || p.root == null || p.fp._target == null) continue;
                /* 0.1.266 : notre palette est accrochee a la piece mobile du popper du jeu : elle bouge exactement comme elle */
            }
        }

        static void Load()
        {
            if (meshes != null) return;
            var data = Res.Bytes("popper3d.bin"); int q = 0;
            Func<int> I = () => { int v = BitConverter.ToInt32(data, q); q += 4; return v; };
            Func<float> F = () => { float v = BitConverter.ToSingle(data, q); q += 4; return v; };
            var shL = StandTargets.LitShader ?? Shader.Find("Legacy Shaders/Diffuse");
            int nm = I(); mats = new Material[nm];
            for (int i = 0; i < nm; i++) { var c = new Color(F(), F(), F(), F()); var m = new Material(shL); m.color = c * 1.3f; m.mainTexture = Texture2D.whiteTexture; m.enableInstancing = true;   /* 0.1.277 : les 18 poppers dessines ensemble */ if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0f); mats[i] = m; }
            pivPos = new Vector3(F(), F(), F());
            int ng = I(); meshes = new List<KeyValuePair<bool, KeyValuePair<Mesh, int>>>();
            for (int g = 0; g < ng; g++)
            {
                bool mv = I() == 1; int mi = I(), nv = I(), ni = I();
                var v = new Vector3[nv]; var nn = new Vector3[nv]; var ix = new int[ni];
                for (int i = 0; i < nv; i++) v[i] = new Vector3(F(), F(), F());
                for (int i = 0; i < nv; i++) nn[i] = new Vector3(F(), F(), F());
                for (int i = 0; i < ni; i++) ix[i] = I();
                var mesh = new Mesh(); if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.vertices = v; mesh.normals = nn; mesh.triangles = ix; mesh.RecalculateBounds();
                meshes.Add(new KeyValuePair<bool, KeyValuePair<Mesh, int>>(mv, new KeyValuePair<Mesh, int>(mesh, mi)));
            }
        }

        static void Build(Component range)
        {
            try
            {
                var all = UnityEngine.Object.FindObjectsOfType<PopperTarget>(); if (all == null || all.Length == 0) return;
                Load(); builtFor = range;
                foreach (var p in list) if (p.root != null) UnityEngine.Object.Destroy(p.root.gameObject); list.Clear();
                var zone = RangeDay.Zone; Vector3 shoot = zone != null ? zone.bounds.center : range.transform.position;
                int hid = 0; Bounds vb = new Bounds(); bool vbOk = false;
                foreach (var pt in all)
                {
                    var fp = pt.GetComponent<FoldingPopperTarget>(); if (fp == null || fp._target == null) continue;
                    /* 0.1.265 : taille et sens copies du popper du jeu (avant : trop petit, de travers) */
                    Bounds b1 = new Bounds(); bool b1ok = false;
                    foreach (var r in pt.GetComponentsInChildren<Renderer>(true)) { if (!b1ok) { b1 = r.bounds; b1ok = true; } else b1.Encapsulate(r.bounds); r.enabled = false; hid++; }
                    if (!vbOk && b1ok) { vb = b1; vbOk = true; }
                    var hinge = fp._target.position; var pr = fp._target.parent != null ? fp._target.parent.rotation : Quaternion.identity;
                    var qU = pr * Quaternion.Euler(fp._targetUpRotation); var qD = pr * Quaternion.Euler(fp._targetDownRotation);
                    float ang; Vector3 axis; var qd = qD * Quaternion.Inverse(qU); qd.ToAngleAxis(out ang, out axis); axis.y = 0; if (axis.sqrMagnitude < 0.01f) axis = pt.transform.right; axis.Normalize();
                    var dir = Vector3.Cross(axis, Vector3.up).normalized; var toS = shoot - hinge; toS.y = 0; if (Vector3.Dot(dir, toS) < 0f) dir = -dir;
                    float floorY = b1ok ? b1.min.y : hinge.y - pivPos.y;
                    /* 0.1.267 : vrai sol sous la charniere (le bas du popper du jeu passe sous le sol : le socle s'enfoncait) */
                    { float best = float.MinValue; foreach (var h in Physics.RaycastAll(hinge + Vector3.up * 0.3f, Vector3.down, 3f)) { if (h.collider == null || h.collider.isTrigger || h.collider.transform.IsChildOf(pt.transform)) continue; if (h.point.y > best && h.point.y < hinge.y) best = h.point.y; } if (best > float.MinValue) floorY = best; } float hgt = b1ok ? b1.max.y - b1.min.y : 0.918f;   /* 0.1.269 : meme taille qu en 0.1.266 (validee), seul le socle remonte au sol */ float k = Mathf.Clamp(hgt / 0.918f, 0.5f, 3f);
                    var root = new GameObject("TrainingDay_popper").transform; root.rotation = Quaternion.LookRotation(dir, Vector3.up); root.localScale = Vector3.one * k;
                    root.position = new Vector3(hinge.x, floorY, hinge.z) - dir * 0f;
                    var pv = new GameObject("charniere").transform; pv.SetParent(root, false); pv.localPosition = pivPos;
                    { var hw = pv.position; var rw = root.rotation; var rup = qU;
                      pv.SetParent(fp._target, true);
                      pv.localRotation = Quaternion.Inverse(rup) * rw; pv.localPosition = fp._target.InverseTransformPoint(hw);
                      /* position et rotation exprimees dans la pose « debout » : on les recalcule comme si la piece etait debout */
                      var cur = fp._target.rotation; var lp = Quaternion.Inverse(rup) * (hw - fp._target.position); pv.localPosition = new Vector3(lp.x / fp._target.lossyScale.x, lp.y / fp._target.lossyScale.y, lp.z / fp._target.lossyScale.z); }
                    foreach (var kv in meshes)
                    {
                        var go = new GameObject("piece"); go.transform.SetParent(kv.Key ? pv : root, false);
                        go.AddComponent<MeshFilter>().sharedMesh = kv.Value.Key; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[kv.Value.Value];
                    }
                    list.Add(new P { fp = fp, root = root, pivot = pv });
                }
                PostersPlugin.Log.LogInfo("[poppers] " + list.Count + " poppers remplaces par le modele 3D (" + hid + " rendus du jeu caches, popper du jeu " + vb.size.ToString("F2") + " m, echelle x" + (vb.size.y / 0.918f).ToString("0.00") + ")");
            }
            catch (Exception e) { PostersPlugin.Log.LogWarning("[poppers] " + e); }
        }
    }
}
