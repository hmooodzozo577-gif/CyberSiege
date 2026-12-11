using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CyberSiege.EditorTools
{
    /// <summary>
    /// Link check after generation: every public object reference on Cyber Siege components in the six scenes
    /// and three prefabs must be assigned; the build scene list must start at MainMenu; the shared room map must
    /// keep every rack reachable. Menu: Cyber Siege > Validate Content.
    /// </summary>
    public static class ContentValidator
    {
        [MenuItem("Cyber Siege/Validate Content", priority = 2)]
        public static void ValidateFromMenu()
        {
            var log = new StringBuilder();
            int problems = ValidateAll(log);
            Debug.Log(log.ToString());
            if (problems > 0) Debug.LogError($"[Cyber Siege] {problems} validation problem(s)");
        }

        public static int ValidateAll(StringBuilder log)
        {
            int problems = 0;
            log.AppendLine("--- Validation ---");

            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != SceneNames.All.Length || !scenes[0].path.EndsWith("/MainMenu.unity", StringComparison.Ordinal))
            {
                problems++;
                log.AppendLine("PROBLEM build scene list must contain the 6 scenes with MainMenu first");
            }

            foreach (var s in scenes)
            {
                var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
                int sceneProblems = 0;
                int components = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb == null)
                        {
                            sceneProblems++;
                            log.AppendLine($"PROBLEM {scene.name}: missing script on {root.name}");
                            continue;
                        }
                        if (mb.GetType().Namespace != "CyberSiege") continue;
                        components++;
                        sceneProblems += CheckFields(mb, scene.name, log);
                    }
                }
                if (scene.name == SceneNames.Gameplay) sceneProblems += CheckRoomTilemaps(scene, log);
                log.AppendLine($"{scene.name}: {components} Cyber Siege components checked, {sceneProblems} problem(s)");
                problems += sceneProblems;
            }

            foreach (var path in new[] { "ServerRack.prefab", "Player.prefab", "UI/SettingsPanel.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectBuilder.PrefabsFolder + "/" + path);
                if (prefab == null)
                {
                    problems++;
                    log.AppendLine("PROBLEM missing prefab " + path);
                    continue;
                }
                foreach (var mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Namespace == "CyberSiege")
                        problems += CheckFields(mb, path, log);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectBuilder.CatalogPath);
            var map = RoomMap.Parse(catalog.roomMap.text);
            var reach = map.ReachableFrom(map.Start);
            foreach (var slot in map.GetServerSlots())
            {
                if (map.HasAdjacentCellIn(slot.Cell, reach)) continue;
                problems++;
                log.AppendLine($"PROBLEM rack {slot.Id} at {slot.Cell} has no reachable neighbour");
            }
            log.AppendLine($"Room map {map.Width}x{map.Height}, start {map.Start}, {reach.Count} reachable cells, {map.GetServerSlots().Count} racks");
            log.AppendLine($"Validation problems: {problems}");
            return problems;
        }

        /// <summary>Every map cell must be painted (floor or wall) and every solid cell must carry a collision tile.</summary>
        static int CheckRoomTilemaps(UnityEngine.SceneManagement.Scene scene, StringBuilder log)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectBuilder.CatalogPath);
            var map = RoomMap.Parse(catalog.roomMap.text);
            UnityEngine.Tilemaps.Tilemap floor = null, walls = null, collision = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tm in root.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true))
            {
                if (tm.name == "Floor") floor = tm;
                else if (tm.name == "Walls") walls = tm;
                else if (tm.name == "Collision") collision = tm;
            }
            if (floor == null || walls == null || collision == null)
            {
                log.AppendLine("PROBLEM Gameplay: Floor/Walls/Collision tilemaps missing");
                return 1;
            }

            int unpainted = 0, missingCollision = 0, extraCollision = 0, solid = 0;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var p = new Vector3Int(x, y, 0);
                if (!floor.HasTile(p) && !walls.HasTile(p)) unpainted++;
                bool isSolid = map.IsSolid(x, y);
                if (isSolid) solid++;
                if (isSolid && !collision.HasTile(p)) missingCollision++;
                if (!isSolid && collision.HasTile(p)) extraCollision++;
            }
            log.AppendLine($"Gameplay tilemaps: {map.Width * map.Height - unpainted}/{map.Width * map.Height} cells painted, {solid - missingCollision}/{solid} solid cells with collision, {extraCollision} stray collision tiles");
            var tc = collision.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
            int shapes = 0;
            if (tc != null)
            {
                tc.ProcessTilemapChanges();
                shapes = tc.shapeCount;
            }
            log.AppendLine($"Gameplay physics: TilemapCollider2D generates {shapes} shapes for {solid} solid cells");
            int problems = (unpainted > 0 ? 1 : 0) + (missingCollision > 0 ? 1 : 0) + (extraCollision > 0 ? 1 : 0) + (shapes != solid ? 1 : 0);
            if (problems > 0) log.AppendLine("PROBLEM Gameplay: room tilemaps do not match server_room_map");
            return problems;
        }

        static int CheckFields(MonoBehaviour mb, string owner, StringBuilder log)
        {
            int problems = 0;
            foreach (var f in mb.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (f.IsNotSerialized || f.IsDefined(typeof(OptionalReferenceAttribute), false)) continue;
                var value = f.GetValue(mb);
                if (typeof(Object).IsAssignableFrom(f.FieldType))
                {
                    if ((Object)value == null)
                    {
                        problems++;
                        log.AppendLine($"PROBLEM {owner}: {mb.GetType().Name}.{f.Name} on '{mb.name}' is not assigned");
                    }
                }
                else if (value is IList list && f.FieldType.IsArray && typeof(Object).IsAssignableFrom(f.FieldType.GetElementType()))
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if ((Object)list[i] != null) continue;
                        problems++;
                        log.AppendLine($"PROBLEM {owner}: {mb.GetType().Name}.{f.Name}[{i}] on '{mb.name}' is not assigned");
                    }
                }
            }
            return problems;
        }
    }
}
