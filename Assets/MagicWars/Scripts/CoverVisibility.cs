using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Only the view changes: roofs and walls fade when they cover a human player. Physics stays intact.</summary>
    public sealed class CoverVisibility : MonoBehaviour
    {
        sealed class Cover { public Renderer r;public Material original,fade;public float opacity=1;public bool hidden; }
        readonly List<Cover> covers=new List<Cover>();
        float nextCheck;
        public int OccludedCount { get { int n=0;foreach(var c in covers)if(c.opacity<.95f)n++;return n; } }
        void Start()
        {
            foreach(var r in GetComponentsInChildren<MeshRenderer>())
            {
                string n=r.name.ToLowerInvariant();
                if(n.StartsWith("tejado") || n.StartsWith("casa") || n=="granero" || n=="almacén" || n=="taller" || n=="cobertizo")
                    covers.Add(new Cover{r=r,original=r.sharedMaterial});
            }
        }
        void LateUpdate()
        {
            var cam=Camera.main;if(!cam)return;
            if(Time.unscaledTime>=nextCheck)
            {
                nextCheck=Time.unscaledTime+.08f;
                foreach(var c in covers)
                {
                    c.hidden=false;if(!c.r)continue;
                    foreach(var w in ArenaWorld.Wizards)
                    {
                        if(!w || w.IsDead || !w.IsLocalPlayer)continue;
                        Vector3 target=w.transform.position+Vector3.up*.65f,delta=target-cam.transform.position;
                        if(c.r.bounds.IntersectRay(new Ray(cam.transform.position,delta.normalized),out float d) && d<delta.magnitude-.2f){c.hidden=true;break;}
                    }
                }
            }
            foreach(var c in covers)
            {
                if(!c.r)continue;
                c.opacity=Mathf.MoveTowards(c.opacity,c.hidden?.13f:1,Time.unscaledDeltaTime*5);
                if(c.opacity>=.999f){c.r.sharedMaterial=c.original;continue;}
                if(!c.fade){c.fade=new Material(ArenaArt.StoneMaterial){name="Visibilidad de cobertura",color=c.original.color};}
                c.fade.SetFloat("_Opacity",c.opacity);c.r.sharedMaterial=c.fade;
            }
        }
        void OnDisable(){foreach(var c in covers)if(c.r)c.r.sharedMaterial=c.original;}
        void OnDestroy(){foreach(var c in covers)if(c.fade)Destroy(c.fade);}
    }
}
