using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>Bounded, reused cast/impact accents. No collider, lights, damage, or gameplay time changes.</summary>
    public sealed class SpellSignature : MonoBehaviour
    {
        static readonly Stack<SpellSignature> pool=new Stack<SpellSignature>();
        static int live;
        readonly LineRenderer[] strokes=new LineRenderer[3];
        Element element;float age,life,size;int variant;bool impact,counted;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetPool(){pool.Clear();live=0;}
        public static void Show(Vector3 at,Element e,Vector3 direction,bool hit,float power=1,int style=0)
        {
            if(!Fx.Active || live>=24)return;
            SpellSignature effect=null;while(pool.Count>0 && !effect)effect=pool.Pop();
            if(!effect)
            {
                var go=new GameObject("Firma elemental");go.transform.SetParent(ArenaWorld.Runtime,false);effect=go.AddComponent<SpellSignature>();
                for(int i=0;i<3;i++)
                {
                    var line=AttackShapes.Line(go.transform,"Trazo elemental",Color.white,.035f);line.useWorldSpace=false;line.positionCount=20;line.numCapVertices=2;
                    line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;effect.strokes[i]=line;
                }
            }
            effect.element=e;effect.age=0;effect.impact=hit;effect.variant=style;effect.life=hit?.30f:.23f;effect.size=power*(hit?.65f:.42f);
            effect.transform.position=at;
            effect.transform.rotation=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):Quaternion.identity;
            effect.counted=true;live++;effect.gameObject.SetActive(true);effect.Draw();
        }
        void Update(){age+=Time.deltaTime;if(age>=life){gameObject.SetActive(false);pool.Push(this);return;}Draw();}
        void OnDisable(){if(counted){live--;counted=false;}}
        void Draw()
        {
            float p=Mathf.Clamp01(age/life),r=size*(.25f+Mathf.Sin(p*Mathf.PI*.5f));
            Color c=SpellPresentation.ColorOf(element),cream=Color.Lerp(c,Color.white,.72f);
            for(int k=0;k<3;k++)
            {
                var line=strokes[k];line.startColor=new Color(cream.r,cream.g,cream.b,(1-p)*.9f);line.endColor=new Color(c.r,c.g,c.b,(1-p)*.7f);line.widthMultiplier=(impact?.06f:.04f)*(1-p*.75f);
                for(int i=0;i<20;i++)
                {
                    float u=i/19f,a=u*Mathf.PI*2+k*2.094f+variant*.13f;Vector3 q;
                    switch(element)
                    {
                        case Element.Fire:q=new Vector3(Mathf.Sin(a)*(.3f+u*.4f),u*1.1f,Mathf.Cos(a)*.4f-u*.5f);break;
                        case Element.Ice:q=new Vector3((u-.5f)*1.4f,Mathf.Abs(u-.5f)*.8f,0);q=Quaternion.Euler(0,k*60,35)*q;break;
                        case Element.Lightning:q=new Vector3((u-.5f)*1.6f,Mathf.Sin(i*2.3f+k)*.19f,Mathf.Sin(i*1.7f)*.1f);q=Quaternion.Euler(0,k*60,k*30)*q;break;
                        case Element.Earth:q=new Vector3(Mathf.Cos(Mathf.Round(a*3)/3)*.8f,Mathf.Sin(u*Mathf.PI)*.2f,Mathf.Sin(Mathf.Round(a*3)/3)*.8f);break;
                        case Element.Nature:q=new Vector3(Mathf.Sin(a)*Mathf.Sin(u*Mathf.PI),Mathf.Sin(u*Mathf.PI)*.4f,Mathf.Cos(a)*.6f);break;
                        case Element.Shadow:q=new Vector3(Mathf.Cos(a*.7f),Mathf.Sin(a*.7f)*.5f,k*.14f);break;
                        default:q=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.2f+k*.14f,Mathf.Sin(a));break;
                    }
                    line.SetPosition(i,q*r*(1-k*.18f));
                }
            }
        }
    }
}
