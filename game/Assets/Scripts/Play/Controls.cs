using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.Controls;
using Bail.Rules;

namespace Bail
{
    /// <summary>One face for mouse, finger, keyboard and gamepad. Down/Held/Up are the pointer (mouse or finger) and never start on top of UI. Act is Space, Enter or the pad's A.
    /// Move = WASD, arrows or left stick (dpad is Next/Prev/Tap). Aim = right stick. Digit = the number key pressed this frame (1..9), else -1. Blocked: a part that wants the pointer for itself sets this and clears it later.</summary>
    public sealed class Controls : IPart
    {
        public enum Kind { Mouse, Touch, Pad, Keys }
        public Kind Using; public bool Down, Held, Up, OverUi; public Vector2 Pos, Delta; public float HeldFor; public Vector2 Move, Aim;
        public bool Act, ActHeld, ActUp, Back, Shop, Next, Prev, Menu; public int Digit = -1; public bool Blocked;
        /// <summary>One step per press of a direction (arrows, WASD, dpad or a flicked stick): for choosing things.</summary>
        public Vector2Int Tap; public float Scroll; public bool AltHeld; /// <summary>Any key, button or touch this frame: skips a glide, starts the sound.</summary>
        public bool Any;
        /// <summary>Speed of the pointer over the last 80 ms, in screen heights a second.</summary>
        public Vector2 Flick { get { int n = 0; Vector2 a = Pos; float t = 0; for (int i = 0; i < Hist; i++) { int k = (head - 1 - i + Hist * 2) % Hist; if (when[k] <= 0) break; t = Time.unscaledTime - when[k]; a = trail[k]; n++; if (t > .08f) break; } return n < 2 || t < .004f ? Vector2.zero : (Pos - a) / (t * Mathf.Max(1, Screen.height)); } }
        /// <summary>Tests and the autopilot drive the game through here: called at the end of Tick, may overwrite anything.</summary>
        public System.Action<Controls> Driver;
        const int Hist = 16; readonly Vector2[] trail = new Vector2[Hist]; readonly float[] when = new float[Hist]; int head; Game g; bool captured, stickOut, fakeWas; Vector2 last;

