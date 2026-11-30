using UnityEngine;

namespace MagicWars
{
    public static class SpellSculptures
    {
        public static void Executioner(Transform root)
        {
            Color cloth=new Color(.18f,.13f,.27f),edge=new Color(.36f,.24f,.48f),face=new Color(.06f,.06f,.13f);
            LowPoly.Limb("Manto espectral",root,cloth,new Vector3(0,.15f,0),new Vector3(0,1.32f,0),.42f,.22f,7);
            LowPoly.Blob("Capucha del verdugo",root,edge,new Vector3(0,1.48f,0),new Vector3(.52f,.56f,.46f),default,7,5);
            LowPoly.Blob("Hueco de la capucha",root,face,new Vector3(0,1.47f,.18f),new Vector3(.32f,.33f,.12f));
            foreach(float s in new[]{-1f,1f})
            {
                LowPoly.Blob("Ojo espectral",root,new Color(.75f,.66f,1),new Vector3(s*.08f,1.51f,.245f),new Vector3(.075f,.025f,.025f));
                LowPoly.Spike("Faldón",root,cloth,new Vector3(s*.27f,.62f,0),new Vector3(s*.42f,.02f,-.13f),.16f,4);
                LowPoly.Limb("Brazo espectral",root,edge,new Vector3(s*.23f,1.15f,0),new Vector3(s*.43f,.93f,.25f),.11f,.06f,6);
            }
        }
        public static void Hammer(Transform head)
        {
            head.GetComponent<MeshFilter>().sharedMesh=LowPoly.Ellipsoid(6,4);
            Color metal=new Color(.38f,.32f,.27f),mark=new Color(.9f,.65f,.32f);
            LowPoly.Limb("Banda de piedra",head,metal,new Vector3(0,-.48f,0),new Vector3(0,.48f,0),.32f,.32f,6);
            foreach(float s in new[]{-1f,1f})
                LowPoly.Spike("Runas del martillo",head,mark,new Vector3(s*.32f,.05f,.27f),new Vector3(s*.1f,.26f,.39f),.07f,3);
        }
        public static void Flower(Transform bottom,Transform top,Transform root)
        {
            bottom.GetComponent<MeshFilter>().sharedMesh=LowPoly.Ellipsoid(9,5);
            top.GetComponent<MeshFilter>().sharedMesh=LowPoly.Ellipsoid(9,5);
            var tooth=new Color(.97f,.9f,.69f);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI*2/8;var edge=new Vector3(Mathf.Cos(a)*.4f,0,Mathf.Sin(a)*.4f);
                LowPoly.Spike("Diente superior",top,tooth,edge+Vector3.down*.1f,edge+Vector3.down*.9f,.07f,4);
                LowPoly.Spike("Diente inferior",bottom,tooth,edge+Vector3.up*.1f,edge+Vector3.up*.85f,.07f,4);
                var leaf=LowPoly.Blob("Hoja de la flor",root,new Color(.28f,.46f,.18f),new Vector3(Mathf.Cos(a)*.28f,.28f,Mathf.Sin(a)*.28f),new Vector3(.16f,.055f,.48f),new Vector3(-20,a*Mathf.Rad2Deg,0),6,3);
            }
        }
    }
}
