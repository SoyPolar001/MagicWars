using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MagicWars.Testing
{
    public sealed partial class BattleAutoPilot
    {
        IEnumerator PlayArt()
        {
            lines.Add("== Acabado: cuarenta ataques reales, guardianes animados y mapas grandes con dos personas ==");
            foreach(var e in ArenaSession.Selectable)
            {
                ClearStates();BattleRoster.Reset();Session.OpenMenu();yield return Wait(.12f);Session.SelectMenu(ArenaSession.PlayIndex);
                BattleRoster.SetElement(BattleRoster.KeyboardSlot,e);Session.OpenMagePick();yield return Wait(.35f);yield return KeyTap(Key.Enter);
                yield return Until(()=>Match && Match.State==RoundState.Fight,6);
                var caster=ArenaWorld.Player;var enemy=ArenaWorld.Wizards.First(w=>w && w!=caster && w.Slot>=0);
                Lock(enemy);Check(caster.Body.GetComponent<GuardianMotion>(),"Rig activo: "+Guardians.Name(e));
                for(int k=0;k<5;k++)
                {
                    TimedEffect.ClearAll();foreach(var p in MagicProjectile.Active.ToArray())if(p)p.Fizzle();
                    foreach(var s in EmberSeal.Active.ToArray())if(s)ArenaWorld.Dispose(s.gameObject);
                    caster.ResetForRound(new Vector3(-1.5f,0,-3),Vector3.forward);enemy.ResetForRound(new Vector3(-1.5f,0,1),Vector3.back);
                    caster.Kit.Trio=new[]{k,(k+1)%5,(k+2)%5};caster.CombatActive=enemy.CombatActive=true;
                    caster.SetTarget(enemy.transform.position);var spell=caster.Kit.SlotSpell(0);
                    Check(caster.TryPrimary(),"Lanzamiento jugable y animado: "+SpellBook.Get(spell).Name);
                    yield return Wait(.18f);
                    if(Screen.width>=1000)yield return Shot("30-lanzamiento-"+spell);
                    yield return Wait(.48f);
                    if(Screen.width>=1000 || k==4)yield return Shot("31-efecto-"+spell);
                }
                Session.OpenMenu();yield return Wait(.1f);
            }
            foreach(var id in new[]{ArenaMapId.Aldea,ArenaMapId.Mercado})
            {
                ClearStates();BattleRoster.Reset();Session.OpenMenu();yield return Wait(.15f);Session.SelectMenu(ArenaSession.PlayIndex);
                BattleRoster.JoinPad(pads[0]);BattleRoster.SetMap(id);Session.OpenMagePick();yield return Wait(.2f);
                yield return KeyTap(Key.Enter);yield return PadTap(0,GamepadButton.South);yield return Until(()=>Match && Match.State==RoundState.Fight,6);
                var humans=ArenaWorld.Wizards.Where(w=>w && w.IsLocalPlayer && w.Slot>=0).ToArray();
                foreach(var w in ArenaWorld.Wizards)Lock(w);
                Check(humans.Length==2,"Dos personas en "+id);
                for(int i=0;i<humans.Length;i++)humans[i].ResetForRound(ArenaMaps.Def.Spawns[i],Vector3.forward);
                yield return Wait(1.8f);
                var cam=Camera.main;
                Check(humans.All(w=>{var p=cam.WorldToViewportPoint(w.transform.position);return p.x>.025f&&p.x<.975f&&p.y>.14f&&p.y<.9f;}),"Cámara compartida mantiene a ambas personas al separarse: "+id);
                Check(humans.All(w=>Mathf.Abs(cam.WorldToScreenPoint(w.transform.position+Vector3.up*1.8f).y-cam.WorldToScreenPoint(w.transform.position).y)>=20),"Siluetas de al menos 20 px con dos personas separadas: "+id);
                yield return Shot("32-dos-personas-separadas-"+id);
                Session.OpenMenu();yield return Wait(.15f);
            }
            ClearStates();BattleRoster.Reset();Session.OpenMenu();yield return Wait(.15f);Session.SelectMenu(ArenaSession.PlayIndex);
            BattleRoster.SetMap(ArenaMapId.Aldea);Session.OpenMagePick();yield return KeyTap(Key.Enter);yield return Until(()=>Match && Match.State==RoundState.Fight,6);
            foreach(var w in ArenaWorld.Wizards)Lock(w);
            ArenaWorld.Player.ResetForRound(new Vector3(-10,0,11.8f),Vector3.back);yield return Wait(1.8f);
            var visibility=ArenaMaps.Root.GetComponent<CoverVisibility>();
            Check(visibility && visibility.OccludedCount>0,"La casa se desvanece cuando tapa al jugador");yield return Shot("33-jugador-detras-de-casa");
            ArenaWorld.Player.ResetForRound(Vector3.zero,Vector3.forward);yield return Wait(1.8f);
            Check(visibility && visibility.OccludedCount==0,"La casa recupera su aspecto al salir de detrás");
            Session.OpenMenu();yield return Wait(.2f);
        }
    }
}
