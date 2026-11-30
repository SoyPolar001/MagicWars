using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MagicWars.Editor
{
    public static class ArtBuild
    {
        [MenuItem("Magic Wars/Aplicar acabado artístico y exportar")]
        public static void Build()
        {
            try { Prepare(); BuildTools.BuildWindows(); }
            catch(Exception ex){Debug.LogException(ex);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
        }
        [MenuItem("Magic Wars/Aplicar acabado artístico a las cuatro arenas")]
        public static void Prepare()
        {
            const string folder="Assets/MagicWars/Arenas/Acabado";
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();ArenaWorld.EnsureMaterials();
            var report=new List<string>();
            foreach(var id in ArenaMaps.Every)
            {
                string path="Assets/MagicWars/Resources/Arenas/"+ArenaMapView.PrefabName(id)+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var before=root.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled).Select(c=>(c,c.transform.localToWorldMatrix,c.bounds)).ToArray();
                    ArenaArt.Apply(root.transform,id);
                    if(root.GetComponentsInChildren<Collider>(true).Count(c=>c.enabled)!=before.Length || before.Any(p=>!p.c || !p.c.enabled || p.c.transform.localToWorldMatrix!=p.localToWorldMatrix))
                        throw new Exception("El acabado alteró las colisiones: "+id);
                    report.Add("PASS: "+id+" conserva "+before.Length+" colisiones activas y sus transformaciones");
                    int index=0;
                    foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true))
                        if(mf.sharedMesh && !AssetDatabase.Contains(mf.sharedMesh))
                            AssetDatabase.CreateAsset(mf.sharedMesh,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+id+"-malla-"+(index++)+".asset"));
                    index=0;
                    foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                        foreach(var mat in r.sharedMaterials)
                            if(mat && !AssetDatabase.Contains(mat))AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+id+"-material-"+(index++)+".mat"));
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            int spells=0;
            foreach(var e in ArenaSession.Selectable)
            {
                var go=new GameObject("Validación del guardián");
                try
                {
                    if(!Guardians.Build(e,go.transform,null,ArenaWorld.Fire) || !go.GetComponent<GuardianMotion>())throw new Exception("Falta el rig: "+e);
                    if(!go.transform.Find("Cabeza"))throw new Exception("Falta la cabeza: "+e);
                    foreach(var spell in SpellBook.ForElement(e)){if(string.IsNullOrWhiteSpace(SpellDesign.Tip(spell)))throw new Exception("Falta la ficha: "+spell);spells++;}
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
            }
            if(spells!=40)throw new Exception("El catálogo debe conservar cuarenta ataques");
            report.Add("PASS: ocho guardianes articulados y cuarenta fichas tácticas");
            AssetDatabase.SaveAssets();Directory.CreateDirectory("PrototypeChecks/arte");File.WriteAllLines("PrototypeChecks/arte/validacion.txt",report.Concat(new[]{"RESULT: PASS"}));
            Debug.Log("ART_VALIDATION_PASSED");
        }
    }
}
