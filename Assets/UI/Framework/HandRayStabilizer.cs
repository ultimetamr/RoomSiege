using UnityEngine;

namespace RoomSiege.UI
{
    // Filter the OpenXR aim pose only. Physical pinch/grip poses remain unfiltered.
    public sealed class HandRayStabilizer
    {
        public Pose Current { get; private set; }
        public bool Initialized { get; private set; }
        private float settle;
        private bool wasPressed;
        public void Reset() { Initialized = false; wasPressed = false; settle = 0; }
        public Pose Step(Pose aim, float dt, bool hand, bool pressed, bool overUi)
        {
            if (!WorldPanelMotion.Valid(aim)) return Current;
            aim.rotation = aim.rotation.normalized;
            if (!Initialized || !hand || Vector3.Distance(Current.position, aim.position) > .3f)
            { Current = aim; Initialized = true; wasPressed = pressed; return Current; }
            dt = Mathf.Clamp(dt, 0, .1f);
            if (pressed && !wasPressed && overUi) settle = .09f;
            wasPressed = pressed;
            float angle = Quaternion.Angle(Current.rotation, aim.rotation);
            float response = Mathf.Lerp(14, 55, Mathf.InverseLerp(1.5f, 12, angle));
            float blend = 1 - Mathf.Exp(-response * dt);
            // Only reject the small finger-closing twitch, never a deliberate turn or drag.
            Quaternion rotation = settle > 0 && angle < 3 ? Current.rotation :
                Quaternion.Slerp(Current.rotation, aim.rotation, blend);
            settle = Mathf.Max(0, settle - dt);
            Current = new Pose(Vector3.Lerp(Current.position, aim.position, 1 - Mathf.Exp(-30 * dt)), rotation);
            return Current;
        }
    }
}
