using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// A rack on the shared map. Decorative racks stay stable; scheduled targets show three states:
    /// stable (blue pulse marker), active (red rack + warning marker + animated red rim) and secured (green shield
    /// marker, lock-in effect once). While its inspection panel is open a scan beam runs across the rack, and a
    /// wrong response flashes an X. "Reduce flashing" swaps the animated rim for a still one and stops the bobbing.
    /// </summary>
    public class ServerStation : MonoBehaviour
    {
        public string serverId;
        public Vector2Int cell;
        public bool isScheduledSlot;
        public SpriteRenderer body;
        public SpriteRenderer glow;
        public SpriteRenderer statusIcon;
        public Sprite decorSprite;
        [OptionalReference] public SpriteFx alertFx;
        [OptionalReference] public SpriteFx scanFx;
        [OptionalReference] public SpriteFx errorFx;

        public const float AlertFps = 3.3f;
        public const float LockInFps = 10f;
        public const float ScanFps = 8f;
        public const float ErrorFps = 10f;

        static readonly Color GlowGreen = new Color(0.31f, 0.9f, 0.64f, 1f);
        static readonly Color GlowBlue = new Color(0.25f, 0.72f, 0.91f, 1f);

        WorldArt art;
        Vector3 iconBase;
        float phase;
        bool initialized;
        bool scanning;

        public bool IsTarget { get; private set; }
        public TargetState State { get; private set; } = TargetState.Stable;
        public Vector2 Center => new Vector2(cell.x + 0.5f, cell.y + 0.5f);
        public Vector3 PromptAnchor => new Vector3(cell.x + 0.5f, cell.y + 2.75f, 0f);
        public bool Scanning => scanning;

        void Awake() => Init();

        // Lazy so the GameplayController can configure stations regardless of Awake order.
        void Init()
        {
            if (initialized) return;
            initialized = true;
            var c = GameCatalog.Instance;
            art = c != null ? c.world : null;
            if (statusIcon != null) iconBase = statusIcon.transform.localPosition;
            phase = (cell.x * 0.37f + cell.y * 0.61f) % 6.28f;
        }

        public void ConfigureDecor()
        {
            Init();
            IsTarget = false;
            State = TargetState.Stable;
            if (body != null && decorSprite != null) body.sprite = decorSprite;
            if (glow != null) glow.enabled = false;
            if (statusIcon != null) statusIcon.enabled = false;
            StopFx(alertFx);
            StopFx(scanFx);
            StopFx(errorFx);
        }

        public void ConfigureTarget(TargetState state)
        {
            IsTarget = true;
            SetState(state, false);
        }

        public void SetState(TargetState state) => SetState(state, true);

        void SetState(TargetState state, bool animateChange)
        {
            Init();
            var previous = State;
            State = state;
            if (art == null) return;
            switch (state)
            {
                case TargetState.Active:
                    body.sprite = art.rackActive;
                    statusIcon.sprite = art.statusAlert;
                    glow.enabled = false;
                    break;
                case TargetState.Secured:
                    body.sprite = art.rackSecured;
                    statusIcon.sprite = art.statusSecured;
                    glow.color = GlowGreen;
                    glow.enabled = true;
                    ShowScan(false);
                    if (alertFx != null)
                    {
                        if (animateChange && previous == TargetState.Active && !GameSession.Settings.reduceFlashing)
                            alertFx.Play(art.securedLockIn, LockInFps, false);
                        else alertFx.Stop();
                    }
                    break;
                default:
                    body.sprite = art.rackStable;
                    statusIcon.sprite = art.statusStable;
                    glow.color = GlowBlue;
                    glow.enabled = true;
                    StopFx(alertFx);
                    break;
            }
            statusIcon.enabled = true;
            UpdateVisuals(0f);
        }

        /// <summary>Scan beam across the rack while its inspection panel is open.</summary>
        public void ShowScan(bool on)
        {
            if (on == scanning) return;
            scanning = on;
            if (scanFx == null || art == null) return;
            if (on) scanFx.Play(art.scanBeam, ScanFps, true);
            else scanFx.Stop();
        }

        /// <summary>Short X over the rack after a wrong response.</summary>
        public void FlashError()
        {
            if (errorFx != null && art != null) errorFx.Play(art.errorX, ErrorFps, false);
        }

        void Update()
        {
            if (IsTarget) UpdateVisuals(Time.time);
        }

        void UpdateVisuals(float t)
        {
            bool calm = GameSession.Settings.reduceFlashing;
            float pulse = calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * 4f + phase);

            if (State == TargetState.Active && alertFx != null && art != null)
            {
                if (calm) alertFx.Show(art.alertStatic);
                else alertFx.Play(art.alertGlow, AlertFps, true);
            }

            if (glow.enabled)
            {
                float alpha = State == TargetState.Secured ? 0.4f : (calm ? 0.18f : Mathf.Lerp(0.1f, 0.25f, pulse));
                var gc = glow.color;
                gc.a = alpha;
                glow.color = gc;
            }

            float bob = (!calm && State == TargetState.Active) ? Mathf.Round(Mathf.Sin(t * 3f + phase) * 1.5f) / 16f : 0f;
            statusIcon.transform.localPosition = iconBase + new Vector3(0f, bob, 0f);
        }

        static void StopFx(SpriteFx fx)
        {
            if (fx != null) fx.Stop();
        }
    }
}
