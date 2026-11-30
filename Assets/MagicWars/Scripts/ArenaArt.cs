using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Decorative layer only. All original colliders and navigation data are retained.</summary>
    public static class ArenaArt
    {
        public const string RootName = "Acabado artístico · Torneo v2";
        static Material stone;
        public static Material StoneMaterial
        {
            get
            {
                if (!stone)
                {
                    var shader = Resources.Load<Shader>("Art/Stone");
                    stone = new Material(shader ? shader : Shader.Find("Universal Render Pipeline/Lit")) { name = "Piedra mate coloreada" };
                }
                return stone;
            }
        }
        static readonly Color Sand = new Color(.60f, .57f, .49f), Slate = new Color(.39f,.46f,.53f), Pale = new Color(.65f,.68f,.67f);

        public static void Apply(Transform map, ArenaMapId id)
        {
            if (map.Find(RootName)) return;
            var previous=map.Find("Acabado artístico · Torneo");
            if(previous){previous.gameObject.SetActive(false);ArenaWorld.Dispose(previous.gameObject);}
            var def = ArenaMaps.Get(id);
            var art = new GameObject(RootName).transform;
            art.SetParent(map, false);
            var originals = map.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in originals)
            {
                string n = r.name;
                if (n == "Baldosa" || n == "Adoquín" || n == "Losa de tierra" || n == "Losa") r.enabled = false;
                if (n.StartsWith("Losa ") && r.bounds.size.y < .3f) r.enabled = false;
            }
            Color ground = id == ArenaMapId.Aldea ? Sand : id == ArenaMapId.Mercado ? new Color(.52f,.55f,.58f) : id == ArenaMapId.Claustro ? new Color(.44f,.54f,.57f) : new Color(.49f,.52f,.56f);
            Box(art,"Juntas de piedra",new Vector3(0,.004f,0),new Vector3(def.HalfX*2,.012f,def.HalfZ*2),ground*.83f);
            Pavement(art, def.HalfX + .05f, def.HalfZ + .05f, ground, (int)id * 91 + 4);
            // A quiet inset rim replaces the chessboard's high contrast.
            Color rim = Color.Lerp(ground, Pale, .3f);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(art, "Banda de piedra", new Vector3(0,.032f,s * (def.HalfZ-.3f)), new Vector3(def.HalfX*2,.025f,.22f), rim);
                Box(art, "Banda de piedra", new Vector3(s*(def.HalfX-.3f),.032f,0), new Vector3(.22f,.025f,def.HalfZ*2), rim);
            }
            if (def.Big) TownDetails(art, def);
            else
            {
                foreach (var b in def.Blocks)
                    if (b.Kind == BlockKind.Tall && b.Size.x > 1)
                    {
                        var p = b.Center;
                        Box(art,"Zócalo tallado",p+Vector3.up*.35f,new Vector3(b.Size.x+.08f,.12f,b.Size.y+.08f),Pale);
                        Box(art,"Cornisa",p+Vector3.up*1.67f,new Vector3(b.Size.x+.15f,.13f,b.Size.y+.15f),Slate);
                    }
                // Pillars are outside the playable wall; they do not change the usable arena.
                for (int i=0;i<5;i++)
                {
                    float x = Mathf.Lerp(-def.HalfX,def.HalfX,i/4f);
                    Pillar(art,new Vector3(x,0,def.HalfZ+.85f),2.8f);
                    if (i<4) Arch(art,new Vector3(x,2.65f,def.HalfZ+.85f),def.HalfX*.5f,1.1f);
                }
            }
            for (int i=0;i<4;i++)
            {
                float x=(i%2==0?-1:1)*(def.HalfX+.8f), z=(i<2?-1:1)*(def.HalfZ+.6f);
                LowPoly.Blob("Roca del borde",art,Slate,new Vector3(x,-.35f,z),new Vector3(2,.8f,1.6f));
                for(int j=0;j<4;j++) LowPoly.Blob("Hiedra",art,new Color(.24f+j*.016f,.36f+j*.012f,.24f),new Vector3(x+(j-1.5f)*.22f,.7f,z),new Vector3(.7f,.4f,.6f));
            }
            foreach(float x in new[] {-def.HalfX*.65f,def.HalfX*.65f}) Banner(art,new Vector3(x,1.7f,def.HalfZ+.37f));
            CombineDecoration(art);
        }

        public static void Pavement(Transform root, float hx, float hz, Color color, int seed)
        {
            var rng = new System.Random(seed);
            var vertices = new List<Vector3>(); var indices = new List<int>(); var colors = new List<Color>();
            const float dx=1.38f, dz=.92f;
            int rows=Mathf.CeilToInt(2*hz/dz), cols=Mathf.CeilToInt(2*hx/dx)+1;
            for(int z=0;z<rows;z++) for(int x=0;x<cols;x++)
            {
                float x0=Mathf.Max(-hx,-hx+x*dx-(z%2)*dx*.5f), x1=Mathf.Min(hx,-hx+(x+1)*dx-(z%2)*dx*.5f);
                float z0=-hz+z*dz, z1=Mathf.Min(hz,z0+dz);
                if(x1-x0<.06f || z1-z0<.06f) continue;
                x0+=.01f; x1-=.01f; z0+=.01f; z1-=.01f;
                float cut=.03f+(float)rng.NextDouble()*.035f;
                cut=Mathf.Min(cut,(x1-x0)*.2f,(z1-z0)*.2f);
                float tint=.92f+(float)rng.NextDouble()*.14f;
                Color c=(color*tint).linear; c.a=1;
                Vector3[] p={new Vector3(x0+cut,.016f,z0),new Vector3(x1-cut,.016f,z0),new Vector3(x1,.016f,z0+cut),new Vector3(x1,.016f,z1-cut),new Vector3(x1-cut,.016f,z1),new Vector3(x0+cut,.016f,z1),new Vector3(x0,.016f,z1-cut),new Vector3(x0,.016f,z0+cut)};
                for(int k=0;k<8;k++)
                {
                    int n=vertices.Count; vertices.Add(new Vector3((x0+x1)/2,.019f,(z0+z1)/2)); vertices.Add(p[(k+1)%8]); vertices.Add(p[k]);
                    colors.Add(c); colors.Add(c); colors.Add(c); indices.Add(n); indices.Add(n+1); indices.Add(n+2);
                }
            }
            var mesh=new Mesh {name="Losas biseladas",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var floor=new GameObject("Pavimento artesanal",typeof(MeshFilter),typeof(MeshRenderer));floor.transform.SetParent(root,false);
            floor.GetComponent<MeshFilter>().sharedMesh=mesh;floor.GetComponent<MeshRenderer>().sharedMaterial=StoneMaterial;
            floor.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void TownDetails(Transform art,ArenaMapDef def)
        {
            Color timber=new Color(.28f,.23f,.21f), trim=new Color(.65f,.61f,.51f);
            foreach(var b in def.Blocks)
            {
                var p=b.Center;
                if(b.Kind==BlockKind.Tall && b.Size.x*b.Size.y>5)
                {
                    float front=p.z-b.Size.y*.5f-.015f;
                    foreach(float s in new[]{-1f,1f})
                    {
                        Box(art,"Viga de fachada",new Vector3(p.x+s*(b.Size.x*.5f-.08f),.9f,front),new Vector3(.16f,1.8f,.12f),timber);
                        Box(art,"Marco de puerta",new Vector3(p.x+s*.44f,.57f,front-.03f),new Vector3(.1f,1.14f,.16f),timber);
                    }
                    Box(art,"Dintel",new Vector3(p.x,1.14f,front-.03f),new Vector3(.98f,.14f,.16f),timber);
                    Box(art,"Zócalo",new Vector3(p.x,.16f,front),new Vector3(b.Size.x,.25f,.08f),trim);
                    Box(art,"Viga horizontal",new Vector3(p.x,1.65f,front),new Vector3(b.Size.x,.13f,.1f),timber);
                    float winX=p.x+b.Size.x*.22f;
                    Box(art,"Alféizar",new Vector3(winX,.81f,front-.05f),new Vector3(.9f,.12f,.2f),trim);
                    Box(art,"Ventana parteluz",new Vector3(winX,1.1f,front-.05f),new Vector3(.055f,.5f,.05f),trim);
                    // Short ridge tiles break up the roof without adding visual noise to combat.
                    bool along=b.Size.x>=b.Size.y; float span=along?b.Size.y:b.Size.x, length=along?b.Size.x:b.Size.y;
                    int count=Mathf.CeilToInt(length/.65f);
                    for(int k=0;k<count;k++)
                    {
                        float a=(k+.5f)/count*length-length*.5f;
                        Color tile=def.Id==ArenaMapId.Aldea?new Color(.61f+k%3*.025f,.30f,.19f):new Color(.30f,.39f+k%3*.015f,.48f);
                        Box(art,"Caballete",p+new Vector3(along?a:0,1.8f+(span+.3f)*.5f,along?0:a),along?new Vector3(length/count-.025f,.12f,.26f):new Vector3(.26f,.12f,length/count-.025f),tile);
                    }
                }
                if(b.Name=="Caja")
                    foreach(float s in new[]{-1f,1f})
                    {
                        Box(art,"Cincha de caja",p+new Vector3(s*.3f,.56f,0),new Vector3(.09f,.025f,.88f),timber);
                        Box(art,"Cincha de caja",p+new Vector3(s*.3f,.28f,-.46f),new Vector3(.09f,.55f,.025f),timber);
                    }
            }
        }

        public static GameObject Box(Transform parent,string name,Vector3 p,Vector3 scale,Color color)
            => ArenaWorld.Shape(name,PrimitiveType.Cube,p,scale,LowPoly.Matte(color),parent,false);

        public static void Pillar(Transform root,Vector3 p,float height)
        {
            Box(root,"Base de pilar",p+Vector3.up*.15f,new Vector3(1,.3f,1),Pale);
            for(int i=0;i<5;i++) Box(root,"Sillar",p+Vector3.up*(.3f+(i+.5f)*(height-.5f)/5),new Vector3(.65f,(height-.5f)/5-.025f,.65f),Color.Lerp(Pale,Slate,i%2*.16f));
            Box(root,"Capitel",p+Vector3.up*height,new Vector3(.95f,.22f,.95f),Pale);
        }

        public static void Arch(Transform root,Vector3 start,float width,float height)
        {
            for(int i=0;i<13;i++)
            {
                float a=Mathf.PI*i/13+.006f,b=Mathf.PI*(i+1)/13-.006f;
                Vector3 P(float angle,float thick,float z)=>start+new Vector3(width*.5f-Mathf.Cos(angle)*(width*.5f+thick),Mathf.Sin(angle)*(height+thick),z);
                var corners=new[]{P(a,0,-.24f),P(b,0,-.24f),P(b,.32f,-.24f),P(a,.32f,-.24f),P(a,0,.24f),P(b,0,.24f),P(b,.32f,.24f),P(a,.32f,.24f)};
                int[] faces={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5};
                var vertices=new Vector3[faces.Length];var indices=new int[faces.Length];for(int j=0;j<faces.Length;j++){vertices[j]=corners[faces[j]];indices[j]=j;}
                var mesh=new Mesh{name="Dovela taillada",vertices=vertices,triangles=indices};mesh.RecalculateNormals();mesh.RecalculateBounds();
                var o=new GameObject("Dovela",typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(root,false);o.GetComponent<MeshFilter>().sharedMesh=mesh;o.GetComponent<MeshRenderer>().sharedMaterial=LowPoly.Matte(Pale);
            }
        }

        public static void Banner(Transform root,Vector3 p)
        {
            var g=new GameObject("Estandarte del torneo").transform;g.SetParent(root,false);g.localPosition=p;
            Box(g,"Tela azul",new Vector3(0,-.5f,0),new Vector3(.72f,1.12f,.045f),new Color(.20f,.34f,.48f));
            var crest=Box(g,"Emblema",new Vector3(0,-.5f,-.035f),new Vector3(.22f,.34f,.02f),new Color(.78f,.83f,.78f));crest.transform.localRotation=Quaternion.Euler(0,0,45);
            Box(g,"Varilla",new Vector3(0,.1f,0),new Vector3(.95f,.06f,.08f),new Color(.35f,.29f,.24f));
        }

        // Merge static decorations by material. Pavement already has a single vertex-coloured mesh.
        public static void CombineDecoration(Transform root)
        {
            var batches=new Dictionary<Material,List<CombineInstance>>();var remove=new List<GameObject>();
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if(mf.name=="Pavimento artesanal")continue;
                var r=mf.GetComponent<MeshRenderer>();if(!r || !mf.sharedMesh)continue;
                if(!batches.TryGetValue(r.sharedMaterial,out var list))batches[r.sharedMaterial]=list=new List<CombineInstance>();
                list.Add(new CombineInstance{mesh=mf.sharedMesh,transform=root.worldToLocalMatrix*mf.transform.localToWorldMatrix});remove.Add(mf.gameObject);
            }
            foreach(var pair in batches)
            {
                var mesh=new Mesh{name="Decoración agrupada",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray());
                var go=new GameObject("Acabado "+pair.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
            foreach(var go in remove){go.SetActive(false);ArenaWorld.Dispose(go);}
        }
    }
}
