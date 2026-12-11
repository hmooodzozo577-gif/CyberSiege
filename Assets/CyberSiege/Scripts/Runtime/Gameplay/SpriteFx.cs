using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// Plays a short frame sequence on one SpriteRenderer (design VFX strips). Uses scaled time, so effects
    /// freeze with the pause menu. A one-shot hides itself at the end unless asked to hold the last frame.
    /// </summary>
    public class SpriteFx : MonoBehaviour
    {
        public SpriteRenderer target;

        Sprite[] frames;
        float fps;
        bool loop;
        bool holdLast;
        float timer;
        int index;

        public bool Playing => frames != null && target != null && target.enabled;
        public Sprite[] Current => frames;

        public void Play(Sprite[] sequence, float framesPerSecond, bool looping, bool holdLastFrame = false)
        {
            if (target == null || sequence == null || sequence.Length == 0)
            {
                Stop();
                return;
            }
            if (looping && frames == sequence && loop && target.enabled) return;
            frames = sequence;
            fps = Mathf.Max(0.1f, framesPerSecond);
            loop = looping;
            holdLast = holdLastFrame;
            timer = 0f;
            index = 0;
            target.sprite = frames[0];
            target.enabled = true;
        }

        /// <summary>Shows a single still frame (used instead of an animation when Reduce flashing is on).</summary>
        public void Show(Sprite still)
        {
            if (target == null) return;
            frames = null;
            target.sprite = still;
            target.enabled = still != null;
        }

        public void Stop()
        {
            frames = null;
            if (target != null) target.enabled = false;
        }

        void Update()
        {
            if (frames == null || target == null || !target.enabled) return;
            timer += Time.deltaTime;
            float frameTime = 1f / fps;
            while (timer >= frameTime)
            {
                timer -= frameTime;
                index++;
                if (index >= frames.Length)
                {
                    if (loop) index = 0;
                    else if (holdLast)
                    {
                        index = frames.Length - 1;
                        frames = null;
                        return;
                    }
                    else
                    {
                        Stop();
                        return;
                    }
                }
                target.sprite = frames[index];
            }
        }
    }
}
