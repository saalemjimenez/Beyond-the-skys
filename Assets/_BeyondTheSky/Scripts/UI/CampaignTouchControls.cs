using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using BeyondTheSky.Combat;
using static BeyondTheSky.UI.BronzeUITheme;

namespace BeyondTheSky.UI
{
    public partial class BeyondTheSkyHUD
    {
        private enum TouchAction { Light, Heavy, Dodge, Heal, Lock, Vision, Guard, Jump, Use, Pause }
        private static readonly string[] ActionLabels =
            { "Ligero", "Pesado", "Esquivar", "Frasco", "Fijar", "Visión", "Bloquear", "Saltar", "Usar", "Pausa" };
        private int _moveFinger = -1, _lookFinger = -1, _guardFinger = -1;
        private Vector2 _stick;
        private StarterAssetsInputs _touchInputs;
        private PlayerInput _playerInput;
        public bool TouchBlockHeld => _guardFinger != -1;
        private Vector2 StickCenter => new Vector2(Mathf.Min(120f, ViewWidth * 0.19f), ViewHeight - 142f);

        private Rect TouchButton(TouchAction action)
        {
            if (action == TouchAction.Pause)
            {
                float width = Mathf.Max(68f, Mathf.Min(94f, ViewWidth - 350f));
                return new Rect(ViewWidth - width - 16f, 16f, width, 54f);
            }
            int index = (int)action;
            float stride = Mathf.Min(110f, (ViewWidth - StickCenter.x - 90f) / 3f);
            return new Rect(ViewWidth - 12f - (3 - index % 3) * stride, ViewHeight - 216f + (index / 3) * 67f, stride - 6f, 60f);
        }

        private void DrawTouchOverlay(SoulslikeCombatController combat)
        {
            var center = StickCenter;
            var pad = new Rect(center.x - 66f, center.y - 66f, 132f, 132f);
            DrawRect(pad, Veil);
            DrawBorderRect(pad, Bronze, 2f);
            DrawRect(new Rect(center.x + _stick.x * 45f - 11f, center.y - _stick.y * 45f - 11f, 22f, 22f), Gold);
            for (int i = 0; i < ActionLabels.Length; i++)
            {
                var action = (TouchAction)i;
                if (action == TouchAction.Use && combat.nearbyInteractable == null) continue;
                if (DrawBronzeButton(TouchButton(action), ActionLabels[i], action == TouchAction.Guard && TouchBlockHeld, 15)
                    && Touchscreen.current == null)
                    PressTouchAction(action);
            }
        }

        private void ReadTouchControls()
        {
            if (!showAndroidTouchControls || Touchscreen.current == null || IsMenuBlockingCombatInput || !Application.isFocused)
            {
                ClearTouchInput();
                return;
            }
            if (_touchInputs == null) _touchInputs = GetComponent<StarterAssetsInputs>();
            if (_playerInput == null) _playerInput = GetComponent<PlayerInput>();
            if (_touchInputs == null) return;

            bool moving = false, looking = false, guarding = false;
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.isPressed) continue;
                int id = touch.touchId.ReadValue();
                var px = touch.position.ReadValue();
                var pos = ScreenToHud(px);
                if (touch.press.wasPressedThisFrame)
                {
                    bool onButton = false;
                    for (int i = 0; i < ActionLabels.Length; i++)
                    {
                        var action = (TouchAction)i;
                        if (!TouchButton(action).Contains(pos) || (action == TouchAction.Use && Combat.nearbyInteractable == null)) continue;
                        onButton = true;
                        if (action == TouchAction.Guard) _guardFinger = id;
                        else PressTouchAction(action);
                        break;
                    }
                    if (IsMenuBlockingCombatInput) { ClearTouchInput(); return; }
                    if (!onButton && pos.x < ViewWidth * .45f && pos.y > ViewHeight * .45f && _moveFinger == -1) _moveFinger = id;
                    else if (!onButton && pos.x >= ViewWidth * .45f && _lookFinger == -1) _lookFinger = id;
                }
                if (id == _moveFinger)
                {
                    Vector2 offset = (pos - StickCenter) / 55f;
                    _stick = Vector2.ClampMagnitude(new Vector2(offset.x, -offset.y), 1f);
                    _touchInputs.MoveInput(_stick);
                    moving = true;
                }
                if (id == _lookFinger)
                {
                    var delta = touch.delta.ReadValue() * (.11f * cameraSensitivity / _uiScale);
                    if (_playerInput == null || _playerInput.currentControlScheme != "KeyboardMouse")
                        delta /= Mathf.Max(Time.deltaTime, .001f);
                    _touchInputs.LookInput(new Vector2(delta.x, -delta.y));
                    looking = true;
                }
                if (id == _guardFinger) guarding = true;
            }
            if (!moving && _moveFinger != -1) { _touchInputs.MoveInput(Vector2.zero); _stick = Vector2.zero; _moveFinger = -1; }
            if (!looking && _lookFinger != -1) { _touchInputs.LookInput(Vector2.zero); _lookFinger = -1; }
            if (!guarding) _guardFinger = -1;
        }

        private void PressTouchAction(TouchAction action)
        {
            switch (action)
            {
                case TouchAction.Light: Combat.PerformLightAttack(); break;
                case TouchAction.Heavy: Combat.PerformHeavyAttack(); break;
                case TouchAction.Dodge: Combat.PerformDodge(); break;
                case TouchAction.Heal: Combat.PerformHeal(); break;
                case TouchAction.Lock: Combat.ToggleLockOn(); break;
                case TouchAction.Vision: Combat.PerformFragmentedVision(); break;
                case TouchAction.Use: Combat.PerformInteract(); break;
                case TouchAction.Pause: OpenPauseMenu(); break;
                case TouchAction.Jump: GetComponent<StarterAssetsInputs>().JumpInput(true); break;
            }
        }

        private void ClearTouchInput()
        {
            if (_moveFinger != -1) _touchInputs?.MoveInput(Vector2.zero);
            if (_lookFinger != -1) _touchInputs?.LookInput(Vector2.zero);
            _stick = Vector2.zero;
            _moveFinger = _lookFinger = _guardFinger = -1;
        }

        private void OnApplicationFocus(bool focused) { if (!focused) ClearTouchInput(); }
        private void OnDisable() => ClearTouchInput();
    }
}
