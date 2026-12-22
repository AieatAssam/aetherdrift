using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering.Universal;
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
        /// <summary>How much further back than the player asked, so two places can share the frame.</summary>
        float pull = 1f, swung;
        Vector3 focusSpeed; float pullSpeed, swungSpeed, biasSpeed; Vector2Int sharpFor;
        Transform vesper;
        MargueriteView marguerite;
        GameRoot root;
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
            if (!GameRoot.Playing) return;
            if (Touch.activeTouches.Count > 0) HandleTouch();
            else { multiTouch = false; HandleMouse(); }
        }

        /// <summary>
        /// Lead the eye: follow the ship, and turn to whatever is selected or spoken of. Returns how far to stand back, 1 being the usual.
        /// Ship and place are always both in the frame, and neither stands behind the other: the view finds the nearest point from which
        /// it holds the two, stepping away until there is one, and swings round when they are in line.
        /// </summary>
        float Frame(float wide, float tilt, out Vector3 look, out float swing)
        {
            var ship = vesper.position; swing = 0f;
            look = Vector3.Lerp(ship * .95f, ship - Vector3.ClampMagnitude(ship * .5f, 2.4f), wide);
            if (Journey.Stage == Stage.Title) { look = ship + Vector3.up * (.7f * wide); return 1f; }       // she has the title to herself
            if (root == null) root = GameRoot.Instance;
            var game = root != null ? root.Game : null;
            if (game == null) return 1f;
            var card = Journey.Stage == Stage.Play ? game.PendingEvent : null;
            // A card about a contact turns the view to that contact; one about none in particular turns it to the ship, and so does the end.
            string at = card != null ? card.FocusNodeId : Journey.Stage != Stage.Play || game.State.Outcome != Outcome.None ? "" : root.SelectedNodeId;
            var view = root.View(at); var near = root.View(game.State.LocationId);
            float stand = view != null && view.ViewDistance > 0f && (at == game.State.LocationId || card != null) ? view.ViewDistance / HomeDistance
                : string.IsNullOrEmpty(at) && near != null && near.ViewDistance > 0f ? near.ViewDistance / HomeDistance : 1f;
            // The last picture of the voyage: she grows small against what she has decided.
            if (Journey.Stage == Stage.Play && game.State.Outcome == Outcome.Ending) return stand * 1.5f;
            var span = hud != null && !GameRoot.Hold && Journey.Stage == Stage.Play ? hud.FreeSpan : new Vector2(0f, 1f);
            float slope = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), roof = (1f - 2f * span.x) * slope, floor = (1f - 2f * span.y) * slope;
            if (string.IsNullOrEmpty(at))
            {
                if (Journey.Stage == Stage.Play) look += Lift(ship - look, Quaternion.Euler(pitchGoal, yawGoal, 0), distance * stand * Narrow(cam.aspect), tilt, roof, floor);
                return stand;
            }
            var place = view != null && at == ChapterOneContent.Marguerite && marguerite != null ? marguerite.transform.position : root.FocusOf(at);
            var turned = Vector3.Lerp(look, place, Mathf.Lerp(.55f, .22f, wide));
            float half = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect, usual = distance * stand * Narrow(cam.aspect);

            // In line with the lens? Swing towards the side on which they already part.
            var flat = place - ship; flat.y = 0f; float apart = flat.magnitude;
            if (apart > 1.5f && Mathf.Abs(place.y - ship.y) < 5f)
            {
                float line = Vector3.SignedAngle(Quaternion.Euler(0, yawGoal, 0) * Vector3.forward, flat, Vector3.up);      // 0 far behind her, 180 in front
                float off = Mathf.Abs(line) <= 90f ? Mathf.Abs(line) : 180f - Mathf.Abs(line);
                float want = Mathf.Asin(Mathf.Clamp01(Mathf.Min(6.5f, apart * .8f) / apart)) * Mathf.Rad2Deg;
                // Turning the camera left makes a place behind her part to the right, and one in front of her to the left.
                float side = line >= 0f ? -1f : 1f; if (Mathf.Abs(line) > 90f) side = -side;
                if (off < want) swing = side * Mathf.Min(28f, want - off);
            }
            var turn = Quaternion.Euler(0, yawGoal + swing, 0); Vector3 right = turn * Vector3.right, ahead = turn * Vector3.forward;
            float xs = Vector3.Dot(ship - turned, right), xp = Vector3.Dot(place - turned, right), zs = Vector3.Dot(ship - turned, ahead), zp = Vector3.Dot(place - turned, ahead);
            var full = Quaternion.Euler(pitchGoal, yawGoal + swing, 0); float ys = Vector3.Dot(ship - turned, full * Vector3.up), yp = Vector3.Dot(place - turned, full * Vector3.up), lowest = 0f, highest = 0f;
            float own = Mathf.Lerp(3.4f, 5f, wide), its = Mathf.Lerp(2.4f, 4f, wide), most = Mathf.Lerp(2.1f, 1.9f, wide), back = 1f, low = 0f, high = 0f, hers = 0f;
            for (; back <= most; back += .05f)
            {
                float d = usual * back, room = half * Mathf.Max(4f, d + zs) - own, space = half * Mathf.Max(4f, d + zp) - its;
                hers = room; low = Mathf.Max(xs - room, xp - space); high = Mathf.Min(xs + room, xp + space);
                (lowest, highest) = Rise(ys, zs, d, tilt, roof, floor, Spire, Keel); var (pl, ph) = Rise(yp, zp, d, tilt, roof, floor, its * .55f, its * .45f);
                bool both = Mathf.Max(lowest, pl) <= Mathf.Min(highest, ph);
                if (both) { lowest = Mathf.Max(lowest, pl); highest = Mathf.Min(highest, ph); }
                if (low <= high && both) break;
            }
            // Nothing far enough holds both: then as near the place as she can stay whole in the frame. She is never lost.
            look = turned + right * (low <= high ? Mathf.Clamp(0f, low, high) : hers > 0f ? Mathf.Clamp(xp, xs - hers, xs + hers) : xs)
                + full * Vector3.up * (lowest <= highest ? Mathf.Clamp(0f, lowest, highest) : highest);
            return stand * Mathf.Min(back, most);
        }

        const float Spire = 2.7f, Keel = 1.3f;

        /// <summary>How far up the view may be moved, least and most, so that something this tall stays between the panels.</summary>
        static (float, float) Rise(float y, float z, float d, float tilt, float roof, float floor, float up, float down)
            => (y + up + d * tilt - roof * Mathf.Max(4f, d + z), y - down + d * tilt - floor * Mathf.Max(4f, d + z));

        /// <summary>The move that brings the ship clear of the panels, or none. If she is taller than the gap her keel stays clear.</summary>
        static Vector3 Lift(Vector3 ship, Quaternion turn, float d, float tilt, float roof, float floor)
        {
            var (least, most) = Rise(Vector3.Dot(ship, turn * Vector3.up), Vector3.Dot(ship, turn * Vector3.forward), d, tilt, roof, floor, Spire, Keel);
            return turn * Vector3.up * (least <= most ? Mathf.Clamp(0f, least, most) : most);
        }

        /// <summary>Sunlit wires against black need more than the screen's own pixels. Draw finer where the screen is coarse, and no finer than a phone can bear.</summary>
        void Sharpen()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Application.isEditor || size == sharpFor || UniversalRenderPipeline.asset is not { } urp) return;
            sharpFor = size; float pixels = Mathf.Max(1, size.x * size.y);
            urp.renderScale = Application.isMobilePlatform ? Mathf.Min(1f, Mathf.Sqrt(2.6e6f / pixels)) : Mathf.Clamp(Mathf.Sqrt(4.6e6f / pixels), .8f, 1.6f);
        }

        void LateUpdate()
        {
            Sharpen();
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            yaw = Mathf.LerpAngle(yaw, yawGoal, k);
            pitch = Mathf.Lerp(pitch, pitchGoal, k);
            distance = Mathf.Lerp(distance, distanceGoal, k);
            target = Vector3.Lerp(target, targetGoal, k);
            float wide = Mathf.InverseLerp(0.5f, 1.5f, cam.aspect);
            // Whatever is being looked at sits in the middle of the space the panels leave.
            float lens = 2f * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            float free = hud == null || GameRoot.Hold ? .45f : hud.FreeCentre, tilt = (.5f - free) * lens * Mathf.Lerp(1f, hud != null && hud.CardVisible ? .95f : .55f, wide);
            float reach = Frame(wide, tilt, out var look, out float round);
            bool over = Journey.Stage == Stage.Play && root != null && root.Game != null && root.Game.State.Outcome == Outcome.Ending;
            // Every move of its own starts as gently as it stops.
            float ease = over ? 4.5f : .62f, dt = Mathf.Clamp(Time.unscaledDeltaTime, 1e-4f, .05f);
            if (!dragging)
            {
                focus = Vector3.SmoothDamp(focus, look, ref focusSpeed, ease, Mathf.Infinity, dt);
                pull = Mathf.SmoothDamp(pull, reach, ref pullSpeed, ease, Mathf.Infinity, dt); swung = Mathf.SmoothDamp(swung, round, ref swungSpeed, ease, Mathf.Infinity, dt);
            }
            else { focusSpeed = Vector3.zero; pullSpeed = swungSpeed = 0f; }
            bias = Mathf.SmoothDamp(bias, tilt, ref biasSpeed, .62f, Mathf.Infinity, dt);
            // A slow drift so the frame is never dead still. Small enough not to disturb a tap.
            float t = Time.unscaledTime;
            var sway = new Vector2(Mathf.Sin(t * 0.11f) * 0.5f, Mathf.Sin(t * 0.17f) * 0.25f);
            Place(transform, cam.aspect, target + focus, yaw + swung + sway.x, pitch + sway.y, distance * pull, bias);
        }

        static float Narrow(float aspect) => Mathf.Clamp(1.2f / aspect, 1f, 2.2f);

        public static void Place(Transform view, float aspect, Vector3 target, float yaw, float pitch, float distance, float bias = HomeBias)
        {
            // Portrait screens are narrow, so pull back until the Vesper fits.
            distance *= Narrow(aspect);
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
