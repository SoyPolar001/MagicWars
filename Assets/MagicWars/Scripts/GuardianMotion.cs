using System.Collections.Generic;
using UnityEngine;

namespace MagicWars
{
    /// <summary>A small articulated rig built from the authored mesh parts. Never moves the gameplay root or hitbox.</summary>
    public sealed class GuardianMotion : MonoBehaviour
    {
        Transform head, tail, armL, armR, legL, legR;
        Quaternion headRest;
        readonly List<(Transform t,Vector3 scale)> eyes=new List<(Transform,Vector3)>();
        Wizard wizard;
        float phase, speed, castAt=-10;
        int gesture;
        Element element;
        public void Setup(Element e)
        {
            element=e;wizard=GetComponentInParent<Wizard>();
            var headPart=transform.Find("Cabeza");var hips=transform.Find("Cadera");
            float shoulder=headPart?headPart.localPosition.y-.24f:1.1f;
            float hip=hips?hips.localPosition.y:.6f;
            armL=Pivot("Hombro animado izquierdo",new Vector3(-.26f,shoulder,0));
            armR=Pivot("Hombro animado derecho",new Vector3(.26f,shoulder,0));
            legL=Pivot("Cadera animada izquierda",new Vector3(-.14f,hip,0));
            legR=Pivot("Cadera animada derecha",new Vector3(.14f,hip,0));
            tail=Pivot("Cola articulada",new Vector3(0,.65f,-.16f));
            var parts=new List<Transform>();foreach(Transform t in transform)parts.Add(t);
            foreach(var t in parts)
            {
                string n=t.name.ToLowerInvariant();if(n.Contains("animad") || t==tail)continue;
                if(n=="cabeza"){head=t;headRest=t.localRotation;continue;}
                if(n.Contains("cola") || n.StartsWith("mechón lateral")){t.SetParent(tail,true);continue;}
                var r=t.GetComponent<Renderer>();
                Vector3 c=r?transform.InverseTransformPoint(r.bounds.center):t.localPosition;
                bool leg=n.StartsWith("pierna")||n.StartsWith("pantalón")||n.StartsWith("bajo del pantalón")||n.StartsWith("muslo")||n.StartsWith("espinilla")||n.StartsWith("tobillo")||n.StartsWith("rodill")||n=="pata"||n=="pie"||n=="pezuña";
                bool arm=n.StartsWith("manga")||n.Contains("brazo")||n.StartsWith("muñequera")||n.StartsWith("mano")||n=="palma"||n=="puño"||n=="nudillos"||n=="dedo"||n=="ala"||n=="punta del ala";
                if(n.StartsWith("garra")){leg=c.y<.4f;arm=!leg;}
                if(leg)t.SetParent(c.x<0?legL:legR,true);
                else if(arm)t.SetParent(c.x<0?armL:armR,true);
            }
            if(head)foreach(var t in head.GetComponentsInChildren<Transform>())if(t.name.StartsWith("Ojo") || t.name=="Esclerótica" || t.name=="Iris")eyes.Add((t,t.localScale));
        }
        Transform Pivot(string name,Vector3 position)
        {var t=new GameObject(name).transform;t.SetParent(transform,false);t.localPosition=position;return t;}
        public void Cast(SpellInfo spell)
        {castAt=Time.time;gesture=spell.Aim==SpellAim.Ground?1:spell.Aim==SpellAim.Self?2:0;}
        void LateUpdate(){Pose(false);}
        public void Pose(bool portrait)
        {
            if(!armL)return;
            float t=portrait?Time.unscaledTime:Time.time;
            float moving=wizard && !wizard.IsDead?wizard.LastMoveInput.magnitude:0;
            speed=Mathf.MoveTowards(speed,moving,Time.unscaledDeltaTime*7);
            phase+=Time.deltaTime*(element==Element.Earth?10:13)*speed;
            float stride=Mathf.Sin(phase)*27*speed;
            bool dash=wizard && wizard.IsDashing;
            legL.localRotation=Quaternion.Euler(dash?-45:stride,0,0);
            legR.localRotation=Quaternion.Euler(dash?25:-stride,0,0);
            float elapsed=t-castAt;
            float cast=portrait?Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.7f)),12)*.25f:elapsed>=0 && elapsed<.42f?Mathf.Sin(Mathf.PI*Mathf.Pow(elapsed/.42f,.6f)):0;
            float breath=Mathf.Sin(t*2)*2;
            armL.localRotation=Quaternion.Euler(-stride*.6f+breath-cast*(gesture==0?12:68),0,-cast*(gesture==2?38:12));
            armR.localRotation=Quaternion.Euler(stride*.6f-breath-cast*(gesture==1?105:72),-cast*15,cast*(gesture==2?38:8));
            if(tail)tail.localRotation=Quaternion.Euler(Mathf.Sin(t*2.1f)*4,Mathf.Sin(t*2.8f)*9+stride*.2f,0);
            if(head)head.localRotation=headRest*Quaternion.Euler(breath*.5f-cast*6,Mathf.Sin(t*.65f)*2,Mathf.Sin(t*.9f)*1.3f);
            float blink=Mathf.Repeat(t+((int)element)*.43f,4.6f);float openness=blink<.13f?Mathf.Abs(blink-.065f)/.065f:1;
            foreach(var eye in eyes)if(eye.t)eye.t.localScale=new Vector3(eye.scale.x,eye.scale.y*Mathf.Max(.12f,openness),eye.scale.z);
        }
    }
}