        public void Begin(Game game) { g = game; Using = Application.isMobilePlatform ? Kind.Touch : Kind.Mouse; Pos = last = new Vector2(Screen.width, Screen.height) * .5f; }
        public void On(in Rules.Event e) { }
        public void Tick(float dt)
        {
            Down = Up = Act = ActUp = Back = Shop = Next = Prev = Menu = Any = false; Digit = -1; Tap = Vector2Int.zero; Scroll = 0; bool wasAct = ActHeld; ActHeld = AltHeld = false; Move = Aim = Vector2.zero;
            bool press = false, begin = false; var m = Mouse.current; var ts = Touchscreen.current; var k = Keyboard.current; var p = Gamepad.current;
            if (Bail.Driver.Faking) { Using = Kind.Mouse; Pos = Bail.Driver.Pointer; press = Bail.Driver.Press; begin = press && !fakeWas; fakeWas = press; }
            else if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame)) { Using = Kind.Touch; Pos = ts.primaryTouch.position.ReadValue(); press = ts.primaryTouch.press.isPressed; begin = ts.primaryTouch.press.wasPressedThisFrame; }
            else if (m != null)
            {
                var q = m.position.ReadValue(); if ((q - last).sqrMagnitude > 4 || m.leftButton.wasPressedThisFrame) { Using = Kind.Mouse; }
                if (Using == Kind.Mouse) { Pos = q; last = q; } press = m.leftButton.isPressed; begin = m.leftButton.wasPressedThisFrame; Scroll = Mathf.Clamp(m.scroll.ReadValue().y, -1, 1); AltHeld = m.rightButton.isPressed || m.middleButton.isPressed;
            }
            if (begin) { Any = true; captured = g.Ui != null && g.Ui.Over(Pos); if (!captured) { Down = true; HeldFor = 0; for (int i = 0; i < Hist; i++) when[i] = 0; prev = Pos; } }
            bool was = Held; Held = press && !captured && (Down || was); if (was && !Held) Up = true; if (Held) HeldFor += dt; if (!press) captured = false;
            OverUi = captured || (!Held && !Up && g.Ui != null && g.Ui.Over(Pos)); Delta = Down ? Vector2.zero : Pos - prev; prev = Pos;
            trail[head] = Pos; when[head] = Time.unscaledTime; head = (head + 1) % Hist;
            if (k != null)
            {
                Vector2 v = new((On(k.dKey, k.rightArrowKey) ? 1 : 0) - (On(k.aKey, k.leftArrowKey) ? 1 : 0), (On(k.wKey, k.upArrowKey) ? 1 : 0) - (On(k.sKey, k.downArrowKey) ? 1 : 0)); if (v != Vector2.zero) { Move = v; Using = Kind.Keys; }
                if (Hit(k.dKey, k.rightArrowKey)) Tap.x++; if (Hit(k.aKey, k.leftArrowKey)) Tap.x--; if (Hit(k.wKey, k.upArrowKey)) Tap.y++; if (Hit(k.sKey, k.downArrowKey)) Tap.y--;
                if (k.spaceKey.isPressed || k.enterKey.isPressed || k.numpadEnterKey.isPressed) { ActHeld = true; Using = Kind.Keys; }
                if (k.escapeKey.wasPressedThisFrame) { Back = true; Menu = true; } if (k.backspaceKey.wasPressedThisFrame) Back = true; if (Hit(k.tabKey, k.bKey)) Shop = true; if (Hit(k.eKey, k.periodKey)) Next = true; if (Hit(k.qKey, k.commaKey)) Prev = true;
                for (int i = 0; i < 9; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame || k[(Key)((int)Key.Numpad1 + i)].wasPressedThisFrame) Digit = i + 1;
                if (k.anyKey.wasPressedThisFrame) Any = true;
            }
            if (p != null)
            {
                var l = p.leftStick.ReadValue(); var r = p.rightStick.ReadValue(); if (l.sqrMagnitude > .04f) { Move = l; Using = Kind.Pad; } if (r.sqrMagnitude > .04f) { Aim = r; Using = Kind.Pad; }
                bool far = l.magnitude > .6f; if (far && !stickOut) Tap += Mathf.Abs(l.x) > Mathf.Abs(l.y) ? new Vector2Int(l.x > 0 ? 1 : -1, 0) : new Vector2Int(0, l.y > 0 ? 1 : -1); stickOut = far || (stickOut && l.magnitude > .4f);
                if (p.dpad.right.wasPressedThisFrame) Tap.x++; if (p.dpad.left.wasPressedThisFrame) Tap.x--; if (p.dpad.up.wasPressedThisFrame) Tap.y++; if (p.dpad.down.wasPressedThisFrame) Tap.y--;
                if (p.buttonSouth.isPressed || p.rightTrigger.ReadValue() > .5f) { ActHeld = true; Using = Kind.Pad; } if (p.buttonEast.wasPressedThisFrame) Back = true; if (p.buttonNorth.wasPressedThisFrame) Shop = true; if (p.rightShoulder.wasPressedThisFrame) Next = true; if (p.leftShoulder.wasPressedThisFrame) Prev = true; if (p.startButton.wasPressedThisFrame) Menu = true;
                if (p.buttonSouth.wasPressedThisFrame || p.startButton.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame) Any = true; if (Tap != Vector2Int.zero && k == null) Using = Kind.Pad;
            }
            Driver?.Invoke(this); Act |= ActHeld && !wasAct; ActUp |= wasAct && !ActHeld;
        }
        Vector2 prev; static bool On(ButtonControl a, ButtonControl b) => a.isPressed || b.isPressed; static bool Hit(ButtonControl a, ButtonControl b) => a.wasPressedThisFrame || b.wasPressedThisFrame;
    }
}
