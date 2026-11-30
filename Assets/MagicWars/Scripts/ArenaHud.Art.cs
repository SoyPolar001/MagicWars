using UnityEngine;
namespace MagicWars
{
    public sealed partial class ArenaHud
    {
        static Texture2D artLeftFade,artBottomFade;
        static Texture2D ArtFade(bool left)
        {
            var existing=left?artLeftFade:artBottomFade;if(existing)return existing;
            var texture=new Texture2D(left?128:1,left?1:128,TextureFormat.RGBA32,false){name="Sombra suave de interfaz",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[128];for(int i=0;i<128;i++)pixels[i]=new Color(.035f,.055f,.09f,(1-i/127f)*(left?.85f:.83f));texture.SetPixels(pixels);texture.Apply();
            if(left)artLeftFade=texture;else artBottomFade=texture;return texture;
        }
        void DrawArtBackdrop(float shade=.16f)
        {
            GUI.color=Color.white;
            if(TournamentStage.Texture)GUI.DrawTexture(new Rect(0,0,w,h),TournamentStage.Texture,ScaleMode.ScaleAndCrop);
            else Box(new Rect(0,0,w,h),new Color(.16f,.23f,.32f));
            Box(new Rect(0,0,w,h),new Color(.035f,.06f,.1f,shade));
            GUI.DrawTexture(new Rect(0,h*.73f,w,h*.27f),ArtFade(false));
        }
        void DrawPlayMenu()
        {
            DrawArtBackdrop(.12f);
            bool small=w<1000;float margin=small?32:74;
            if(session.MenuSelection!=lastMenuSel){lastMenuSel=session.MenuSelection;menuSelTime=Time.unscaledTime;}
            var hero=new Rect(w*.48f,h*.10f,w*.49f,h*.86f);
            Mark("menu.mago",hero);DrawMage(hero,Element.Fire,1,false);
            GUI.DrawTexture(new Rect(0,0,w*.63f,h),ArtFade(true));
            Text(new Rect(margin,h*.12f,w*.54f,80),"MAGIC WARS",small?46:66,OffWhite,TextAnchor.UpperLeft,true);
            Text(new Rect(margin+3,h*.12f+(small?58:78),w*.48f,24),"T O R N E O   D E   G U A R D I A N E S",small?12:16,new Color(.71f,.8f,.84f),TextAnchor.UpperLeft,true);
            var entries=new (string key,string title)[]{("jugar","JUGAR"),("magos","Magos y hechizos"),("ajustes","Ajustes"),("salir","Salir")};
            float bw=small?294:360,y=h*.36f;
            for(int i=0;i<entries.Length;i++)
            {
                bool selected=i==session.MenuSelection;float bh=i==0?(small?68:80):(small?49:55);
                float slide=selected?Mathf.SmoothStep(0,6,Mathf.Clamp01((Time.unscaledTime-menuSelTime)/.16f)):0;
                var r=new Rect(margin+slide,y,bw,bh);Mark("menu."+entries[i].key,r);
                if(BigButton(r,entries[i].title,i==0,selected,i==0?(small?29:34):(small?21:23)))session.SelectMenu(i);
                y+=bh+12;
            }
            Text(new Rect(margin,h-38,w-margin*2,24),"↑ ↓ / cruceta · Elegir     Enter / A · Confirmar",small?13:15,new Color(.85f,.87f,.88f),TextAnchor.UpperLeft);
        }
        void SpellOrb(Rect r,Wizard wz,int s,string key)
        {
            Mark("combate.hechizo."+wz.Slot+"."+s,r);
            bool dodge=s==3;float wait=dodge?wz.DashWait:wz.SlotWait(s);
            float duration=dodge?Wizard.DashCooldown:Mathf.Max(.01f,wz.Kit.SlotCooldown(s));bool ready=wait<=0;
            Color accent=dodge?new Color(.67f,.77f,.85f):ElementColor(wz.Element);
            Tile04(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),new Color(.04f,.065f,.105f,.96f));
            Tile04(r,ready?new Color(.16f,.22f,.29f,.97f):new Color(.09f,.13f,.19f,.97f));
            Edge04(r,ready?Color.Lerp(accent,new Color(.54f,.62f,.65f),.45f):new Color(.31f,.37f,.44f));
            float pad=r.width*.13f;var icon=new Rect(r.x+pad,r.y+pad,r.width-2*pad,r.height-2*pad);
            if(dodge)Text(icon,"»",Mathf.RoundToInt(r.width*.6f),ready?OffWhite:Muted,TextAnchor.MiddleCenter,true);
            else if(!SpellArt(icon,wz.Kit.SlotSpell(s),ready?1:.28f)){GUI.color=ready?accent:Muted;GUI.DrawTexture(icon,GameIcons.Spell(wz.Kit.SlotSpell(s)));GUI.color=Color.white;}
            if(!ready)
            {
                Text(r,wait<1?wait.ToString("0.0"):Mathf.CeilToInt(wait).ToString(),Mathf.RoundToInt(r.width*.36f),OffWhite,TextAnchor.MiddleCenter,true);
                Box(new Rect(r.x+7,r.yMax-6,(r.width-14)*Mathf.Clamp01(1-wait/duration),3),accent);
            }
            else if(wz==session.Player && readyFlash[s]>.02f)Edge04(r,A(OffWhite,Mathf.Clamp01(readyFlash[s])));
            var tag=new Rect(r.center.x-25,r.y-23,50,20);Tile04(tag,new Color(.05f,.08f,.12f,.88f));Text(tag,key,12,OffWhite,TextAnchor.MiddleCenter,true);
        }
    }
}
