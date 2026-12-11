using UnityEngine;

namespace CyberSiege
{
    public enum AnimKind
    {
        Idle,
        Walk,
        Inspect
    }

    /// <summary>
    /// Four-direction sprite animation driven by scaled time, so it freezes with the pause menu. Frames come from
    /// the GameCatalog (design sheets: idle 2 frames at 3.5 fps loop, walk 4 at 8 fps loop, inspect 3 at 7 fps
    /// played once and held on the last frame).
    /// </summary>
    public class SpriteFrameAnimator : MonoBehaviour
    {
        public SpriteRenderer target;
        public float idleFps = 3.5f;
        public float walkFps = 8f;
        public float inspectFps = 7f;

        CharacterFrames frames;
        Facing facing = Facing.Down;
        AnimKind kind = AnimKind.Idle;
        float timer;
        int index;

        public Facing CurrentFacing => facing;
        public AnimKind CurrentKind => kind;

        void Awake()
        {
            var c = GameCatalog.Instance;
            if (c != null) frames = c.world.noor;
            Apply();
        }

        public void Play(Facing f, AnimKind k)
        {
            if (f == facing && k == kind) return;
            facing = f;
            kind = k;
            timer = 0f;
            index = 0;
            Apply();
        }

        Sprite[] Sequence()
        {
            if (frames == null) return null;
            switch (kind)
            {
                case AnimKind.Walk: return frames.walk.Get(facing);
                case AnimKind.Inspect: return frames.inspect.Get(facing);
                default: return frames.idle.Get(facing);
            }
        }

        void Update()
        {
            var seq = Sequence();
            if (seq == null || seq.Length == 0) return;
            float fps = kind == AnimKind.Walk ? walkFps : (kind == AnimKind.Inspect ? inspectFps : idleFps);
            timer += Time.deltaTime;
            float frameTime = 1f / Mathf.Max(0.1f, fps);
            if (timer < frameTime) return;
            timer -= frameTime;
            if (kind == AnimKind.Inspect && index >= seq.Length - 1) return; // play once, hold the last frame
            index = (index + 1) % seq.Length;
            Apply();
        }

        void Apply()
        {
            var seq = Sequence();
            if (target == null || seq == null || seq.Length == 0) return;
            target.sprite = seq[Mathf.Clamp(index, 0, seq.Length - 1)];
        }
    }
}
