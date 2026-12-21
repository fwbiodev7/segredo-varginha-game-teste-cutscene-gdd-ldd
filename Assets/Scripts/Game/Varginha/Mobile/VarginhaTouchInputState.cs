using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Varginha
{
    /// <summary>
    /// Estado unificado de controles virtuais touch para Android/iOS e preview no Device Simulator.
    /// Integrado de forma aditiva em VarginhaInputBindings e VarginhaInputActions, sem alterar
    /// o comportamento de teclado, mouse ou gamepad no desktop.
    /// </summary>
    public static class VarginhaTouchInputState
    {
        private const string ForceTouchPrefKey = "Varginha.Mobile.ForceTouchHUD";
        private static readonly int ActionCount = Enum.GetValues(typeof(VarginhaInputAction)).Length;
        private static readonly bool[] Held = new bool[ActionCount];
        private static readonly int[] PressedFrame = CreateClearedFrames(ActionCount);

        public const float MoveDeadzone = 0.15f;
        public const float AxisThreshold = 0.35f;
        public const float AutoRunThreshold = 0.78f;

        private static int _carPressedFrame = -1;
        private static int _flashlightPressedFrame = -1;
        private static int _inventoryPressedFrame = -1;
        private static int _journalPressedFrame = -1;
        private static int _pausePressedFrame = -1;
        private static int _cancelPressedFrame = -1;
        private static bool _forceEnableInEditor;
        private static bool _forcePrefLoaded;

        public static Vector2 Move { get; private set; }
        public static Vector2 Aim { get; private set; }
        public static Vector2? WorldAimOverride { get; private set; }
        public static bool AutoRunEnabled { get; set; } = true;
        public static bool IsTouchActive { get; private set; }
        public static bool IsTouchHudVisible { get; set; }

        public static bool IsAutoRunning => AutoRunEnabled && Move.magnitude >= AutoRunThreshold;

        public static bool ForceEnableInEditor
        {
            get
            {
                if (!_forcePrefLoaded)
                {
                    _forcePrefLoaded = true;
                    _forceEnableInEditor = PlayerPrefs.GetInt(ForceTouchPrefKey, 0) == 1;
                }

                return _forceEnableInEditor;
            }
            set
            {
                _forcePrefLoaded = true;
                _forceEnableInEditor = value;
                PlayerPrefs.SetInt(ForceTouchPrefKey, value ? 1 : 0);
            }
        }

        public static bool ShouldShowTouchHud =>
            Application.isMobilePlatform || Touchscreen.current != null || ForceEnableInEditor;

        public static bool CarPressed => _carPressedFrame == Time.frameCount;
        public static bool FlashlightPressed => _flashlightPressedFrame == Time.frameCount;
        public static bool InventoryPressed => _inventoryPressedFrame == Time.frameCount;
        public static bool JournalPressed => _journalPressedFrame == Time.frameCount;
        public static bool PausePressed => _pausePressedFrame == Time.frameCount;
        public static bool CancelPressed => _cancelPressedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OnSubsystemRegistration()
        {
            Reset();
        }

        public static void SetMove(Vector2 input)
        {
            float magnitude = input.magnitude;
            if (magnitude < MoveDeadzone)
            {
                Move = Vector2.zero;
                return;
            }

            Move = magnitude > 1f ? input / magnitude : input;
            IsTouchActive = true;
        }

        public static void SetAim(Vector2 direction)
        {
            if (direction.sqrMagnitude < MoveDeadzone * MoveDeadzone)
            {
                Aim = Vector2.zero;
                return;
            }

            Aim = direction.normalized;
            IsTouchActive = true;
        }

        public static void SetWorldAimOverride(Vector2? worldPosition)
        {
            WorldAimOverride = worldPosition;
            if (worldPosition.HasValue) IsTouchActive = true;
        }

        public static void SetActionPressed(VarginhaInputAction action, bool pressed)
        {
            int index = (int)action;
            if (index < 0 || index >= Held.Length) return;
            if (pressed && !Held[index])
            {
                PressedFrame[index] = Time.frameCount;
            }

            Held[index] = pressed;
            if (pressed) IsTouchActive = true;
        }

        public static void TriggerActionPulse(VarginhaInputAction action)
        {
            int index = (int)action;
            if (index < 0 || index >= PressedFrame.Length) return;
            PressedFrame[index] = Time.frameCount;
            IsTouchActive = true;
        }

        public static bool IsActionPressed(VarginhaInputAction action)
        {
            int index = (int)action;
            if (index >= 0 && index < Held.Length && Held[index]) return true;

            switch (action)
            {
                case VarginhaInputAction.MoveUp: return Move.y >= AxisThreshold;
                case VarginhaInputAction.MoveDown: return Move.y <= -AxisThreshold;
                case VarginhaInputAction.MoveLeft: return Move.x <= -AxisThreshold;
                case VarginhaInputAction.MoveRight: return Move.x >= AxisThreshold;
                case VarginhaInputAction.Run: return IsAutoRunning;
                default: return false;
            }
        }

        public static bool WasActionPressedThisFrame(VarginhaInputAction action)
        {
            int index = (int)action;
            return index >= 0 && index < PressedFrame.Length && PressedFrame[index] == Time.frameCount;
        }

        public static void TriggerCarInteract()
        {
            _carPressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerFlashlight()
        {
            _flashlightPressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerInventory()
        {
            _inventoryPressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerJournal()
        {
            _journalPressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerPause()
        {
            _pausePressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerCancel()
        {
            _cancelPressedFrame = Time.frameCount;
            IsTouchActive = true;
        }

        public static void TriggerHotbarSlot(int slot)
        {
            IsTouchActive = true;
            VarginhaGameHUD.Instance?.SelectHotbarSlot(slot, true);
        }

        public static void NotifyNonTouchDeviceUsed()
        {
            if (!Application.isMobilePlatform && !ForceEnableInEditor)
            {
                IsTouchActive = false;
            }
        }

        public static void ClearTransientInputs()
        {
            Move = Vector2.zero;
            Aim = Vector2.zero;
            WorldAimOverride = null;
            for (int i = 0; i < Held.Length; i++)
            {
                Held[i] = false;
                PressedFrame[i] = -1;
            }

            _carPressedFrame = -1;
            _flashlightPressedFrame = -1;
            _inventoryPressedFrame = -1;
            _journalPressedFrame = -1;
            _pausePressedFrame = -1;
            _cancelPressedFrame = -1;
        }

        public static void Reset()
        {
            ClearTransientInputs();
            IsTouchActive = Application.isMobilePlatform;
            IsTouchHudVisible = false;
            _forcePrefLoaded = false;
        }

        private static int[] CreateClearedFrames(int count)
        {
            var frames = new int[count];
            for (int i = 0; i < count; i++) frames[i] = -1;
            return frames;
        }
    }
}
