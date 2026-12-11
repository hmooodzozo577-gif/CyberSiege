using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CyberSiege.EditorTools
{
    /// <summary>Authors the six scenes. Each scene is a normal .unity file that can be edited by hand afterwards.</summary>
    public static class SceneBuilder
    {
        static UISkin Skin => UIFactory.Skin;
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Color BackgroundColor = new Color(0.043f, 0.071f, 0.133f);

        public static void BuildAll(GameCatalog catalog, TileSet tiles, PrefabSet prefabs, StringBuilder log)
        {
            ProjectBuilder.EnsureFolder(ProjectBuilder.ScenesFolder);
            BuildMainMenu();
            BuildLevelSelect();
            BuildSettings(prefabs);
            BuildGameplay(catalog, tiles, prefabs);
            BuildVictory();
            BuildGameOver();
            log.AppendLine("Scenes: " + string.Join(", ", SceneNames.All));
        }

        // ---------------------------------------------------------------- common
        static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static void Save(Scene scene, string name)
        {
            EditorSceneManager.SaveScene(scene, $"{ProjectBuilder.ScenesFolder}/{name}.unity");
        }

        static Camera MakeCamera(Vector3 position, float size, bool pixelPerfect)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
            cam.transform.position = position;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.up;
            go.AddComponent<AudioListener>();
            if (pixelPerfect) AddPixelPerfect(go);
            return cam;
        }

        /// <summary>Adds the 2D Pixel Perfect Camera (package com.unity.2d.pixel-perfect) via reflection.</summary>
        static void AddPixelPerfect(GameObject cameraGo)
        {
            var type = TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.Name == "PixelPerfectCamera");
            if (type == null)
            {
                Debug.LogWarning("[SceneBuilder] PixelPerfectCamera not found; the camera keeps orthographic size 11.25.");
                return;
            }
            var comp = cameraGo.AddComponent(type);
            SetProp(comp, "assetsPPU", 16);
            SetProp(comp, "refResolutionX", 640);
            SetProp(comp, "refResolutionY", 360);
            SetProp(comp, "upscaleRT", false);
            SetProp(comp, "pixelSnapping", true);
            SetProp(comp, "cropFrameX", false);
            SetProp(comp, "cropFrameY", false);
            SetProp(comp, "stretchFill", false);
        }

        static void SetProp(object target, string name, object value)
        {
            var p = target.GetType().GetProperty(name);
            if (p != null && p.CanWrite) p.SetValue(target, value);
            else Debug.LogWarning($"[SceneBuilder] PixelPerfectCamera property {name} not found");
        }

        static UIKeyboardRouter MakeEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return go.AddComponent<UIKeyboardRouter>();
        }

        static void MakeMusic(MusicTrack track)
        {
            new GameObject("SceneMusic").AddComponent<SceneMusic>().track = track;
        }

        static RectTransform Content(Canvas canvas)
        {
            var c = UIFactory.Rect("Content", canvas.transform);
            UIFactory.Fill(c);
            return c;
        }

        static void Record(Object o) => PrefabUtility.RecordPrefabInstancePropertyModifications(o);

        // ---------------------------------------------------------------- MainMenu
        static void BuildMainMenu()
        {
            var scene = NewScene();
            MakeCamera(new Vector3(0, 0, -10), 5, false);
            var router = MakeEventSystem();
            MakeMusic(MusicTrack.Menu);
            var canvas = UIFactory.Canvas("Canvas", 0);
            UIBuilders.Background(canvas.transform, 0.55f);
            var content = Content(canvas);
            var ctrl = new GameObject("MainMenuController").AddComponent<MainMenuController>();

            var brand = UIFactory.Rect("Brand", content);
            UIFactory.Place(brand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(900, 250));
            UIFactory.VLayout(brand.gameObject, 4, null, TextAnchor.UpperCenter);
            // Bilingual wordmark from the design bundle: the same art in both languages, so it is never mirrored.
            var lockup = UIFactory.Image(brand, "Wordmark", Skin.brandLockup, Color.white);
            lockup.preserveAspect = true;
            UIFactory.LE(lockup, -1, 214);
            var tag = UIFactory.Label(brand, "Tagline", "app.tagline", 16, UIFactory.TextDim, FontKind.Regular, TextAlign.Center);
            UIFactory.LE(tag, -1, 22);

            var col = UIFactory.Panel(content, "MenuButtons", Skin.panelDim);
            UIFactory.Place(col.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -290), new Vector2(400, 390));
            UIFactory.VLayout(col.gameObject, 9, UIFactory.Pad(18, 16), TextAnchor.UpperCenter);
            ctrl.startButton = UIFactory.Button(col.transform, "StartButton", "menu.start", Skin.iconPlay, 20, 50);
            ctrl.continueButton = UIFactory.Button(col.transform, "ContinueButton", "menu.continue", Skin.iconTarget, 20, 50);
            ctrl.continueLabel = ctrl.continueButton.GetComponentInChildren<LocalizedLabel>();
            ctrl.howToButton = UIFactory.Button(col.transform, "HowToPlayButton", "menu.howto", Skin.iconInfo, 20, 50);
            ctrl.settingsButton = UIFactory.Button(col.transform, "SettingsButton", "menu.settings", Skin.iconGear, 20, 50);
            ctrl.creditsButton = UIFactory.Button(col.transform, "CreditsButton", "menu.credits", Skin.iconCredits, 20, 50);
            ctrl.quitButton = UIFactory.Button(col.transform, "QuitButton", "menu.quit", Skin.iconQuit, 20, 50, true);

            Portrait(content, "NoorPortrait", Skin.portraitNoor, "menu.noor", new Vector2(-400, -110));
            Portrait(content, "OpsPortrait", Skin.portraitOps, "menu.ops", new Vector2(400, -110));

            var version = UIFactory.Label(content, "Version", "menu.version", 14, UIFactory.TextDim, FontKind.Regular, TextAlign.Center);
            UIFactory.Place(version.rectTransform(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(760, 22));
            ctrl.campaignLabel = UIFactory.Label(content, "CampaignScore", "menu.campaign_total", 17, UIFactory.Amber, FontKind.Bold, TextAlign.End);
            UIFactory.Place(ctrl.campaignLabel.rectTransform(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24, 14), new Vector2(360, 26));
            UIFactory.Mirror(ctrl.campaignLabel.gameObject, true, false, false);

            ctrl.howToRoot = UIBuilders.InfoModal(canvas.transform, "HowToPlay", "howto.title", "howto.body", Skin.iconInfo, out var howClose);
            ctrl.howToClose = howClose;
            ctrl.creditsRoot = UIBuilders.InfoModal(canvas.transform, "Credits", "credits.title", "credits.body", Skin.iconCredits, out var credClose);
            ctrl.creditsClose = credClose;
            ctrl.howToRoot.SetActive(false);
            ctrl.creditsRoot.SetActive(false);
            ctrl.confirm = UIBuilders.ConfirmDialog(canvas.transform);
            router.sceneDefault = ctrl.startButton;
            Save(scene, SceneNames.MainMenu);
        }

        static void Portrait(Transform parent, string name, Sprite sprite, string captionKey, Vector2 pos)
        {
            var frame = UIFactory.Panel(parent, name, Skin.panelDim);
            UIFactory.Place(frame.rectTransform, Center, Center, pos, new Vector2(232, 268));
            UIFactory.VLayout(frame.gameObject, 6, UIFactory.Pad(16, 14), TextAnchor.UpperCenter);
            var img = UIFactory.Image(frame.transform, "Image", sprite, Color.white);
            UIFactory.LE(img, -1, 192);
            var cap = UIFactory.Label(frame.transform, "Caption", captionKey, 15, UIFactory.Cyan, FontKind.Bold, TextAlign.Center, TextVAlign.Middle, true);
            UIFactory.LE(cap, -1, 36);
        }

        // ---------------------------------------------------------------- LevelSelect
        static void BuildLevelSelect()
        {
            var scene = NewScene();
            MakeCamera(new Vector3(0, 0, -10), 5, false);
            var router = MakeEventSystem();
            MakeMusic(MusicTrack.Menu);
            var canvas = UIFactory.Canvas("Canvas", 0);
            UIBuilders.Background(canvas.transform, 0.72f);
            var content = Content(canvas);
            var ctrl = new GameObject("LevelSelectController").AddComponent<LevelSelectController>();

            var header = UIFactory.Rect("Header", content);
            UIFactory.Place(header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(900, 56));
            UIFactory.HLayout(header.gameObject, 12, null, TextAnchor.MiddleCenter);
            var hic = UIFactory.Image(header, "Icon", Skin.iconLevels, UIFactory.Cyan);
            UIFactory.LE(hic, 32, 32);
            var title = UIFactory.Label(header, "Title", "levels.title", 34, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 50);

            var row = UIFactory.Rect("Cards", content);
            UIFactory.Place(row, Center, Center, new Vector2(0, 6), new Vector2(1250, 470));
            UIFactory.HLayout(row.gameObject, 20, null, TextAnchor.MiddleCenter);
            ctrl.cards = new LevelCardView[3];
            for (int i = 0; i < 3; i++) ctrl.cards[i] = LevelCard(row, i + 1);

            ctrl.backButton = UIFactory.Button(content, "BackButton", "common.back", Skin.iconBack, 20, 52, true);
            UIFactory.Place((RectTransform)ctrl.backButton.transform, Vector2.zero, Vector2.zero, new Vector2(24, 22), new Vector2(230, 52));
            UIFactory.Mirror(ctrl.backButton.gameObject, true, true, false);
            ctrl.campaignLabel = UIFactory.Label(content, "CampaignScore", "menu.campaign_total", 18, UIFactory.Amber, FontKind.Bold, TextAlign.End);
            UIFactory.Place(ctrl.campaignLabel.rectTransform(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24, 34), new Vector2(420, 28));
            UIFactory.Mirror(ctrl.campaignLabel.gameObject, true, false, false);
            router.sceneDefault = ctrl.cards[0].button;
            Save(scene, SceneNames.LevelSelect);
        }

        static LevelCardView LevelCard(Transform parent, int n)
        {
            var b = UIFactory.Rect("LevelCard_" + n, parent);
            var img = b.gameObject.AddComponent<Image>();
            img.sprite = Skin.btnNormal;
            img.type = Image.Type.Sliced;
            var button = b.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Skin.btnHover,
                pressedSprite = Skin.btnPressed,
                selectedSprite = Skin.btnFocus,
                disabledSprite = Skin.btnDisabled
            };
            b.gameObject.AddComponent<SelectOnHover>();
            b.gameObject.AddComponent<UIButtonSound>();
            UIFactory.LE(b, 400, 440);
            UIFactory.VLayout(b.gameObject, 6, new RectOffset(8, 8, 8, 12), TextAnchor.UpperCenter);
            var view = b.gameObject.AddComponent<LevelCardView>();
            view.button = button;

            view.thumbnail = UIFactory.Image(b, "Thumbnail", Skin.levelThumbs[n - 1], Color.white);
            UIFactory.LE(view.thumbnail, -1, 216);
            var lockOverlay = UIFactory.Rect("LockOverlay", view.thumbnail.transform);
            UIFactory.Fill(lockOverlay);
            var lockDim = UIFactory.Image(lockOverlay, "Dim", Skin.white, new Color(0.02f, 0.04f, 0.09f, 0.72f));
            lockDim.preserveAspect = false;
            UIFactory.Fill(lockDim.rectTransform);
            var lockIcon = UIFactory.Image(lockOverlay, "Lock", Skin.iconLock, UIFactory.TextDim);
            UIFactory.Place(lockIcon.rectTransform, Center, Center, Vector2.zero, new Vector2(64, 64));
            view.lockOverlay = lockOverlay.gameObject;

            var top = UIFactory.Rect("HeaderRow", b);
            UIFactory.HLayout(top.gameObject, 8, new RectOffset(8, 8, 0, 0), TextAnchor.MiddleLeft);
            UIFactory.LE(top, -1, 34);
            view.levelLabel = UIFactory.Label(top, "Level", "levels.level_n", 17, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(view.levelLabel, -1, 32, 1);
            view.statusIcon = UIFactory.Image(top, "StatusIcon", Skin.iconPlay, UIFactory.Cyan);
            UIFactory.LE(view.statusIcon, 32, 32);
            view.statusLabel = UIFactory.Label(top, "Status", "levels.available", 16, UIFactory.Cyan, FontKind.Bold, TextAlign.End);
            UIFactory.LE(view.statusLabel, 120, 32);

            view.titleLabel = UIFactory.Label(b, "Title", "level." + n + ".title", 26, UIFactory.TextColor, FontKind.Bold, TextAlign.Start);
            UIFactory.LE(view.titleLabel, -1, 36);
            view.challengeLabel = UIFactory.Label(b, "Challenge", "level." + n + ".challenge", 16, UIFactory.TextDim, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            UIFactory.LE(view.challengeLabel, -1, 44);

            var bottom = UIFactory.Rect("ScoreRow", b);
            UIFactory.HLayout(bottom.gameObject, 8, new RectOffset(8, 8, 0, 0), TextAnchor.MiddleLeft);
            UIFactory.LE(bottom, -1, 40);
            view.stars = UIBuilders.Stars(bottom, 32, 4);
            UIFactory.LE(view.stars, 108, 32);
            view.bestLabel = UIFactory.Label(bottom, "Best", "levels.no_best", 17, UIFactory.Amber, FontKind.Bold, TextAlign.End);
            UIFactory.LE(view.bestLabel, -1, 32, 1);
            return view;
        }

        // ---------------------------------------------------------------- Settings
        static void BuildSettings(PrefabSet prefabs)
        {
            var scene = NewScene();
            prefabs = PrefabSet.Load();
            MakeCamera(new Vector3(0, 0, -10), 5, false);
            MakeEventSystem();
            MakeMusic(MusicTrack.Menu);
            var canvas = UIFactory.Canvas("Canvas", 0);
            UIBuilders.Background(canvas.transform, 0.72f);
            var ctrl = new GameObject("SettingsSceneController").AddComponent<SettingsSceneController>();
            var panelGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.settingsPanel, canvas.transform);
            var rt = (RectTransform)panelGo.transform;
            UIFactory.Fill(rt);
            Record(rt);
            ctrl.panel = panelGo.GetComponent<SettingsPanel>();
            Save(scene, SceneNames.Settings);
        }

        // ---------------------------------------------------------------- Gameplay
        static void BuildGameplay(GameCatalog catalog, TileSet tiles, PrefabSet prefabs)
        {
            var scene = NewScene();
            // Reload after NewScene(): it unloads assets referenced only from locals (see TileSet.Load).
            catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectBuilder.CatalogPath);
            tiles = TileSet.Load();
            prefabs = PrefabSet.Load();
            var map = RoomMap.Parse(catalog.roomMap.text);
            var cam = MakeCamera(new Vector3(15f, 10.5f, -10f), 11.25f, true);
            MakeEventSystem();
            MakeMusic(MusicTrack.Gameplay);

            // World: tilemaps
            var grid = new GameObject("Grid", typeof(Grid));
            var floor = MakeTilemap(grid.transform, "Floor", -100, true);
            var walls = MakeTilemap(grid.transform, "Walls", -90, true);
            // One static box per solid cell. (A CompositeCollider2D merge produced no geometry for this
            // tilemap in 6000.3, so the plain tilemap collider is used; Noor's circle collider slides over seams.)
            var collision = MakeTilemap(grid.transform, "Collision", 0, false);
            var tileCollider = collision.gameObject.AddComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.None;

            // Floor and wall tiles come from the design layer (Data/server_room_floor.txt); collision from the map.
            var floorText = AssetDatabase.LoadAssetAtPath<TextAsset>(ProjectBuilder.FloorPath);
            if (floorText == null) throw new Exception("Missing " + ProjectBuilder.FloorPath + " (run Tools/import_design_assets.py)");
            var floorRows = floorText.text.TrimStart('﻿').Replace("\r", string.Empty).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (floorRows.Length != map.Height) throw new Exception($"Floor layer has {floorRows.Length} rows, map has {map.Height}");
            for (int y = 0; y < map.Height; y++)
            {
                string row = floorRows[map.Height - 1 - y];
                for (int x = 0; x < map.Width; x++)
                {
                    var p = new Vector3Int(x, y, 0);
                    char code = row[x];
                    if (!tiles.byCode.TryGetValue(code, out var tile)) throw new Exception($"Unknown floor tile code '{code}' at ({x},{y})");
                    if (TileSet.IsWallTile(tiles.idByCode[code])) walls.SetTile(p, tile);
                    else floor.SetTile(p, tile);
                    if (map.IsSolid(x, y)) collision.SetTile(p, tiles.collision);
                }
            }
            floor.CompressBounds();
            walls.CompressBounds();
            collision.CompressBounds();
            if (floor.GetUsedTilesCount() == 0 || collision.GetUsedTilesCount() == 0)
                throw new Exception("Room tilemaps are empty after painting - tile assets were not loaded");

            // World: design props, placed by the bottom-left cell of each object on the map.
            var decor = new GameObject("Decor").transform;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    char c = map.At(x, y);
                    bool first = map.At(x - 1, y) != c && map.At(x, y - 1) != c;
                    if (!first) continue;
                    switch (c)
                    {
                        case 'D': Prop(decor, $"Desk_{x}_{y}", "Props/design_desk", new Vector2(x + 1.5f, y), 0); break;
                        case 'H': Prop(decor, $"Chair_{x}_{y}", "Props/design_chair", new Vector2(x + 0.5f, y), 0); break;
                        case 'P': Prop(decor, $"Plant_{x}_{y}", "Props/design_plant", new Vector2(x + 0.5f, y), 0); break;
                        case 'C': Prop(decor, $"PduCabinet_{x}_{y}", "Props/design_pdu_cabinet", new Vector2(x + 0.5f, y), 0); break;
                        case 'X': Prop(decor, $"Crates_{x}_{y}", "Props/design_crate", new Vector2(x + 0.5f, y), 0); break;
                    }
                }
            }

            // World: racks (prefab instances)
            var serversRoot = new GameObject("Servers").transform;
            foreach (var slot in map.GetServerSlots())
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.serverRack, serversRoot);
                go.name = slot.Id;
                go.transform.position = new Vector3(slot.Cell.x + 0.5f, slot.Cell.y, 0f);
                var st = go.GetComponent<ServerStation>();
                st.serverId = slot.Id;
                st.cell = slot.Cell;
                st.isScheduledSlot = slot.IsScheduledSlot;
                st.decorSprite = catalog.world.rackDecor[0];
                st.body.sprite = st.decorSprite;
                st.glow.enabled = false;
                st.statusIcon.enabled = false;
                Record(go.transform);
                Record(st);
                Record(st.body);
                Record(st.glow);
                Record(st.statusIcon);
            }

            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
            playerGo.transform.position = new Vector3(map.Start.x + 0.5f, map.Start.y + 0.3f, 0f);
            Record(playerGo.transform);
            var player = playerGo.GetComponent<PlayerController>();

            // UI
            var hudCanvas = UIFactory.Canvas("HUD Canvas", 0);
            var hudRoot = UIFactory.Rect("HUD", hudCanvas.transform);
            UIFactory.Fill(hudRoot);
            var hud = hudRoot.gameObject.AddComponent<HudView>();
            BuildTopBar(hudRoot, hud);
            var minimap = BuildSidePanels(hudRoot, hud);
            hud.minimap = minimap;
            var prompt = BuildPrompt(hudRoot, cam);
            var endBanner = BuildEndBanner(hudRoot);

            var overlay = UIFactory.Canvas("Overlay Canvas", 10);
            var briefing = BuildBriefing(overlay.transform);
            var inspection = BuildInspection(overlay.transform);
            var pause = BuildPause(overlay.transform, prefabs);

            var ctrl = new GameObject("GameplayController").AddComponent<GameplayController>();
            ctrl.player = player;
            ctrl.serversRoot = serversRoot;
            ctrl.worldCamera = cam;
            ctrl.hud = hud;
            ctrl.minimap = minimap;
            ctrl.inspection = inspection;
            ctrl.briefing = briefing;
            ctrl.pause = pause;
            ctrl.prompt = prompt;
            ctrl.endBanner = endBanner;
            Save(scene, SceneNames.Gameplay);
        }

        static Tilemap MakeTilemap(Transform grid, string name, int order, bool render)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid, false);
            var r = go.GetComponent<TilemapRenderer>();
            r.sortingOrder = order;
            r.enabled = render;
            r.mode = TilemapRenderer.Mode.Chunk;
            return go.GetComponent<Tilemap>();
        }

        static void Prop(Transform parent, string name, string sprite, Vector2 pos, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.position = pos;
            sr.sprite = ProjectBuilder.LoadSprite(sprite);
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        static RectTransform StatPanel(Transform parent, string name, float width, Sprite icon, Color iconColor, string captionKey,
            out LocalizedLabel value, out Image iconImage, int valueSize = 26)
        {
            var p = UIFactory.Panel(parent, name, Skin.panel);
            UIFactory.LE(p, width, 92);
            UIFactory.HLayout(p.gameObject, 8, new RectOffset(12, 12, 8, 8), TextAnchor.MiddleLeft);
            iconImage = UIFactory.Image(p.transform, "Icon", icon, iconColor);
            UIFactory.LE(iconImage, 32, 32);
            var col = UIFactory.Rect("Text", p.transform);
            UIFactory.VLayout(col.gameObject, 0, null, TextAnchor.MiddleLeft);
            UIFactory.LE(col, -1, 76, 1);
            var cap = UIFactory.Label(col, "Caption", captionKey, 13, UIFactory.TextDim);
            UIFactory.LE(cap, -1, 20);
            value = UIFactory.Label(col, "Value", null, valueSize, UIFactory.TextColor, FontKind.Mono);
            UIFactory.LE(value, -1, 36);
            return p.rectTransform;
        }

        static void BuildTopBar(RectTransform hudRoot, HudView hud)
        {
            var top = UIFactory.Rect("TopBar", hudRoot);
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(-16f, 92f);
            top.anchoredPosition = new Vector2(0f, -8f);
            UIFactory.HLayout(top.gameObject, 8, null, TextAnchor.MiddleCenter);

            var brand = UIFactory.Panel(top, "Brand", Skin.panel);
            UIFactory.LE(brand, 222, 92);
            UIFactory.HLayout(brand.gameObject, 8, new RectOffset(10, 10, 8, 8), TextAnchor.MiddleLeft);
            var logo = UIFactory.Image(brand.transform, "Logo", Skin.logo, Color.white);
            UIFactory.LE(logo, 64, 64);
            var bcol = UIFactory.Rect("Text", brand.transform);
            UIFactory.VLayout(bcol.gameObject, 0, null, TextAnchor.MiddleLeft);
            UIFactory.LE(bcol, -1, 76, 1);
            var bt = UIFactory.Label(bcol, "Title", "app.title", 16, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(bt, -1, 22);
            hud.levelLabel = UIFactory.Label(bcol, "Level", "hud.level", 14, UIFactory.TextColor, FontKind.Bold);
            UIFactory.LE(hud.levelLabel, -1, 20);
            hud.levelTitleLabel = UIFactory.Label(bcol, "LevelTitle", "level.1.title", 13, UIFactory.TextDim);
            UIFactory.LE(hud.levelTitleLabel, -1, 20);

            var health = UIFactory.Panel(top, "Health", Skin.panel);
            UIFactory.LE(health, 292, 92);
            UIFactory.HLayout(health.gameObject, 8, new RectOffset(12, 12, 8, 8), TextAnchor.MiddleLeft);
            var hIcon = UIFactory.Image(health.transform, "Icon", Skin.iconHealth, UIFactory.Cyan);
            UIFactory.LE(hIcon, 32, 32);
            var hcol = UIFactory.Rect("Text", health.transform);
            UIFactory.VLayout(hcol.gameObject, 4, null, TextAnchor.MiddleLeft);
            UIFactory.LE(hcol, -1, 76, 1);
            var hcap = UIFactory.Label(hcol, "Caption", "hud.health", 13, UIFactory.TextDim);
            UIFactory.LE(hcap, -1, 20);
            var barRow = UIFactory.Rect("BarRow", hcol);
            UIFactory.HLayout(barRow.gameObject, 8, null, TextAnchor.MiddleLeft);
            UIFactory.LE(barRow, -1, 30);
            var bar = UIFactory.Image(barRow, "Bar", Skin.barBg, Color.white, true);
            UIFactory.LE(bar, -1, 18, 1);
            var fill = UIFactory.Image(bar.transform, "Fill", Skin.barFill, UIFactory.Green);
            fill.preserveAspect = false;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            UIFactory.Fill(fill.rectTransform, 3, 3, 3, 3);
            hud.healthFill = fill;
            hud.healthValue = UIFactory.Label(barRow, "Value", null, 22, UIFactory.TextColor, FontKind.Mono, TextAlign.End);
            UIFactory.LE(hud.healthValue, 74, 30);

            StatPanel(top, "Time", 150, Skin.iconClock, UIFactory.Cyan, "hud.time", out hud.timeValue, out hud.timeIcon, 26);
            StatPanel(top, "Score", 150, Skin.iconScore, Color.white, "hud.score", out hud.scoreValue, out _, 26);
            StatPanel(top, "Energy", 184, Skin.iconEnergy, UIFactory.Amber, "hud.energy", out hud.energyValue, out _, 26);
            StatPanel(top, "Secured", 132, Skin.statusSecured, Color.white, "hud.targets", out hud.securedValue, out _, 26);
            hud.pauseButton = UIFactory.IconButton(top, "PauseButton", Skin.iconPause, 72);
            UIFactory.LE(hud.pauseButton, 72, 72);
        }

        static MinimapView BuildSidePanels(RectTransform hudRoot, HudView hud)
        {
            var obj = UIFactory.Panel(hudRoot, "ObjectivesPanel", Skin.panelDim);
            UIFactory.Place(obj.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8, -108), new Vector2(144, 196));
            UIFactory.Mirror(obj.gameObject, true, false, false);
            UIFactory.VLayout(obj.gameObject, 6, new RectOffset(10, 8, 8, 8), TextAnchor.UpperLeft);
            var ot = UIFactory.Label(obj.transform, "Title", "hud.objectives", 15, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(ot, -1, 22);
            var list = UIFactory.Rect("List", obj.transform);
            UIFactory.VLayout(list.gameObject, 6, null, TextAnchor.UpperLeft);
            UIFactory.LE(list, -1, -1, -1, 1);
            hud.objectivesList = list;

            var mapPanel = UIFactory.Panel(hudRoot, "MinimapPanel", Skin.panelDim);
            UIFactory.Place(mapPanel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8, -108), new Vector2(144, 116));
            UIFactory.Mirror(mapPanel.gameObject, true, false, false);
            UIFactory.VLayout(mapPanel.gameObject, 4, new RectOffset(8, 8, 6, 8), TextAnchor.UpperCenter);
            var mt = UIFactory.Label(mapPanel.transform, "Title", "hud.map", 13, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(mt, -1, 18);
            var holder = UIFactory.Rect("Map", mapPanel.transform);
            UIFactory.LE(holder, 128, 77);
            var raw = holder.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var markers = UIFactory.Rect("Markers", holder);
            UIFactory.Fill(markers);
            var minimap = mapPanel.gameObject.AddComponent<MinimapView>();
            minimap.mapImage = raw;
            minimap.markerLayer = markers;

            var help = UIFactory.Panel(hudRoot, "ControlsPanel", Skin.panelDim);
            UIFactory.Place(help.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8, -232), new Vector2(144, 84));
            UIFactory.Mirror(help.gameObject, true, false, false);
            var helpText = UIFactory.Label(help.transform, "Text", "hud.controls", 13, UIFactory.TextDim, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            UIFactory.Fill(helpText.rectTransform(), 10, 8, 8, 6);

            var awaiting = UIFactory.Panel(hudRoot, "AwaitingBanner", Skin.panelDim);
            UIFactory.Place(awaiting.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(400, 44));
            UIFactory.HLayout(awaiting.gameObject, 10, new RectOffset(12, 12, 4, 4), TextAnchor.MiddleCenter);
            var aic = UIFactory.Image(awaiting.transform, "Icon", Skin.statusStable, Color.white);
            UIFactory.LE(aic, 32, 32);
            var alabel = UIFactory.Label(awaiting.transform, "Label", "hud.awaiting", 18, UIFactory.Amber, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(alabel, -1, 36);
            awaiting.gameObject.SetActive(false);
            hud.awaitingBanner = awaiting.gameObject;

            var toast = UIFactory.Panel(hudRoot, "Toast", Skin.panelDim);
            UIFactory.Place(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(520, 40));
            toast.raycastTarget = false;
            hud.toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            hud.toastGroup.blocksRaycasts = false;
            hud.toastGroup.alpha = 0f;
            hud.toastLabel = UIFactory.Label(toast.transform, "Label", null, 17, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            UIFactory.Fill(hud.toastLabel.rectTransform(), 10, 10, 2, 2);
            return minimap;
        }

        static InteractionPrompt BuildPrompt(RectTransform hudRoot, Camera cam)
        {
            var container = UIFactory.Rect("InteractionPrompt", hudRoot);
            UIFactory.Fill(container);
            var prompt = container.gameObject.AddComponent<InteractionPrompt>();
            var root = UIFactory.Panel(container, "Bubble", Skin.panel);
            root.raycastTarget = false;
            UIFactory.Place(root.rectTransform, Center, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(214, 40));
            UIFactory.HLayout(root.gameObject, 8, new RectOffset(8, 10, 4, 4), TextAnchor.MiddleCenter);
            var key = UIFactory.Image(root.transform, "Key", Skin.keycap, Color.white, true);
            UIFactory.LE(key, 26, 26);
            var keyLabel = UIFactory.Label(key.transform, "E", null, 15, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            keyLabel.rawText = "E";
            keyLabel.Text.text = "E";
            UIFactory.Fill(keyLabel.rectTransform(), 0, 0, 0, 2);
            var text = UIFactory.Label(root.transform, "Text", "hud.prompt_inspect", 16, UIFactory.TextColor, FontKind.Bold);
            UIFactory.LE(text, -1, 30);
            prompt.root = root.rectTransform;
            prompt.worldCamera = cam;
            return prompt;
        }

        static EndBanner BuildEndBanner(RectTransform hudRoot)
        {
            var container = UIFactory.Rect("EndBanner", hudRoot);
            UIFactory.Fill(container);
            var banner = container.gameObject.AddComponent<EndBanner>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            var strip = UIFactory.Image(root, "Strip", Skin.white, new Color(0.043f, 0.071f, 0.133f, 0.9f));
            strip.preserveAspect = false;
            var srt = strip.rectTransform;
            srt.anchorMin = new Vector2(0f, 0.5f);
            srt.anchorMax = new Vector2(1f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(0f, 120f);
            srt.anchoredPosition = Vector2.zero;
            UIFactory.HLayout(strip.gameObject, 18, null, TextAnchor.MiddleCenter);
            var icon = UIFactory.Image(strip.transform, "Icon", Skin.statusSecured, Color.white);
            UIFactory.LE(icon, 64, 64);
            var label = UIFactory.Label(strip.transform, "Label", "hud.end_victory", 46, UIFactory.Green, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(label, -1, 70);
            banner.root = root.gameObject;
            banner.strip = strip;
            banner.icon = icon;
            banner.label = label;
            return banner;
        }

        static BriefingPanel BuildBriefing(Transform canvas)
        {
            var container = UIFactory.Rect("Briefing", canvas);
            UIFactory.Fill(container);
            var b = container.gameObject.AddComponent<BriefingPanel>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            UIFactory.Dim(root, 0.82f);
            var panel = UIFactory.Panel(root, "Panel", Skin.panel);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(980, 620));
            UIFactory.HLayout(panel.gameObject, 26, new RectOffset(28, 28, 26, 24), TextAnchor.UpperLeft);

            var left = UIFactory.Rect("Assistant", panel.transform);
            UIFactory.VLayout(left.gameObject, 8, null, TextAnchor.UpperCenter);
            UIFactory.LE(left, 210, 560);
            var frame = UIFactory.Panel(left, "PortraitFrame", Skin.panelDim);
            UIFactory.LE(frame, 210, 210);
            var portrait = UIFactory.Image(frame.transform, "Portrait", Skin.portraitOps, Color.white);
            UIFactory.Place(portrait.rectTransform, Center, Center, Vector2.zero, new Vector2(192, 192));
            var name = UIFactory.Label(left, "Name", "briefing.assistant", 17, UIFactory.Cyan, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(name, -1, 26);
            var noor = UIFactory.Image(left, "Noor", Skin.portraitNoor, Color.white);
            UIFactory.LE(noor, -1, 96);
            var noorName = UIFactory.Label(left, "NoorName", "menu.noor", 14, UIFactory.TextDim, FontKind.Regular, TextAlign.Center, TextVAlign.Top, true);
            UIFactory.LE(noorName, -1, 40);

            var right = UIFactory.Rect("Text", panel.transform);
            UIFactory.VLayout(right.gameObject, 8, null, TextAnchor.UpperLeft);
            UIFactory.LE(right, -1, 570, 1);
            b.missionLabel = UIFactory.Label(right, "Mission", "briefing.mission", 28, UIFactory.TextColor, FontKind.Bold);
            UIFactory.LE(b.missionLabel, -1, 38);
            b.factsLabel = UIFactory.Label(right, "Facts", "briefing.facts", 16, UIFactory.Amber, FontKind.Bold);
            UIFactory.LE(b.factsLabel, -1, 24);
            var oc = UIFactory.Label(right, "ObjectiveCaption", "briefing.objective_label", 14, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(oc, -1, 20);
            b.objectiveLabel = UIFactory.Label(right, "Objective", "level.1.objective", 18, UIFactory.TextColor, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            b.assistantLabel = UIFactory.Label(right, "Assistant", "level.1.briefing", 17, UIFactory.CyanLight, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            b.rulesLabel = UIFactory.Label(right, "Rules", "briefing.rules", 15, UIFactory.TextDim, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            b.tutorialLabel = UIFactory.Label(right, "Tutorial", "briefing.tutorial", 15, UIFactory.Green, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            b.controlsLabel = UIFactory.Label(right, "Controls", "briefing.controls", 14, UIFactory.TextDim, FontKind.Bold, TextAlign.Start, TextVAlign.Top, true);
            var spacer = UIFactory.Rect("Spacer", right);
            UIFactory.LE(spacer, -1, 4, -1, 1);
            var buttons = UIFactory.Rect("Buttons", right);
            UIFactory.HLayout(buttons.gameObject, 14, null, TextAnchor.MiddleRight);
            UIFactory.LE(buttons, -1, 56);
            b.backButton = UIFactory.Button(buttons, "BackButton", "briefing.back", Skin.iconBack, 18, 52, true);
            UIFactory.LE(b.backButton, 250, 52);
            b.startButton = UIFactory.Button(buttons, "StartButton", "briefing.start", Skin.iconPlay, 20, 52);
            UIFactory.LE(b.startButton, 260, 52);
            b.scope = UIFactory.Modal(root.gameObject, b.startButton, false);
            b.root = root.gameObject;
            root.gameObject.SetActive(false);
            return b;
        }

        static InspectionPanel BuildInspection(Transform canvas)
        {
            var container = UIFactory.Rect("Inspection", canvas);
            UIFactory.Fill(container);
            var ip = container.gameObject.AddComponent<InspectionPanel>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            var panel = UIFactory.Panel(root, "Panel", Skin.panelAlert);
            UIFactory.Place(panel.rectTransform, Center, Center, new Vector2(262, -18), new Vector2(476, 544));
            UIFactory.VLayout(panel.gameObject, 6, new RectOffset(22, 22, 18, 18), TextAnchor.UpperLeft);

            var header = UIFactory.Rect("Header", panel.transform);
            UIFactory.HLayout(header.gameObject, 10, null, TextAnchor.MiddleLeft);
            UIFactory.LE(header, -1, 36);
            ip.headerIcon = UIFactory.Image(header, "Icon", Skin.statusAlert, Color.white);
            UIFactory.LE(ip.headerIcon, 32, 32);
            ip.titleLabel = UIFactory.Label(header, "Title", "inspect.title", 23, UIFactory.Coral, FontKind.Bold);
            UIFactory.LE(ip.titleLabel, -1, 34, 1);

            ip.deviceLabel = UIFactory.Label(panel.transform, "Device", "inspect.device", 16, UIFactory.TextColor, FontKind.Bold);
            UIFactory.LE(ip.deviceLabel, -1, 24);
            var ev = UIFactory.Label(panel.transform, "EvidenceCaption", "inspect.evidence", 14, UIFactory.Cyan, FontKind.Bold);
            UIFactory.LE(ev, -1, 20);
            ip.clueLabel = UIFactory.Label(panel.transform, "Clue", "threat.malware.clue.0", 17, UIFactory.TextColor, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            UIFactory.LE(ip.clueLabel, -1, -1).minHeight = 66;
            ip.energyLabel = UIFactory.Label(panel.transform, "Energy", "inspect.energy", 16, UIFactory.Amber, FontKind.Bold);
            UIFactory.LE(ip.energyLabel, -1, 24);
            var choose = UIFactory.Label(panel.transform, "ChooseCaption", "inspect.choose", 14, UIFactory.TextDim, FontKind.Bold);
            UIFactory.LE(choose, -1, 20);

            ip.actionButtons = new ActionButtonView[3];
            for (int i = 0; i < 3; i++) ip.actionButtons[i] = ActionButton(panel.transform, i);

            ip.insufficientLabel = UIFactory.Label(panel.transform, "Insufficient", "inspect.insufficient", 14, UIFactory.Coral, FontKind.Bold);
            UIFactory.LE(ip.insufficientLabel, -1, 20);
            ip.feedbackLabel = UIFactory.Label(panel.transform, "Feedback", null, 16, UIFactory.TextColor, FontKind.Regular, TextAlign.Start, TextVAlign.Top, true);
            UIFactory.LE(ip.feedbackLabel, -1, -1).minHeight = 46;
            ip.closeButton = UIFactory.Button(panel.transform, "CloseButton", "inspect.close", Skin.iconClose, 17, 42, true);
            UIFactory.LE(ip.closeButton, -1, 42);

            ip.root = root.gameObject;
            ip.panelRect = panel.rectTransform;
            ip.frame = panel;
            ip.scope = UIFactory.Modal(root.gameObject, ip.actionButtons[0].button, false);
            root.gameObject.SetActive(false);
            return ip;
        }

        static ActionButtonView ActionButton(Transform parent, int index)
        {
            var b = UIFactory.Button(parent, "Action_" + index, "action.isolate_server", Skin.iconTarget, 18, 48);
            var view = b.gameObject.AddComponent<ActionButtonView>();
            view.button = b;
            view.icon = b.transform.Find("Icon").GetComponent<Image>();
            view.nameLabel = b.transform.Find("Label").GetComponent<LocalizedLabel>();
            view.nameLabel.align = TextAlign.Start;
            UIFactory.LE(view.nameLabel, -1, 40, 1);
            var h = b.GetComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleLeft;
            h.padding = new RectOffset(12, 14, 4, 4);
            view.costLabel = UIFactory.Label(b.transform, "Cost", "inspect.cost", 15, UIFactory.Amber, FontKind.Mono, TextAlign.End);
            UIFactory.LE(view.costLabel, 96, 40);
            var dim = b.GetComponent<DisabledDim>();
            dim.graphics = new Graphic[] { view.nameLabel.Text, view.icon, view.costLabel.Text };
            UIFactory.LE(b, -1, 48);
            return view;
        }

        static PauseMenu BuildPause(Transform canvas, PrefabSet prefabs)
        {
            var container = UIFactory.Rect("Pause", canvas);
            UIFactory.Fill(container);
            var pm = container.gameObject.AddComponent<PauseMenu>();
            var root = UIFactory.Rect("Root", container);
            UIFactory.Fill(root);
            UIFactory.Dim(root, 0.75f);
            var panel = UIFactory.Panel(root, "Panel", Skin.panel);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(460, 470));
            UIFactory.VLayout(panel.gameObject, 12, UIFactory.Pad(32, 28), TextAnchor.UpperCenter);
            var header = UIFactory.Rect("Header", panel.transform);
            UIFactory.HLayout(header.gameObject, 12, null, TextAnchor.MiddleCenter);
            UIFactory.LE(header, -1, 56);
            var hic = UIFactory.Image(header, "Icon", Skin.iconPause, UIFactory.Cyan);
            UIFactory.LE(hic, 32, 32);
            var title = UIFactory.Label(header, "Title", "pause.title", 32, UIFactory.TextColor, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 50);
            pm.resumeButton = UIFactory.Button(panel.transform, "ResumeButton", "pause.resume", Skin.iconPlay, 20, 54);
            pm.restartButton = UIFactory.Button(panel.transform, "RestartButton", "pause.restart", Skin.iconRetry, 20, 54);
            pm.settingsButton = UIFactory.Button(panel.transform, "SettingsButton", "pause.settings", Skin.iconGear, 20, 54);
            pm.quitButton = UIFactory.Button(panel.transform, "LeaveButton", "pause.quit", Skin.iconQuit, 20, 54, true);

            var spGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.settingsPanel, root);
            var spRt = (RectTransform)spGo.transform;
            UIFactory.Fill(spRt);
            Record(spRt);
            pm.settings = spGo.GetComponent<SettingsPanel>();
            pm.confirm = UIBuilders.ConfirmDialog(root);
            pm.root = root.gameObject;
            pm.scope = UIFactory.Modal(root.gameObject, pm.resumeButton, false);
            root.gameObject.SetActive(false);
            return pm;
        }

        // ---------------------------------------------------------------- Victory / GameOver
        static RectTransform ResultRow(Transform parent, string key, int labelSize, int valueSize, Color valueColor, out LocalizedLabel label, out LocalizedLabel value)
        {
            var row = UIFactory.Rect("Row_" + key, parent);
            UIFactory.HLayout(row.gameObject, 10, new RectOffset(10, 10, 0, 0), TextAnchor.MiddleLeft);
            UIFactory.LE(row, -1, valueSize + 10);
            label = UIFactory.Label(row, "Label", key, labelSize, UIFactory.TextColor);
            UIFactory.LE(label, -1, valueSize + 6, 1);
            value = UIFactory.Label(row, "Value", null, valueSize, valueColor, FontKind.Mono, TextAlign.End);
            UIFactory.LE(value, 150, valueSize + 6);
            return row;
        }

        static void BuildVictory()
        {
            var scene = NewScene();
            MakeCamera(new Vector3(0, 0, -10), 5, false);
            MakeEventSystem();
            MakeMusic(MusicTrack.None);
            var canvas = UIFactory.Canvas("Canvas", 0);
            UIBuilders.Background(canvas.transform, 0.75f);
            var ctrl = new GameObject("VictoryController").AddComponent<VictoryController>();
            var panel = UIFactory.Panel(canvas.transform, "Panel", Skin.panelSuccess);
            // 860 wide so "Back to mission select" (English, last level) fits its button with the icon.
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(860, 650));
            UIFactory.VLayout(panel.gameObject, 6, new RectOffset(40, 40, 22, 22), TextAnchor.UpperCenter);
            var icon = UIFactory.Image(panel.transform, "Icon", Skin.statusSecured, Color.white);
            UIFactory.LE(icon, -1, 64);
            var title = UIFactory.Label(panel.transform, "Title", "victory.title", 38, UIFactory.Green, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 48);
            var sub = UIFactory.Label(panel.transform, "Subtitle", "victory.subtitle", 18, UIFactory.TextColor, FontKind.Regular, TextAlign.Center);
            UIFactory.LE(sub, -1, 26);
            ctrl.levelLabel = UIFactory.Label(panel.transform, "Level", "briefing.mission", 20, UIFactory.Cyan, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(ctrl.levelLabel, -1, 30);
            ctrl.stars = UIBuilders.Stars(panel.transform, 64, 14);
            ResultRow(panel.transform, "victory.raw", 18, 22, UIFactory.TextColor, out _, out ctrl.rawValue);
            ResultRow(panel.transform, "victory.time_bonus", 18, 22, UIFactory.TextColor, out ctrl.timeBonusLabel, out ctrl.timeBonusValue);
            ResultRow(panel.transform, "victory.health_bonus", 18, 22, UIFactory.TextColor, out _, out ctrl.healthBonusValue);
            var divider = UIFactory.Image(panel.transform, "Divider", Skin.white, new Color(0.25f, 0.72f, 0.91f, 0.35f));
            divider.preserveAspect = false;
            UIFactory.LE(divider, -1, 2);
            ResultRow(panel.transform, "victory.total", 22, 30, UIFactory.Amber, out var totalLabel, out ctrl.totalValue);
            totalLabel.Text.font = UIFactory.GetFont(FontKind.Bold);
            ctrl.statsLabel = UIFactory.Label(panel.transform, "Stats", "victory.stats", 16, UIFactory.TextDim, FontKind.Regular, TextAlign.Center);
            UIFactory.LE(ctrl.statsLabel, -1, 24);
            ctrl.bestLabel = UIFactory.Label(panel.transform, "NewBest", "victory.new_best", 18, UIFactory.Amber, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(ctrl.bestLabel, -1, 26);
            ctrl.campaignLabel = UIFactory.Label(panel.transform, "Campaign", "victory.unlocked", 17, UIFactory.Green, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(ctrl.campaignLabel, -1, 26);
            var buttons = UIFactory.Rect("Buttons", panel.transform);
            UIFactory.HLayout(buttons.gameObject, 14, null, TextAnchor.MiddleCenter);
            UIFactory.LE(buttons, -1, 56);
            ctrl.nextButton = UIFactory.Button(buttons, "NextButton", "victory.next", Skin.iconPlay, 18, 52);
            UIFactory.LE(ctrl.nextButton, 300, 52);
            ctrl.nextLabel = ctrl.nextButton.GetComponentInChildren<LocalizedLabel>();
            ctrl.retryButton = UIFactory.Button(buttons, "RetryButton", "victory.retry", Skin.iconRetry, 18, 52);
            UIFactory.LE(ctrl.retryButton, 224, 52);
            ctrl.levelsButton = UIFactory.Button(buttons, "LevelsButton", "victory.levels", Skin.iconLevels, 18, 52);
            UIFactory.LE(ctrl.levelsButton, 224, 52);
            Save(scene, SceneNames.Victory);
        }

        static void BuildGameOver()
        {
            var scene = NewScene();
            MakeCamera(new Vector3(0, 0, -10), 5, false);
            MakeEventSystem();
            MakeMusic(MusicTrack.None);
            var canvas = UIFactory.Canvas("Canvas", 0);
            UIBuilders.Background(canvas.transform, 0.78f);
            var ctrl = new GameObject("GameOverController").AddComponent<GameOverController>();
            var panel = UIFactory.Panel(canvas.transform, "Panel", Skin.panelAlert);
            UIFactory.Place(panel.rectTransform, Center, Center, Vector2.zero, new Vector2(760, 520));
            UIFactory.VLayout(panel.gameObject, 8, new RectOffset(40, 40, 26, 24), TextAnchor.UpperCenter);
            var icon = UIFactory.Image(panel.transform, "Icon", Skin.statusAlert, Color.white);
            UIFactory.LE(icon, -1, 64);
            var title = UIFactory.Label(panel.transform, "Title", "gameover.title", 38, UIFactory.Coral, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(title, -1, 50);
            ctrl.levelLabel = UIFactory.Label(panel.transform, "Level", "briefing.mission", 20, UIFactory.Cyan, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(ctrl.levelLabel, -1, 30);
            ctrl.reasonLabel = UIFactory.Label(panel.transform, "Reason", "gameover.reason_time", 21, UIFactory.TextColor, FontKind.Bold, TextAlign.Center, TextVAlign.Middle, true);
            UIFactory.LE(ctrl.reasonLabel, -1, 60);
            ctrl.securedLabel = UIFactory.Label(panel.transform, "Secured", "gameover.secured", 19, UIFactory.TextColor, FontKind.Regular, TextAlign.Center);
            UIFactory.LE(ctrl.securedLabel, -1, 28);
            ctrl.rawLabel = UIFactory.Label(panel.transform, "Raw", "gameover.raw", 19, UIFactory.Amber, FontKind.Bold, TextAlign.Center);
            UIFactory.LE(ctrl.rawLabel, -1, 28);
            var hint = UIFactory.Label(panel.transform, "Hint", "gameover.hint", 15, UIFactory.TextDim, FontKind.Regular, TextAlign.Center, TextVAlign.Middle, true);
            UIFactory.LE(hint, -1, 48);
            var spacer = UIFactory.Rect("Spacer", panel.transform);
            UIFactory.LE(spacer, -1, 4, -1, 1);
            var buttons = UIFactory.Rect("Buttons", panel.transform);
            UIFactory.HLayout(buttons.gameObject, 14, null, TextAnchor.MiddleCenter);
            UIFactory.LE(buttons, -1, 56);
            ctrl.retryButton = UIFactory.Button(buttons, "RetryButton", "gameover.retry", Skin.iconRetry, 18, 52);
            UIFactory.LE(ctrl.retryButton, 210, 52);
            ctrl.levelsButton = UIFactory.Button(buttons, "LevelsButton", "gameover.levels", Skin.iconLevels, 18, 52);
            UIFactory.LE(ctrl.levelsButton, 220, 52);
            ctrl.menuButton = UIFactory.Button(buttons, "MenuButton", "gameover.menu", Skin.iconHome, 18, 52, true);
            UIFactory.LE(ctrl.menuButton, 220, 52);
            Save(scene, SceneNames.GameOver);
        }
    }

    static class ComponentExtensions
    {
        public static RectTransform rectTransform(this Component c) => (RectTransform)c.transform;
    }
}
