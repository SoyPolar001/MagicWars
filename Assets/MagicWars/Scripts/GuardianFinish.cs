using UnityEngine;

namespace MagicWars
{
    /// <summary>Readable faces and garment construction on the same eight authored animal silhouettes.</summary>
    public static class GuardianFinish
    {
        public static void Apply(Transform body,Element element)
        {
            if(element==Element.Fire)SculptFoxTail(body);
            var head=body.Find("Cabeza");if(!head)return;
            head.localScale=Vector3.one*(element==Element.Fire?1.28f:element==Element.Water?1.04f:1.12f);
            if(element!=Element.Water)
            {
                foreach(string name in new[]{"Ojo derecho","Ojo izquierdo"})
                {
                    var eye=head.Find(name);if(!eye)continue;
                    Vector3 p=eye.localPosition, s=eye.localScale;float side=Mathf.Sign(p.x);
                    Color white=new Color(.92f,.88f,.73f), iris=element==Element.Shadow?new Color(.55f,.69f,.5f):element==Element.Ice?new Color(.27f,.55f,.63f):new Color(.66f,.58f,.26f);
                    LowPoly.Blob("Esclerótica",head,white,p-Vector3.forward*.008f,new Vector3(s.x*1.28f,Mathf.Max(s.y*1.5f,.035f),s.z*.75f),eye.localEulerAngles,8,4);
                    LowPoly.Blob("Iris",head,iris,p+new Vector3(side*.004f,0,.006f),new Vector3(s.x*.56f,Mathf.Max(s.y*1.2f,.026f),s.z*.8f),eye.localEulerAngles,7,4);
                    eye.localPosition+=Vector3.forward*.015f;eye.localScale=new Vector3(s.x*.25f,Mathf.Max(s.y,.021f),s.z*.7f);
                    LowPoly.Blob("Ceja",head,new Color(.19f,.14f,.12f),p+new Vector3(0,Mathf.Max(s.y,.022f),.003f),new Vector3(s.x*1.4f,.017f,s.z*.8f),new Vector3(0,0,-side*8),6,3);
                }
            }
            // Small cuffs and kneecaps soften the original straight polygon tubes without widening the hitbox.
            var parts=body.GetComponentsInChildren<MeshFilter>();
            foreach(var part in parts)
            {
                string n=part.name;
                if(n=="Pantalón" || n=="Pantalón corto" || n.StartsWith("Antebrazo") || n.StartsWith("Manga"))
                {
                    float ratio=1;
                    var mesh=part.sharedMesh;
                    if(mesh && mesh.name.StartsWith("prisma"))
                    {
                        var v=mesh.vertices;float bottom=0,top=0;
                        foreach(var x in v){float r=new Vector2(x.x,x.z).magnitude;if(x.y<.1f)bottom=Mathf.Max(bottom,r);else if(x.y>.9f)top=Mathf.Max(top,r);}
                        if(bottom>.01f)ratio=top/bottom;
                        part.sharedMesh=Garment(ratio);
                    }
                }
            }
        }
        static readonly System.Collections.Generic.Dictionary<int,Mesh> garments=new System.Collections.Generic.Dictionary<int,Mesh>();
        static Mesh foxTail;
        static void SculptFoxTail(Transform body)
        {
            var keep=body.Find("Cola 3");if(!keep)return;
            var remove=new System.Collections.Generic.List<GameObject>();
            foreach(Transform t in body)
                if(t!=keep && (t.name.Contains("cola") || t.name.StartsWith("Cola ") || t.name.StartsWith("Mechón lateral")))remove.Add(t.gameObject);
            foreach(var o in remove){o.SetActive(false);ArenaWorld.Dispose(o);}
            if(!foxTail)
            {
                Vector3[] centers={new Vector3(.1f,.86f,-.2f),new Vector3(.29f,.74f,-.35f),new Vector3(.59f,.88f,-.40f),new Vector3(.71f,1.15f,-.38f),new Vector3(.65f,1.40f,-.29f),new Vector3(.51f,1.68f,-.18f)};
                float[] radii={.08f,.18f,.27f,.25f,.16f,.005f};
                var vertices=new System.Collections.Generic.List<Vector3>();var fur=new System.Collections.Generic.List<int>();var tip=new System.Collections.Generic.List<int>();
                Vector3 P(int j,int k)
                {
                    Vector3 tangent=(centers[Mathf.Min(j+1,5)]-centers[Mathf.Max(0,j-1)]).normalized;
                    Vector3 normal=Vector3.Cross(tangent,Vector3.forward).normalized,binormal=Vector3.Cross(normal,tangent);
                    float a=k*Mathf.PI*2/9;return centers[j]+(normal*Mathf.Cos(a)+binormal*Mathf.Sin(a)*.85f)*radii[j];
                }
                void Tri(Vector3 a,Vector3 b,Vector3 c,bool cream){int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);var list=cream?tip:fur;list.Add(n);list.Add(n+1);list.Add(n+2);}
                for(int j=0;j<5;j++)for(int k=0;k<9;k++)
                {
                    bool cream=j>=4 || j==3 && k%3==0;
                    Tri(P(j,k),P(j+1,k),P(j,k+1),cream);Tri(P(j,k+1),P(j+1,k),P(j+1,k+1),cream);
                }
                foxTail=new Mesh{name="Cola de zorro esculpida",subMeshCount=2};foxTail.SetVertices(vertices);foxTail.SetTriangles(fur,0);foxTail.SetTriangles(tip,1);foxTail.RecalculateNormals();foxTail.RecalculateBounds();
            }
            keep.localPosition=Vector3.zero;keep.localRotation=Quaternion.identity;keep.localScale=Vector3.one;
            keep.GetComponent<MeshFilter>().sharedMesh=foxTail;keep.GetComponent<MeshRenderer>().sharedMaterials=new[]{LowPoly.Matte(new Color(.88f,.43f,.16f)),LowPoly.Matte(new Color(.96f,.88f,.72f))};
        }
        static Mesh Garment(float top)
        {
            int key=Mathf.RoundToInt(top*1000);if(garments.TryGetValue(key,out var found)&&found)return found;
            const int sides=8;var verts=new System.Collections.Generic.List<Vector3>();var inds=new System.Collections.Generic.List<int>();
            float[] levels={0,.12f,.55f,.9f,1},radii={.9f,1,Mathf.Lerp(1,top,.55f)*1.1f,top,top*.9f};
            Vector3 P(int row,int i){float a=i*Mathf.PI*2/sides;return new Vector3(Mathf.Cos(a)*radii[row],levels[row],Mathf.Sin(a)*radii[row]);}
            void Tri(Vector3 a,Vector3 b,Vector3 c){int n=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);inds.Add(n);inds.Add(n+1);inds.Add(n+2);}
            for(int j=0;j<4;j++)for(int i=0;i<sides;i++){Tri(P(j,i),P(j+1,i),P(j,i+1));Tri(P(j,i+1),P(j+1,i),P(j+1,i+1));}
            for(int i=0;i<sides;i++){Tri(Vector3.zero,P(0,i),P(0,i+1));Tri(Vector3.up,P(4,i+1),P(4,i));}
            var m=new Mesh{name="Ropa facetada"};m.SetVertices(verts);m.SetTriangles(inds,0);m.RecalculateNormals();m.RecalculateBounds();garments[key]=m;return m;
        }
    }
}
