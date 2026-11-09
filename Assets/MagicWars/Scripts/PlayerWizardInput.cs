using UnityEngine;
using UnityEngine.InputSystem;

namespace MagicWars
{
    /// <summary>
    /// Control humano con teclado y ratón: WASD/flechas, ratón para apuntar, clic izquierdo (disparo principal del elemento),
    /// clic derecho o Q (sello o muro) y Espacio (esquiva). Solo traduce teclas a órdenes; las reglas están en <see cref="Wizard"/>.
    /// </summary>
    public sealed class PlayerWizardInput : WizardBrain
    {
        /// <summary>Dispositivos fijos (los usa la prueba automática para no depender del ratón real).</summary>
        public static Keyboard ForcedKeyboard;
        public static Mouse ForcedMouse;
        public int LocalSlot;
        /// <summary>Lugar en la Batalla de magos (0 = J1 ... 5 = J6); -1 fuera de la batalla.</summary>
        public int BattleSlot = -1;
        public bool UsesGamepad => BattleSlot >= 0 ? BattleRoster.Slots[BattleSlot].Kind == SlotKind.Pad : LocalSlot > 0 ? LocalPlayers.UsesPad(LocalSlot) : LocalPlayers.SoloUsesPad;
        /// <summary>Mando de este mago. En la batalla es el del lugar: si se desconecta y vuelve, sigue controlando al mismo mago.</summary>
        public Gamepad AssignedPad => BattleSlot >= 0 ? BattleRoster.Slots[BattleSlot].Pad : LocalSlot > 0 ? LocalPlayers.GetPad(LocalSlot) : LocalPlayers.SoloPad;
        float sealDistance = -1;
        public override void ResetBrain() { sealDistance = -1; }

        static Vector2 Stick(Vector2 value)
        {
            const float deadZone = .18f;
            float length = value.magnitude;
            return length <= deadZone ? Vector2.zero : value.normalized * Mathf.Clamp01((length - deadZone) / (1 - deadZone));
        }
        WizardCommand ReadPad(Wizard self)
        {
            var pad = AssignedPad;
            if (!LocalPlayers.Connected(pad)) return default;
            Vector2 move = Stick(pad.leftStick.ReadValue());
            Vector2 aim = Stick(pad.rightStick.ReadValue());
            Vector3 direction = self.AimDirection;
            if (aim.sqrMagnitude > .001f)
            {
                direction = new Vector3(aim.x, 0, aim.y).normalized;
                sealDistance = Mathf.Lerp(1, self.SecondaryRange, aim.magnitude);
            }
            return new WizardCommand
            {
                Move = new Vector3(move.x, 0, move.y),
                HasAim = true, AimPoint = self.transform.position + direction * 8 + Vector3.up * ArenaWorld.ShotHeight,
                HasTargetPoint = true, TargetPoint = self.transform.position + direction * (sealDistance < 0 ? self.SecondaryRange : sealDistance),
                PrimaryHeld = pad.rightTrigger.isPressed, PrimaryPressed = pad.rightTrigger.wasPressedThisFrame,
                SecondaryPressed = pad.leftTrigger.wasPressedThisFrame,
                // Tercer hechizo: RB (se pulsa con el índice mientras el pulgar apunta con el stick derecho).
                TertiaryPressed = pad.rightShoulder.wasPressedThisFrame,
                DashPressed = pad.buttonSouth.wasPressedThisFrame,
            };
        }

        public override WizardCommand Think(Wizard self, float dt)
        {
            if (UsesGamepad) return ReadPad(self);
            var command = new WizardCommand();
            var keys = ForcedKeyboard ?? Keyboard.current;
            var mouse = ForcedMouse ?? Mouse.current;
            if (keys != null)
            {
                command.Move.x = ((keys.dKey.isPressed || keys.rightArrowKey.isPressed) ? 1 : 0) - ((keys.aKey.isPressed || keys.leftArrowKey.isPressed) ? 1 : 0);
                command.Move.z = ((keys.wKey.isPressed || keys.upArrowKey.isPressed) ? 1 : 0) - ((keys.sKey.isPressed || keys.downArrowKey.isPressed) ? 1 : 0);
                command.Move = Vector3.ClampMagnitude(command.Move, 1);
                command.DashPressed = keys.spaceKey.wasPressedThisFrame;
                command.SecondaryPressed = keys.qKey.wasPressedThisFrame;
                // Tercer hechizo: E (al lado de Q, sin soltar WASD).
                command.TertiaryPressed = keys.eKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                command.PrimaryPressed = mouse.leftButton.wasPressedThisFrame;
                command.PrimaryHeld = mouse.leftButton.isPressed;
                command.SecondaryPressed |= mouse.rightButton.wasPressedThisFrame;
                var camera = Camera.main;
                if (camera)
                {
                    var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                    // Plano a la altura del disparo para la dirección; plano del suelo para el sello.
                    if (new Plane(Vector3.up, Vector3.up * ArenaWorld.ShotHeight).Raycast(ray, out float shot))
                    {
                        command.AimPoint = ray.GetPoint(shot);
                        command.HasAim = true;
                    }
                    if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float ground))
                    {
                        command.TargetPoint = ray.GetPoint(ground);
                        command.HasTargetPoint = true;
                    }
                }
            }
            return command;
        }
    }
}
