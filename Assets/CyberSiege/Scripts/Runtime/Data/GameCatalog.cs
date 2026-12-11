using System;
using UnityEngine;

namespace CyberSiege
{
    [Serializable]
    public class FontSet
    {
        public Font regular;
        public Font bold;
        public Font mono;
    }

    [Serializable]
    public class DirectionalFrames
    {
        public Sprite[] down;
        public Sprite[] up;
        public Sprite[] left;
        public Sprite[] right;

        public Sprite[] Get(Facing f)
        {
            switch (f)
            {
                case Facing.Up: return up;
                case Facing.Left: return left;
                case Facing.Right: return right;
                default: return down;
            }
        }
    }

    [Serializable]
    public class CharacterFrames
    {
        public DirectionalFrames idle = new DirectionalFrames();
        public DirectionalFrames walk = new DirectionalFrames();
        public DirectionalFrames inspect = new DirectionalFrames();
    }

    [Serializable]
    public class WorldArt
    {
        public Sprite rackStable;
        public Sprite rackActive;
        public Sprite rackSecured;
        public Sprite[] rackDecor;
        public Sprite glow;
        public Sprite statusStable;
        public Sprite statusAlert;
        public Sprite statusSecured;
        public Sprite rackShadow;
        public Sprite playerShadow;
        [Tooltip("Looping red rim around an active rack; replaced by alertStatic when Reduce flashing is on.")]
        public Sprite[] alertGlow;
        public Sprite alertStatic;
        [Tooltip("Plays once when a rack is secured.")]
        public Sprite[] securedLockIn;
        [Tooltip("Loops across the rack while its inspection panel is open.")]
        public Sprite[] scanBeam;
        [Tooltip("Plays once over the rack after a wrong response.")]
        public Sprite[] errorX;
        [Tooltip("Under Noor while an active server is in reach.")]
        public Sprite[] proximityRing;
        public CharacterFrames noor = new CharacterFrames();
    }

    [Serializable]
    public class UISkin
    {
        public Sprite panel;
        public Sprite panelAlert;
        public Sprite panelSuccess;
        public Sprite panelDim;
        public Sprite card;
        public Sprite btnNormal;
        public Sprite btnHover;
        public Sprite btnFocus;
        public Sprite btnPressed;
        public Sprite btnDisabled;
        public Sprite barBg;
        public Sprite barFill;
        public Sprite sliderHandle;
        public Sprite toggleBox;
        public Sprite toggleCheck;
        public Sprite keycap;
        public Sprite white;
        public Sprite starFull;
        public Sprite starEmpty;
        public Sprite logo;
        [Tooltip("Bilingual wordmark (shield + CYBER SIEGE + حصار الشبكة) shown on the main menu.")]
        public Sprite brandLockup;
        public Sprite menuBackground;
        public Sprite portraitNoor;
        public Sprite portraitOps;
        public Sprite[] levelThumbs;

        public Sprite iconClock;
        public Sprite iconHealth;
        public Sprite iconScore;
        public Sprite iconEnergy;
        public Sprite iconPause;
        public Sprite iconGear;
        public Sprite iconBack;
        public Sprite iconClose;
        public Sprite iconLock;
        public Sprite iconCheck;
        public Sprite iconPlay;
        public Sprite iconRetry;
        public Sprite iconLevels;
        public Sprite iconHome;
        public Sprite iconInfo;
        public Sprite iconCredits;
        public Sprite iconQuit;
        public Sprite iconMusic;
        public Sprite iconSfx;
        public Sprite iconFlash;
        public Sprite iconLanguage;
        public Sprite iconFullscreen;
        public Sprite iconTarget;
        public Sprite markerDot;
        public Sprite markerPlayer;
        public Sprite statusAlert;
        public Sprite statusStable;
        public Sprite statusSecured;
    }

    [Serializable]
    public class AudioSet
    {
        public AudioClip musicMenu;
        public AudioClip musicGameplay;
        [Tooltip("Server-room bed under the gameplay music, played on the effects volume at -24 dB.")]
        public AudioClip ambience;
        public AudioClip uiMove;
        public AudioClip uiClick;
        public AudioClip uiBack;
        public AudioClip alert;
        public AudioClip inspectOpen;
        public AudioClip correct;
        public AudioClip wrong;
        public AudioClip denied;
        public AudioClip criticalTick;
        public AudioClip victory;
        public AudioClip defeat;
        public AudioClip securedPing;
    }

    /// <summary>
    /// Single entry point for runtime data (Resources/CyberSiege/GameCatalog). Lets any scene, including one
    /// opened directly in the editor, find levels, threats, art, fonts and audio without scene wiring.
    /// </summary>
    public class GameCatalog : ScriptableObject
    {
        public const string ResourcePath = "CyberSiege/GameCatalog";
        static GameCatalog cached;

        public LevelDefinition[] levels;
        public ThreatDefinition[] threats;
        public ActionDefinition[] actions;
        public TextAsset roomMap;
        public FontSet fonts = new FontSet();
        public WorldArt world = new WorldArt();
        public UISkin ui = new UISkin();
        public AudioSet audio = new AudioSet();

        public static GameCatalog Instance
        {
            get
            {
                if (cached == null) cached = Resources.Load<GameCatalog>(ResourcePath);
                return cached;
            }
        }

        public LevelDefinition GetLevel(int number)
        {
            if (levels == null) return null;
            foreach (var l in levels)
                if (l != null && l.levelNumber == number) return l;
            return levels.Length > 0 ? levels[0] : null;
        }

        public ThreatDefinition GetThreat(string id)
        {
            if (threats == null) return null;
            foreach (var t in threats)
                if (t != null && t.threatId == id) return t;
            return null;
        }

        public ActionDefinition GetAction(string id)
        {
            if (actions == null) return null;
            foreach (var a in actions)
                if (a != null && a.actionId == id) return a;
            return null;
        }
    }
}
