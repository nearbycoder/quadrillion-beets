using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Beets
{
    public enum Device
    {
        Keys,
        Pad,
        Touch
    }

    /// <summary>
    /// One place for keyboard, mouse, gamepad and touch. It also knows which of them was used last, so
    /// every hint on screen can name the right button. The test bot can take over through <see cref="Bot"/>.
    /// </summary>
    public static class In
    {
        public class BotInput
        {
            public Vector2 move, look;
            public bool fire, fireDown, alt, use, useDown, jump, sprint, vision;
            public int slot = -1;
        }
        public static BotInput Bot;
        public static float Sensitivity = 1;
        public static bool InvertY;
        public static Device Device = Own;
        /// <summary>What this machine is used with when nothing else is plugged in.</summary>
        static Device Own => Application.isMobilePlatform ? Device.Touch : Game.Console ? Device.Pad : Device.Keys;

        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;
        static bool Held(Key k) => K != null && K[k].isPressed;
        static bool Down(Key k) => K != null && K[k].wasPressedThisFrame;
        static bool Touching => Device == Device.Touch;

        static bool ready;
        static void Plug(InputDevice d, InputDeviceChange c)
        {
            if (!(d is Gamepad)) return;
            if (c == InputDeviceChange.Added || c == InputDeviceChange.Reconnected || c == InputDeviceChange.Enabled)
                Pick(Device.Pad);
            else if ((c == InputDeviceChange.Removed || c == InputDeviceChange.Disconnected) && Device == Device.Pad)
            {
                if (Gamepad.all.Any(g => g != d && g.added)) return;
                Pick(Own);
                Unplugged?.Invoke();
            }
        }
        static void Pick(Device d)
        {
            if (Device == d) return;
            Device = d;
            Changed?.Invoke();
        }
        public static event System.Action Changed, Unplugged;

        /// <summary>Call once a frame, before anything reads input. A controller wins as soon as it is plugged in, and
        /// keeps the screen until a key, a click or a touch says otherwise.</summary>
        public static void Track()
        {
            if (!ready)
            {
                ready = true;
                InputSystem.onDeviceChange += Plug;
                if (G != null) Pick(Device.Pad);
            }
            bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
            bool click = M != null && (M.leftButton.isPressed || M.rightButton.isPressed) && !touch;
            if (M != null && (M.delta.ReadValue().sqrMagnitude > 9 || click)) mouseT = Time.unscaledTime;
            bool pad = G != null && (G.leftStick.ReadValue().sqrMagnitude > .1f || G.rightStick.ReadValue().sqrMagnitude > .1f ||
                                     G.dpad.ReadValue().sqrMagnitude > .1f || PadButton);
            if (hush && !click && !PadButton && !Held(Key.Space) && !Held(Key.E) && !Held(Key.Enter)) hush = false;
            if (touch)
                Pick(Device.Touch);
            else if (pad)
                Pick(Device.Pad);
            else if (K != null && K.anyKey.wasPressedThisFrame || click && Device != Device.Touch)
                Pick(Device.Keys);
        }
        static bool PadButton => G != null && (G.buttonSouth.isPressed || G.buttonWest.isPressed || G.buttonEast.isPressed ||
                                               G.buttonNorth.isPressed || G.startButton.isPressed || G.selectButton.isPressed ||
                                               G.rightTrigger.isPressed || G.leftTrigger.isPressed || G.leftShoulder.isPressed ||
                                               G.rightShoulder.isPressed);
        static float mouseT = -9;
        /// <summary>Whether a menu should show the mouse arrow. With a controller it only appears while the mouse moves.</summary>
        public static bool Arrow => Device == Device.Keys || Device == Device.Pad && Time.unscaledTime - mouseT < 1.5f;

        static bool hush;
        /// <summary>The press that closed a menu must not also jump or swing a tool, so wait for it to be let go.</summary>
        public static void Hush() => hush = Bot == null;

        // ---- naming the buttons --------------------------------------------------------------
        static string Pic(string n) => $"<sprite name=\"{n}\">";
        static readonly Dictionary<string, string> pad = new Dictionary<string, string> {
            { "[E]", Pic("pad_x") },      { "[LMB]", Pic("pad_rt") },   { "[RMB]", Pic("pad_lt") },  { "[TAB]", Pic("pad_view") },
            { "[SHIFT]", Pic("pad_l3") }, { "[SPACE]", Pic("pad_a") },  { "[V]", Pic("pad_y") },     { "[M]", Pic("pad_up") },
            { "[WASD]", Pic("pad_ls") },  { "[MOUSE]", Pic("pad_rs") }, { "[SCROLL]", Pic("pad_lb") + Pic("pad_rb") },
            { "[ESC]", Pic("pad_menu") }, { "[OK]", Pic("pad_a") },     { "[BACK]", Pic("pad_b") },  { "[PREV]", Pic("pad_lb") },
            { "[NEXT]", Pic("pad_rb") }, { "[ADJUST]", Pic("pad_dpad") },
        };
        static readonly Dictionary<string, string> keys = new Dictionary<string, string> {
            { "[E]", Pic("key_e") },         { "[LMB]", Pic("mouse_l") },      { "[RMB]", Pic("mouse_r") }, { "[TAB]", Pic("key_tab") },
            { "[SHIFT]", Pic("key_shift") }, { "[SPACE]", Pic("key_space") },  { "[V]", Pic("key_v") },     { "[M]", Pic("key_m") },
            { "[WASD]", Pic("key_wasd") },   { "[MOUSE]", Pic("mouse_move") }, { "[SCROLL]", Pic("mouse_wheel") },
            { "[ESC]", Pic("key_esc") },
        };
        static readonly Dictionary<string, string> touch = new Dictionary<string, string> {
            { "[E]", Pic("tap_use") },       { "[LMB]", Pic("tap_fire") },     { "[RMB]", Pic("tap_alt") }, { "[TAB]", "Upgrades" },
            { "[SHIFT]", "the stick all the way" }, { "[SPACE]", Pic("tap_jump") }, { "[V]", Pic("tap_vision") },
            { "[M]", "the map" },            { "[WASD]", "the left side" },    { "[MOUSE]", "the right side" },
            { "[SCROLL]", "the tool icons" }, { "[ESC]", "pause" },
        };
        /// <summary>Swap names like [E] for a picture of the button on whatever the player is holding.</summary>
        public static string Say(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('[') < 0) return s;
            return Draw(s, Device == Device.Pad ? pad : Device == Device.Touch ? touch : keys);
        }
        /// <summary>For text that wraps. The pictures are taller than letters, so the lines need more room between them.</summary>
        public static string Lines(string s) => "<line-height=150%>" + Say(s);
        /// <summary>The same, always for a controller.</summary>
        public static string Pad(string s) => Draw(s, pad);
        static string Draw(string s, Dictionary<string, string> by)
        {
            foreach (var k in by) s = s.Replace(k.Key, k.Value);
            return s;
        }

        // ---- controls ----------------------------------------------------------------------
        public static Vector2 Move
        {
            get {
                if (Bot != null) return Bot.move;
                var v = new Vector2((Held(Key.D) || Held(Key.RightArrow) ? 1 : 0) - (Held(Key.A) || Held(Key.LeftArrow) ? 1 : 0),
                                    (Held(Key.W) || Held(Key.UpArrow) ? 1 : 0) - (Held(Key.S) || Held(Key.DownArrow) ? 1 : 0));
                if (G != null) v += G.leftStick.ReadValue();
                if (Touching) v += TouchPad.Move;
                return Vector2.ClampMagnitude(v, 1);
            }
        }
        public static Vector2 Look
        {
            get {
                if (Bot != null) return Bot.look;
                var v = M != null && !Touching ? M.delta.ReadValue() * (.075f * Sensitivity) : Vector2.zero;
                if (G != null)
                {
                    var s = G.rightStick.ReadValue();
                    v += s * (s.magnitude * 190 * Sensitivity * Time.deltaTime);
                }
                if (Touching) v += TouchPad.Look * Sensitivity;
                if (InvertY) v.y = -v.y;
                return v;
            }
        }
        public static bool Fire => Bot != null ? Bot.fire
                                               : !hush && (M != null && !Touching && M.leftButton.isPressed ||
                                                     G != null && G.rightTrigger.isPressed || TouchPad.Held("fire"));
        public static bool FireDown => Bot != null ? Bot.fireDown
                                                   : !hush && (M != null && !Touching && M.leftButton.wasPressedThisFrame ||
                                                         G != null && G.rightTrigger.wasPressedThisFrame || TouchPad.Down("fire"));
        public static bool Alt => Bot != null ? Bot.alt
                                              : !hush && (M != null && !Touching && M.rightButton.isPressed ||
                                                    G != null && G.leftTrigger.isPressed || TouchPad.Held("alt"));
        public static bool Use =>
            Bot != null ? Bot.use : !hush && (Held(Key.E) || G != null && G.buttonWest.isPressed || TouchPad.Held("use"));
        public static bool UseDown =>
            Bot != null ? Bot.useDown : !hush && (Down(Key.E) || G != null && G.buttonWest.wasPressedThisFrame || TouchPad.Down("use"));
        public static bool Jump =>
            Bot != null ? Bot.jump : !hush && (Held(Key.Space) || G != null && G.buttonSouth.isPressed || TouchPad.Held("jump"));
        public static bool Sprint =>
            Bot != null ? Bot.sprint
                        : Held(Key.LeftShift) || G != null && G.leftStickButton.isPressed || PadRun || Touching && TouchPad.Run;
        /// <summary>Holding a stick button down is tiring, so a full push also counts as running.</summary>
        static bool PadRun => Device == Device.Pad && G != null && G.leftStick.ReadValue().magnitude > .97f;
        public static bool VisionDown =>
            Bot != null ? Bot.vision : !hush && (Down(Key.V) || G != null && G.buttonNorth.wasPressedThisFrame || TouchPad.Down("vision"));
        public static bool TabDown =>
            Bot == null && (Down(Key.Tab) || G != null && G.selectButton.wasPressedThisFrame || TouchPad.Down("menu"));
        public static bool MapDown =>
            Bot == null && (Down(Key.M) || G != null && G.dpad.up.wasPressedThisFrame || TouchPad.Down("map"));
        /// <summary>The right stick scrolls long pages.</summary>
        public static float Reel => Bot == null && G != null ? G.rightStick.ReadValue().y : 0;
        public static bool EscDown => Bot == null && (Down(Key.Escape) || Down(Key.P) ||
                                                      G != null && G.startButton.wasPressedThisFrame || TouchPad.Down("pause"));
        public static bool BackDown => Bot == null && G != null && G.buttonEast.wasPressedThisFrame;
        public static int Scroll
        {
            get {
                if (Bot != null) return 0;
                int s = 0;
                if (M != null)
                {
                    float y = M.scroll.ReadValue().y;
                    s = y > .1f ? -1 : y < -.1f ? 1 : 0;
                }
                if (G != null) s += (G.rightShoulder.wasPressedThisFrame ? 1 : 0) - (G.leftShoulder.wasPressedThisFrame ? 1 : 0);
                return s;
            }
        }
        public static int Slot
        {
            get {
                if (Bot != null) return Bot.slot;
                for (int i = 0; i < 9; i++)
                    if (Down(Key.Digit1 + i)) return i;
                return -1;
            }
        }
        /// <summary>Menu movement from the stick or d-pad, one step per push.</summary>
        static float navT;
        public static Vector2Int Nav
        {
            get {
                if (Bot != null || G == null) return Vector2Int.zero;
                var v = G.leftStick.ReadValue() + G.dpad.ReadValue();
                if (v.magnitude < .5f)
                {
                    navT = 0;
                    return Vector2Int.zero;
                }
                if (Time.unscaledTime < navT) return Vector2Int.zero;
                navT = Time.unscaledTime + (navT == 0 ? .34f : .13f);
                return Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2Int(v.x > 0 ? 1 : -1, 0) : new Vector2Int(0, v.y > 0 ? 1 : -1);
            }
        }
        public static bool Submit => Bot == null && G != null && G.buttonSouth.wasPressedThisFrame;
        public static int Page => Bot != null || G == null
                                      ? 0
                                      : (G.rightShoulder.wasPressedThisFrame ? 1 : 0) -
                                            (G.leftShoulder.wasPressedThisFrame ? 1 : 0);
    }
}
