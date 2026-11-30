using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MagicWars.Editor
{
    public static class SpellUpgradeChecks
    {
        static readonly List<string> results = new List<string>();
        static void Require(bool condition, string description)
        {
            if (!condition) throw new Exception(description);
            results.Add("PASS: " + description);
        }
        [MenuItem("Magic Wars/Validar impactos y hechizos aleatorios")]
        public static void Run()
        {
            try
            {
                SpellBook.Legacy = false;
                var state = UnityEngine.Random.state;
                UnityEngine.Random.InitState(8261);
                foreach (var element in ArenaSession.Selectable)
                {
                    var combinations = new HashSet<string>();
                    for (int i = 0; i < 600; i++)
                    {
                        var trio = SpellBook.RandomTrio(element);
                        if (trio.Length != 3 || trio.Distinct().Count() != 3 || trio.Any(x => x < 0 || x >= SpellBook.Count(element)))
                            throw new Exception("Invalid random trio: " + element);
                        combinations.Add(string.Join(",", trio));
                    }
                    Require(combinations.Count == 60, element + ": 600 draws valid; all 60 ordered trios represented");
                }
                UnityEngine.Random.state = state;
                Require(AttackShapes.SegmentEntry(new Vector3(0, 0, 2), Vector3.zero, Vector3.forward * 8, .5f, out float entry)
                    && Mathf.Abs(entry - 1.5f) < .001f, "Sweep reports first contact, not closest approach");
                Require(!AttackShapes.SegmentEntry(new Vector3(.51f, 0, 2), Vector3.zero, Vector3.forward * 8, .5f, out _), "Near miss outside the visible radius stays a miss");
                Require(AttackShapes.SegmentEntry(Vector3.zero, Vector3.zero, Vector3.forward, .5f, out entry) && entry == 0, "Overlapping start is immediate contact");
                Require(!AttackShapes.SegmentEntry(Vector3.forward, Vector3.zero, Vector3.zero, .5f, out _), "Zero length sweep does not reach a distant target");
                ArenaWorld.Restart(ArenaMode.Training);
                var caster = ArenaWorld.Player;
                var far = ArenaWorld.SpawnWizard(ArenaWorld.Runtime, "Far target", new Vector3(50, 0, 54), Vector3.back, WizardLook.IceRival, 91, false, Element.Ice);
                var near = ArenaWorld.SpawnWizard(ArenaWorld.Runtime, "Near target", new Vector3(50, 0, 52), Vector3.back, WizardLook.IceRival, 92, false, Element.Ice);
                far.CombatActive = near.CombatActive = true;
                Physics.SyncTransforms();
                var bolt = SpellBolt.Launch(caster, SpellId.Fragmentation, new Vector3(50, 0, 50), Vector3.forward, 10, 10, "Nearest test");
                bolt.Radius = .3f; bolt.Damage = 25; bolt.Element = Element.Ice;
                bolt.SendMessage("Tick", .6f);
                Require(near.Health == Wizard.MaxHealth - 25 && far.Health == Wizard.MaxHealth, "Nonpiercing bolt hits nearest enemy even when far enemy is first in roster");
                ArenaWorld.Dispose(near.gameObject);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(50.45f, ArenaWorld.ShotHeight, 52);
                wall.transform.localScale = new Vector3(.2f, 2, .3f);
                Physics.SyncTransforms();
                bolt = SpellBolt.Launch(caster, SpellId.PressureBubble, new Vector3(50, 0, 50), Vector3.forward, 10, 10, "Wide wall test");
                bolt.Radius = .45f; bolt.Damage = 25; bolt.Element = Element.Water;
                bolt.SendMessage("Tick", .6f);
                Require(!bolt && far.Health == Wizard.MaxHealth, "Wide projectile clips wall with its edge and cannot hit enemy behind cover");
                wall.transform.position = new Vector3(50, ArenaWorld.ShotHeight, 50);
                Physics.SyncTransforms();
                bolt = SpellBolt.Launch(caster, SpellId.Fragmentation, new Vector3(50, 0, 50), Vector3.forward, 10, 10, "Overlap test");
                bolt.Radius = .3f; bolt.Damage = 25;
                bolt.SendMessage("Tick", .6f);
                Require(!bolt && far.Health == Wizard.MaxHealth, "Projectile starting inside cover stops immediately");
                ArenaWorld.Dispose(wall);
                ArenaWorld.Dispose(far.gameObject);
                var grazing = ArenaWorld.SpawnWizard(ArenaWorld.Runtime, "Grazing target", new Vector3(50.5f, 0, 52), Vector3.back, WizardLook.IceRival, 93, false, Element.Ice);
                grazing.CombatActive = true;
                Physics.SyncTransforms();
                var needle = MagicProjectile.Launch(ProjectileKind.Spark, new Vector3(50, ArenaWorld.ShotHeight, 50), Vector3.forward, caster.Team, null, 0, WizardLook.Player);
                needle.Simulate(.3f);
                Require(grazing.Health == Wizard.MaxHealth, "Thin spark does not inherit the old oversized ball hitbox");
                if (needle) needle.Fizzle();
                ArenaWorld.Dispose(grazing.gameObject);
                var longFrame = MagicProjectile.Launch(ProjectileKind.Fireball, new Vector3(50, ArenaWorld.ShotHeight, 50), Vector3.forward, caster.Team, null, 0, WizardLook.Player);
                float maxTravel = longFrame.Speed * MagicProjectile.Lifetime;
                longFrame.Simulate(100);
                Require(!longFrame && longFrame.Traveled <= maxTravel + .001f, "Projectile expires during long frame without travelling beyond its lifetime");
                Directory.CreateDirectory("PrototypeChecks/hechizos-mejorados");
                File.WriteAllLines("PrototypeChecks/hechizos-mejorados/informe.txt", results.Concat(new[] { "RESULT: PASS" }));
                Debug.Log("SPELL_UPGRADES_PASSED: " + results.Count);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}
