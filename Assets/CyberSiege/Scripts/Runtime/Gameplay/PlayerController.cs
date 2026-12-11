using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// Noor: top-down movement (WASD/arrows, normalized diagonals) with a Rigidbody2D so the room's
    /// tilemap collider blocks walls and racks. Facing is picked from the dominant input axis.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 4.5f;
        public SpriteFrameAnimator animator;
        [Tooltip("Ring under Noor's feet while an active server is in reach.")]
        [OptionalReference] public SpriteFx proximityFx;

        public const float RingFps = 3f;

        [Tooltip("Interaction is measured from slightly above the feet (the character's centre of mass on screen).")]
        public Vector2 interactionOffset = new Vector2(0f, 0.25f);

        Rigidbody2D body;
        Vector2 input;
        Facing facing = Facing.Down;

        public bool ControlEnabled { get; set; }
        public bool Inspecting { get; set; }

        /// <summary>Test hook: replaces keyboard input while set (still respects ControlEnabled).</summary>
        public Vector2? ScriptedInput { get; set; }
        public Facing Facing => facing;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public Vector2 InteractionPoint => (Vector2)transform.position + interactionOffset;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        void Update()
        {
            input = ControlEnabled ? (ScriptedInput ?? GameInput.Move) : Vector2.zero;
            if (input.sqrMagnitude > 1f) input.Normalize();
            if (input.sqrMagnitude > 0.01f)
            {
                if (Mathf.Abs(input.x) > Mathf.Abs(input.y)) facing = input.x > 0 ? Facing.Right : Facing.Left;
                else facing = input.y > 0 ? Facing.Up : Facing.Down;
            }

            if (animator == null) return;
            AnimKind kind = input.sqrMagnitude > 0.01f ? AnimKind.Walk : (Inspecting ? AnimKind.Inspect : AnimKind.Idle);
            animator.Play(facing, kind);
        }

        void FixedUpdate()
        {
            body.linearVelocity = input * moveSpeed;
        }

        /// <summary>Shows the proximity ring (still frame with Reduce flashing) or hides it.</summary>
        public void SetInReach(bool inReach)
        {
            if (proximityFx == null) return;
            if (!inReach)
            {
                if (proximityFx.target != null && proximityFx.target.enabled) proximityFx.Stop();
                return;
            }
            var art = GameCatalog.Instance != null ? GameCatalog.Instance.world : null;
            if (art == null || art.proximityRing == null || art.proximityRing.Length == 0) return;
            if (GameSession.Settings.reduceFlashing) proximityFx.Show(art.proximityRing[0]);
            else proximityFx.Play(art.proximityRing, RingFps, true);
        }

        public bool InReach => proximityFx != null && proximityFx.target != null && proximityFx.target.enabled;

        public void FaceTowards(Vector2 worldPoint)
        {
            var d = worldPoint - InteractionPoint;
            if (d.sqrMagnitude < 0.0001f) return;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) facing = d.x > 0 ? Facing.Right : Facing.Left;
            else facing = d.y > 0 ? Facing.Up : Facing.Down;
            if (animator != null) animator.Play(facing, Inspecting ? AnimKind.Inspect : AnimKind.Idle);
        }

        public void Teleport(Vector2 position)
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
