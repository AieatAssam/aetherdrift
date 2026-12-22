using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Aetherdrift
{
    /// <summary>Drag to orbit, right-drag or two fingers to pan, scroll or pinch to zoom, tap to select.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCamera : MonoBehaviour
    {
        public const float HomeYaw = 20f, HomePitch = 8f, HomeDistance = 15.5f, FieldOfView = 32f, HomeBias = .055f;
        float bias = HomeBias;
        float yaw = HomeYaw, pitch = HomePitch, distance = HomeDistance;
        [SerializeField] float minDistance = 7f, maxDistance = 46f, panLimit = 16f;

        const float TapSlop = 0.12f; // inches
        Camera cam;
        HudController hud;
        Vector3 target, targetGoal, focus;
        Transform vesper;
        MargueriteView marguerite;
        float yawGoal, pitchGoal, distanceGoal;
        bool dragging, panning, multiTouch, answering;
        Vector2 pressAt, last;
        float travelled;

        public float DistanceGoal => distanceGoal;
        public float YawGoal { get => yawGoal; set => yawGoal = value; }

        public void ResetView() { yawGoal = HomeYaw; pitchGoal = HomePitch; distanceGoal = HomeDistance; targetGoal = Vector3.zero; }

        void Awake()
        {
            cam = GetComponent<Camera>();
            yawGoal = yaw; pitchGoal = pitch; distanceGoal = distance;
        }

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();
        void Start() { hud = FindAnyObjectByType<HudController>(); vesper = FindAnyObjectByType<VesperView>().transform; marguerite = FindAnyObjectByType<MargueriteView>(); }

        void Update()
        {
            if (GameRoot.Hold) return;
            if (Touch.activeTouches.Count > 0) HandleTouch();
            else { multiTouch = false; HandleMouse(); }
        }

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            yaw = Mathf.LerpAngle(yaw, yawGoal, k);
            pitch = Mathf.Lerp(pitch, pitchGoal, k);
            distance = Mathf.Lerp(distance, distanceGoal, k);
            target = Vector3.Lerp(target, targetGoal, k);
            // Lead the eye: follow the ship, and glance toward whatever is selected.
            // Narrow screens see less of the sector, so they turn further.
            float wide = Mathf.InverseLerp(0.5f, 1.5f, cam.aspect);
            var look = vesper.position * Mathf.Lerp(0.95f, 0.5f, wide);
            // A card about a contact turns the view to that contact.
            var game = GameRoot.Instance.Game;
            string about = game?.PendingEvent?.FocusNodeId;
            // One about no contact in particular turns it to the ship, and so does the end.
            bool home = game != null && (game.PendingEvent != null || game.State.Outcome != Outcome.Playing);
            var node = game?.Node(!string.IsNullOrEmpty(about) ? about : home ? "" : GameRoot.Instance.SelectedNodeId);
            if (node != null) look = Vector3.Lerp(look, node.Id == ChapterOneContent.Marguerite && marguerite != null ? marguerite.transform.position : GameRoot.ToWorld(node.Position), Mathf.Lerp(0.8f, 0.22f, wide));
            if (!dragging) focus = Vector3.Lerp(focus, look, 1f - Mathf.Exp(-2.2f * Time.unscaledDeltaTime));
            // Whatever is being looked at sits in the middle of the space the panels leave.
            float lens = 2f * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            float free = hud == null || GameRoot.Hold ? .45f : hud.FreeCentre;
            bias = Mathf.Lerp(bias, (.5f - free) * lens * Mathf.Lerp(1f, .55f, wide), 1f - Mathf.Exp(-2.6f * Time.unscaledDeltaTime));
            // A slow drift so the frame is never dead still. Small enough not to disturb a tap.
            float t = Time.unscaledTime;
            var sway = new Vector2(Mathf.Sin(t * 0.11f) * 0.5f, Mathf.Sin(t * 0.17f) * 0.25f);
            Place(transform, cam.aspect, target + focus, yaw + sway.x, pitch + sway.y, distance, bias);
        }

        public static void Place(Transform view, float aspect, Vector3 target, float yaw, float pitch, float distance, float bias = HomeBias)
        {
            // Portrait screens are narrow, so pull back until the Vesper fits.
            distance *= Mathf.Clamp(1.2f / aspect, 1f, 1.9f);
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            // Bias the view down so the bottom sheet never covers the Vesper.
            var look = target - rotation * Vector3.up * (distance * bias);
            view.SetPositionAndRotation(look - rotation * Vector3.forward * distance, rotation);
        }

        void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool overUi = hud != null && hud.IsPointerOverUI(at);

            if (!overUi)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) Zoom(Mathf.Exp(-Mathf.Clamp(scroll, -3f, 3f) * 0.08f));
                if (mouse.leftButton.wasPressedThisFrame) { dragging = true; Press(at); }
                if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) { panning = true; last = at; }
            }
            if (dragging)
            {
                Drag(at);
                if (mouse.leftButton.wasReleasedThisFrame) { dragging = false; Release(at); }
            }
            if (panning)
            {
                Pan(at - last); last = at;
                if (!mouse.rightButton.isPressed && !mouse.middleButton.isPressed) panning = false;
            }
        }

        void HandleTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                multiTouch = true; dragging = false;
                var a = touches[0]; var b = touches[1];
                float now = Vector2.Distance(a.screenPosition, b.screenPosition);
                float before = Vector2.Distance(a.screenPosition - a.delta, b.screenPosition - b.delta);
                if (now > 1f && before > 1f) Zoom(before / now);
                Pan((a.delta + b.delta) * 0.5f);
                return;
            }
            var t = touches[0];
            if (multiTouch) return; // Ignore the finger left over from a pinch.
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                dragging = hud == null || !hud.IsPointerOverUI(t.screenPosition);
                Press(t.screenPosition);
            }
            if (!dragging) return;
            Drag(t.screenPosition);
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended) { dragging = false; Release(t.screenPosition); }
            else if (t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) dragging = false;
        }

        static float Dpi => Screen.dpi > 0 ? Screen.dpi : 160f;

        void Press(Vector2 at) { pressAt = last = at; travelled = 0; answering = GameRoot.Instance.Game?.PendingEvent != null; }

        void Drag(Vector2 at)
        {
            Vector2 delta = at - last; last = at;
            travelled = Mathf.Max(travelled, Vector2.Distance(at, pressAt));
            if (travelled < TapSlop * Dpi) return;
            float degrees = 40f / Dpi;
            yawGoal += delta.x * degrees;
            pitchGoal = Mathf.Clamp(pitchGoal - delta.y * degrees, -8f, 70f);
        }

        void Release(Vector2 at)
        {
            // A tap that skips to a waiting card is not also a tap on the scene behind it.
            if (answering || travelled >= TapSlop * Dpi) return;
            var root = GameRoot.Instance;
            if (Physics.Raycast(cam.ScreenPointToRay(at), out var hit, 200f) &&
                hit.collider.GetComponentInParent<NodeView>() is NodeView node) root.Select(node.NodeId);
            else root.Select(null);
        }

        void Zoom(float factor) => distanceGoal = Mathf.Clamp(distanceGoal * factor, minDistance, maxDistance);

        void Pan(Vector2 pixels)
        {
            float scale = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
            var flat = Quaternion.Euler(0, yaw, 0);
            targetGoal -= flat * new Vector3(pixels.x, 0, pixels.y) * scale;
            targetGoal = Vector3.ClampMagnitude(targetGoal, panLimit);
        }
    }
}
