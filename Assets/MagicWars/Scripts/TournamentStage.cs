using UnityEngine;

namespace MagicWars
{
    /// <summary>A real 3D courtyard behind menus. Rendered once, with no baked-in text or controls.</summary>
    public static class TournamentStage
    {
        static RenderTexture texture;
        public static Texture Texture => texture;
        public static void Render(Transform owner)
        {
            if(texture && texture.IsCreated())return;
            var root=new GameObject("Patio de presentación").transform;root.SetParent(owner,false);root.position=new Vector3(400,-300,450);
            ArenaArt.Pavement(root,16,15,new Color(.43f,.49f,.55f),215);
            var blue=new Color(.25f,.35f,.44f);
            ArenaArt.Box(root,"Base",new Vector3(0,-.15f,0),new Vector3(32,.3f,30),blue);
            for(int i=0;i<5;i++)
            {
                float x=-12+i*6;
                ArenaArt.Pillar(root,new Vector3(x,0,-6),5.2f);
                if(i<4)ArenaArt.Arch(root,new Vector3(x,4.95f,-6),6,1.7f);
                ArenaArt.Banner(root,new Vector3(x,3,-5.5f));
                LowPoly.Blob("Arbusto",root,new Color(.23f,.34f,.29f),new Vector3(x+.8f,.45f,-5),new Vector3(2,.9f,1.2f));
            }
            for(int i=0;i<4;i++)ArenaArt.Box(root,"Escalón",new Vector3(0,.12f+i*.16f,-8-i*.7f),new Vector3(25,.25f,.9f),new Color(.48f,.53f,.57f));
            for(int i=0;i<6;i++)ArenaArt.Box(root,"Silueta de torre",new Vector3(-20+i*8,3,-14),new Vector3(4,6+i%3*2,3),new Color(.26f,.34f,.43f));
            ArenaArt.CombineDecoration(root);
            var light=new GameObject("Luz del patio").AddComponent<Light>();light.transform.SetParent(root,false);light.transform.localPosition=new Vector3(-2,6,3);light.type=LightType.Point;light.range=24;light.intensity=12;light.color=new Color(.78f,.86f,1);
            var cam=new GameObject("Vista del patio").AddComponent<Camera>();cam.transform.SetParent(root,false);cam.enabled=false;cam.fieldOfView=49;
            cam.transform.localPosition=new Vector3(0,2.4f,8);cam.transform.LookAt(root.position+new Vector3(0,2.2f,-4));
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.24f,.33f,.44f);cam.farClipPlane=60;
            texture=new RenderTexture(1600,1000,24){name="Patio de presentación",antiAliasing=4};texture.Create();cam.targetTexture=texture;cam.Render();cam.targetTexture=null;
            root.gameObject.SetActive(false);
        }
        public static void Release(){if(texture){texture.Release();Object.Destroy(texture);texture=null;}}
    }
}
