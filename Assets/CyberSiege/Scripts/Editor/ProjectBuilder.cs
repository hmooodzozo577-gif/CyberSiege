using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace CyberSiege.EditorTools
{
    /// <summary>The 16 design room tiles (Art/DesignTiles) keyed by their one-char code in server_room_floor.txt.</summary>
    public sealed class TileSet
    {
        /// <summary>Design tile id and its char in Data/server_room_floor.txt (Tools/import_design_assets.py).</summary>
        public static readonly (string id, char code)[] DesignTiles =
        {
            ("floor_smooth", '.'), ("floor_cracked", 'c'), ("floor_corridor", '_'), ("floor_guide_h", '-'),
            ("floor_guide_v", '|'), ("floor_guide_x", '+'), ("floor_hazard", '='), ("floor_vent", 'v'),
            ("floor_cable", '~'), ("floor_start", 'S'), ("wall_cap", '^'), ("wall_face", 'W'), ("wall_screen", 'M'),
            ("door_soc_l", '['), ("door_soc_m", 'D'), ("door_soc_r", ']')
        };

        public static bool IsWallTile(string id) => id.StartsWith("wall_", StringComparison.Ordinal) || id.StartsWith("door_", StringComparison.Ordinal);

        /// <summary>
        /// Reloads the Tile assets from disk. Needed right before painting: EditorSceneManager.NewScene unloads
        /// assets that are only referenced from local variables, which turns cached Tile references into null.
        /// </summary>
        public static TileSet Load()
        {
            Tile T(string name)
            {
                string path = $"{ProjectBuilder.Art}/Tiles/Assets/{name}.asset";
                var t = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (t == null) throw new Exception("Missing tile asset " + path);
                return t;
            }

            var set = new TileSet { collision = T("collision") };
            foreach (var (id, code) in DesignTiles)
            {
                set.byCode[code] = T(id);
                set.idByCode[code] = id;
            }
            return set;
        }

        public readonly Dictionary<char, Tile> byCode = new Dictionary<char, Tile>();
        public readonly Dictionary<char, string> idByCode = new Dictionary<char, string>();
        public Tile collision;
    }

    /// <summary>
    /// Re-runnable generator for all Unity content: project settings, sprite import settings, tiles, data assets
    /// (threats, actions, levels, catalog), prefabs and the six scenes. Menu: Cyber Siege > Rebuild Project Content.
    /// Batch: Unity -batchmode -quit -projectPath . -executeMethod CyberSiege.EditorTools.ProjectBuilder.BuildAll
    /// Scenes remain normal, hand-editable Unity scenes after generation.
    /// </summary>
    public static class ProjectBuilder
    {
        public const string Root = "Assets/CyberSiege";
        public const string Art = Root + "/Art";
        public const string DataFolder = Root + "/Data";
        public const string ScenesFolder = Root + "/Scenes";
        public const string PrefabsFolder = Root + "/Prefabs";
        public const string CatalogPath = Root + "/Resources/CyberSiege/GameCatalog.asset";
        public const string MapPath = DataFolder + "/server_room_map.txt";
        /// <summary>Design floor/wall tile of every cell, same layout as the map (Tools/import_design_assets.py).</summary>
        public const string FloorPath = DataFolder + "/server_room_floor.txt";

        [MenuItem("Cyber Siege/Rebuild Project Content", priority = 1)]
        public static void BuildAll()
        {
            var log = new StringBuilder();
            log.AppendLine("Cyber Siege project builder - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            log.AppendLine("Unity " + Application.unityVersion);

            ConfigureProject(log);
            ImportAssets(log);
            var tiles = BuildTiles(log);
            var catalog = BuildData(log);
            UIFactory.Use(catalog);
            Loc.Reload();
            Loc.SetLanguage(Loc.English, true);
            var prefabs = PrefabBuilder.BuildAll(catalog, log);
            SceneBuilder.BuildAll(catalog, tiles, prefabs, log);
            ConfigureBuildScenes(log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int problems = ContentValidator.ValidateAll(log);
            WriteLog("project_builder_log.txt", log);
            if (problems > 0) throw new Exception($"Content validation found {problems} problem(s). See Docs/Evidence/project_builder_log.txt");
            Debug.Log("[Cyber Siege] Project content rebuilt and validated.");
        }

        public static void WriteLog(string fileName, StringBuilder log)
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs", "Evidence");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, fileName), log.ToString());
        }

        // ------------------------------------------------------------------------------------------
        static void ConfigureProject(StringBuilder log)
        {
            PlayerSettings.companyName = "Mohammed Ziyad";
            PlayerSettings.productName = "Cyber Siege";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Brand/icon_app_256.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
            Physics2D.gravity = Vector2.zero;
            QualitySettings.antiAliasing = 0;
            QualitySettings.vSyncCount = 1;
            log.AppendLine("Project settings: 1280x720 windowed default, Mono backend, Gamma, 2D mode, Y-axis sprite sorting, no 2D gravity");
        }

        static void ImportAssets(StringBuilder log)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            int changed = 0;
            var toReimport = new List<AssetImporter>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!TextureRules.IsManaged(path)) continue;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && TextureRules.Apply(ti, path)) toReimport.Add(ti);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter ai && AudioRules.Apply(ai, path)) toReimport.Add(ai);
            }
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var imp in toReimport)
                {
                    imp.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            log.AppendLine($"Import rules applied to {changed} asset(s)");
        }

        // ------------------------------------------------------------------------------------------
        public static Sprite LoadSprite(string rel)
        {
            string path = $"{Art}/{rel}.png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new Exception("Missing sprite " + path);
            return s;
        }

        static AudioClip LoadClip(string rel)
        {
            string path = $"{Root}/Audio/{rel}.wav";
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (c == null) throw new Exception("Missing audio " + path);
            return c;
        }

        static Font LoadFont(string file)
        {
            string path = $"{Root}/Fonts/{file}";
            var f = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (f == null) throw new Exception("Missing font " + path);
            return f;
        }

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ------------------------------------------------------------------------------------------
        static Tile MakeTile(string name, Sprite sprite, Tile.ColliderType collider)
        {
            var t = CreateOrLoad<Tile>($"{Art}/Tiles/Assets/{name}.asset");
            t.sprite = sprite;
            t.colliderType = collider;
            t.color = Color.white;
            EditorUtility.SetDirty(t);
            return t;
        }

        static TileSet BuildTiles(StringBuilder log)
        {
            foreach (var (id, _) in TileSet.DesignTiles)
                MakeTile(id, LoadSprite("DesignTiles/" + id), Tile.ColliderType.None);
            MakeTile("collision", LoadSprite("Tiles/collision"), Tile.ColliderType.Grid);
            log.AppendLine($"Tiles: {TileSet.DesignTiles.Length} design room tiles (floors, guide lines, vents, walls, wall screens, SOC door) + invisible collision tile");
            return TileSet.Load();
        }

        // ------------------------------------------------------------------------------------------
        static GameCatalog BuildData(StringBuilder log)
        {
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (map == null) throw new Exception("Missing room map " + MapPath + " (run Tools/gen_map.py)");

            var isolate = MakeAction(ActionIds.IsolateServer, 1, "icon_isolate");
            var block = MakeAction(ActionIds.BlockAccess, 0, "icon_block");
            var firewall = MakeAction(ActionIds.ActivateFirewall, 2, "icon_firewall");

            var malware = MakeThreat(ThreatIds.Malware, ActionIds.IsolateServer);
            var unauthorized = MakeThreat(ThreatIds.UnauthorizedAccess, ActionIds.BlockAccess);
            var ddos = MakeThreat(ThreatIds.Ddos, ActionIds.ActivateFirewall);

            var l1 = MakeLevel(1, 100f, 1, map, new[]
            {
                Spawn("SRV-01", 9, 6, ThreatIds.Malware, 0f, 0, "device.file_server")
            });
            var l2 = MakeLevel(2, 90f, 2, map, new[]
            {
                Spawn("SRV-02", 20, 10, ThreatIds.UnauthorizedAccess, 0f, 0, "device.auth_gateway"),
                Spawn("SRV-03", 22, 7, ThreatIds.Ddos, 0f, 0, "device.web_frontend")
            });
            var l3 = MakeLevel(3, 85f, 3, map, new[]
            {
                Spawn("SRV-01", 9, 6, ThreatIds.Malware, 0f, 1, "device.file_server"),
                Spawn("SRV-03", 22, 7, ThreatIds.Ddos, 0f, 1, "device.web_frontend"),
                Spawn("SRV-02", 20, 10, ThreatIds.UnauthorizedAccess, 12f, 1, "device.auth_gateway")
            });

            var c = CreateOrLoad<GameCatalog>(CatalogPath);
            c.levels = new[] { l1, l2, l3 };
            c.threats = new[] { malware, unauthorized, ddos };
            c.actions = new[] { isolate, block, firewall };
            c.roomMap = map;
            c.fonts = new FontSet
            {
                regular = LoadFont("DejaVuSans.ttf"),
                bold = LoadFont("DejaVuSans-Bold.ttf"),
                mono = LoadFont("DejaVuSansMono-Bold.ttf")
            };
            // World art from the design bundle (Tools/import_design_assets.py).
            c.world = new WorldArt
            {
                rackStable = LoadSprite("Servers/server_stable"),
                rackActive = LoadSprite("Servers/server_alert"),
                rackSecured = LoadSprite("Servers/server_secured"),
                rackDecor = new[] { LoadSprite("Servers/server_stable") },
                glow = LoadSprite("Effects/glow_soft"),
                statusStable = LoadSprite("Servers/marker_stable"),
                statusAlert = LoadSprite("Servers/marker_alert"),
                statusSecured = LoadSprite("Servers/marker_secured"),
                rackShadow = LoadSprite("Effects/server_shadow"),
                playerShadow = LoadSprite("Effects/player_shadow"),
                alertGlow = VfxFrames("vfx_alert_glow", 4),
                alertStatic = LoadSprite("VFX/vfx_alert_static"),
                securedLockIn = VfxFrames("vfx_secured_lockin", 5),
                scanBeam = VfxFrames("vfx_scan_beam", 3),
                errorX = VfxFrames("vfx_error_x", 3),
                proximityRing = VfxFrames("vfx_proximity_ring", 2),
                noor = new CharacterFrames
                {
                    idle = Frames("idle", 2),
                    walk = Frames("walk", 4),
                    inspect = Frames("inspect", 3)
                }
            };
            c.ui = BuildSkin();
            c.audio = new AudioSet
            {
                // Loops from the design bundle (Tools/import_design_assets.py).
                musicMenu = LoadClip("Music/music_menu"),
                musicGameplay = LoadClip("Music/music_gameplay"),
                ambience = LoadClip("Ambience/ambience_server"),
                // Design sound effects; "denied" and "secured ping" have no design cue and stay project-generated.
                uiMove = LoadClip("SFXDesign/ui_focus"),
                uiClick = LoadClip("SFXDesign/ui_confirm"),
                uiBack = LoadClip("SFXDesign/ui_back"),
                alert = LoadClip("SFXDesign/alert_spawn"),
                inspectOpen = LoadClip("SFXDesign/inspect_open"),
                correct = LoadClip("SFXDesign/response_correct"),
                wrong = LoadClip("SFXDesign/response_wrong"),
                denied = LoadClip("SFX/sfx_denied"),
                criticalTick = LoadClip("SFXDesign/timer_low"),
                victory = LoadClip("SFXDesign/stinger_victory"),
                defeat = LoadClip("SFXDesign/stinger_gameover"),
                securedPing = LoadClip("SFX/sfx_secured_ping")
            };
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            log.AppendLine("Data: 3 actions, 3 threats, 3 levels (100s/E1, 90s/E2, 85s/E3), GameCatalog in Resources");
            return c;
        }

        static DirectionalFrames Frames(string anim, int count)
        {
            Sprite[] Dir(string d)
            {
                var arr = new Sprite[count];
                for (int i = 0; i < count; i++) arr[i] = LoadSprite($"Characters/NoorDesign/noor_{d}_{anim}_{i}");
                return arr;
            }

            return new DirectionalFrames { down = Dir("down"), up = Dir("up"), left = Dir("left"), right = Dir("right") };
        }

        static Sprite[] VfxFrames(string name, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++) arr[i] = LoadSprite($"VFX/{name}_{i}");
            return arr;
        }

        static UISkin BuildSkin()
        {
            // Design bundle: 9-slices (Art/UIDesign), stroke icons and brand shield (Art/Vector), previews and portraits.
            // Icons the design set does not cover (retry, home, info, credits, quit, flash, language, fullscreen,
            // minimap markers) and the bars, slider, toggle and stars stay project-generated (Art/Icons, Art/UI).
            return new UISkin
            {
                panel = LoadSprite("UIDesign/panel"),
                panelAlert = LoadSprite("UIDesign/panel_alert"),
                panelSuccess = LoadSprite("UIDesign/panel_secured"),
                panelDim = LoadSprite("UIDesign/panel_dim"),
                card = LoadSprite("UIDesign/panel"),
                btnNormal = LoadSprite("UIDesign/btn_normal"),
                btnHover = LoadSprite("UIDesign/btn_hover"),
                btnFocus = LoadSprite("UIDesign/btn_focus"),
                btnPressed = LoadSprite("UIDesign/btn_pressed"),
                btnDisabled = LoadSprite("UIDesign/btn_disabled"),
                barBg = LoadSprite("UI/bar_bg"),
                barFill = LoadSprite("UI/bar_fill"),
                sliderHandle = LoadSprite("UI/slider_handle"),
                toggleBox = LoadSprite("UI/toggle_box"),
                toggleCheck = LoadSprite("UI/toggle_check"),
                keycap = LoadSprite("UIDesign/keycap"),
                white = LoadSprite("UI/white"),
                starFull = LoadSprite("UI/star_full"),
                starEmpty = LoadSprite("UI/star_empty"),
                logo = LoadSprite("Vector/brand_shield"),
                brandLockup = LoadSprite("Brand/brand_lockup_bilingual"),
                menuBackground = LoadSprite("LevelPreviews/room"),
                portraitNoor = LoadSprite("Portraits/noor_64"),
                portraitOps = LoadSprite("Portraits/ops_64"),
                levelThumbs = new[] { LoadSprite("LevelPreviews/level_1"), LoadSprite("LevelPreviews/level_2"), LoadSprite("LevelPreviews/level_3") },
                iconClock = LoadSprite("Vector/icon_timer"),
                iconHealth = LoadSprite("Vector/icon_pulse"),
                iconScore = LoadSprite("Vector/icon_star_amber"),
                iconEnergy = LoadSprite("Vector/icon_energy"),
                iconPause = LoadSprite("Vector/icon_pause"),
                iconGear = LoadSprite("Vector/icon_settings"),
                iconBack = LoadSprite("Vector/icon_back"),
                iconClose = LoadSprite("Vector/icon_close"),
                iconLock = LoadSprite("Vector/icon_lock"),
                iconCheck = LoadSprite("Vector/icon_check"),
                iconPlay = LoadSprite("Vector/icon_play"),
                iconRetry = LoadSprite("Icons/icon_retry"),
                iconLevels = LoadSprite("Vector/icon_map"),
                iconHome = LoadSprite("Icons/icon_home"),
                iconInfo = LoadSprite("Icons/icon_info"),
                iconCredits = LoadSprite("Icons/icon_credits"),
                iconQuit = LoadSprite("Icons/icon_quit"),
                iconMusic = LoadSprite("Vector/icon_music"),
                iconSfx = LoadSprite("Vector/icon_sfx"),
                iconFlash = LoadSprite("Icons/icon_flash"),
                iconLanguage = LoadSprite("Icons/icon_language"),
                iconFullscreen = LoadSprite("Icons/icon_fullscreen"),
                iconTarget = LoadSprite("Vector/icon_target"),
                markerDot = LoadSprite("Icons/icon_marker_dot"),
                markerPlayer = LoadSprite("Icons/icon_marker_player"),
                statusAlert = LoadSprite("Vector/status_alert"),
                statusStable = LoadSprite("Vector/status_stable"),
                statusSecured = LoadSprite("Vector/status_secured")
            };
        }

        static ActionDefinition MakeAction(string id, int cost, string icon)
        {
            var a = CreateOrLoad<ActionDefinition>($"{DataFolder}/Actions/Action_{id}.asset");
            a.actionId = id;
            a.nameKey = "action." + id;
            a.energyCost = cost;
            a.icon = LoadSprite("Vector/" + icon);
            EditorUtility.SetDirty(a);
            return a;
        }

        static ThreatDefinition MakeThreat(string id, string correctAction)
        {
            var t = CreateOrLoad<ThreatDefinition>($"{DataFolder}/Threats/Threat_{id}.asset");
            t.threatId = id;
            t.nameKey = $"threat.{id}.name";
            t.clueKeys = new[] { $"threat.{id}.clue.0", $"threat.{id}.clue.1" };
            t.explanationKey = $"threat.{id}.explain";
            t.correctActionId = correctAction;
            t.icon = LoadSprite("Vector/status_alert");
            EditorUtility.SetDirty(t);
            return t;
        }

        static TargetSpawn Spawn(string id, int x, int y, string threat, float time, int clue, string device) => new TargetSpawn
        {
            serverId = id,
            cell = new Vector2Int(x, y),
            threatId = threat,
            spawnTime = time,
            clueVariant = clue,
            deviceTypeKey = device
        };

        static LevelDefinition MakeLevel(int n, float time, int energy, TextAsset map, TargetSpawn[] targets)
        {
            var l = CreateOrLoad<LevelDefinition>($"{DataFolder}/Levels/Level_{n:00}.asset");
            l.levelNumber = n;
            l.titleKey = $"level.{n}.title";
            l.objectiveKey = $"level.{n}.objective";
            l.challengeKey = $"level.{n}.challenge";
            l.briefingKey = $"level.{n}.briefing";
            l.timeLimit = time;
            l.startEnergy = energy;
            l.roomMap = map;
            l.thumbnail = LoadSprite($"LevelPreviews/level_{n}");
            l.targets = new List<TargetSpawn>(targets);
            EditorUtility.SetDirty(l);
            return l;
        }

        static void ConfigureBuildScenes(StringBuilder log)
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var name in SceneNames.All)
                list.Add(new EditorBuildSettingsScene($"{ScenesFolder}/{name}.unity", true));
            EditorBuildSettings.scenes = list.ToArray();
            log.AppendLine("Build scene list: " + string.Join(", ", SceneNames.All) + " (MainMenu is index 0)");
        }
    }
}
