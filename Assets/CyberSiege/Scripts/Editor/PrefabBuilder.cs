using System.Text;
using UnityEditor;
using UnityEngine;

namespace CyberSiege.EditorTools
{
    public sealed class PrefabSet
    {
        /// <summary>Reloads prefab assets from disk (cached references can be unloaded by NewScene).</summary>
        public static PrefabSet Load()
        {
            GameObject P(string rel)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectBuilder.PrefabsFolder + "/" + rel);
                if (go == null) throw new System.Exception("Missing prefab " + rel);
                return go;
            }

            return new PrefabSet { serverRack = P("ServerRack.prefab"), player = P("Player.prefab"), settingsPanel = P("UI/SettingsPanel.prefab") };
        }

        public GameObject serverRack;
        public GameObject player;
        public GameObject settingsPanel;
    }

    /// <summary>Creates the ServerRack, Player and SettingsPanel prefabs.</summary>
    public static class PrefabBuilder
    {
        public static PrefabSet BuildAll(GameCatalog catalog, StringBuilder log)
        {
            ProjectBuilder.EnsureFolder(ProjectBuilder.PrefabsFolder + "/UI");
            var set = new PrefabSet
            {
                serverRack = BuildServerRack(catalog),
                player = BuildPlayer(catalog),
                settingsPanel = BuildSettingsPanel()
            };
            log.AppendLine("Prefabs: ServerRack, Player, UI/SettingsPanel");
            return set;
        }

        static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildServerRack(GameCatalog c)
        {
            var go = new GameObject("ServerRack");
            var st = go.AddComponent<ServerStation>();

            // Design rack: 16x22 px, pivot at the base; the bottom 16 px sit on its cell, 6 px overhang above.
            const float rackCentre = 11f / 16f;

            var shadow = Sprite(go.transform, "Shadow", c.world.rackShadow, new Vector3(2f / 16f, -1.5f / 16f, 0f), -6);

            var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, rackCentre, 0f);
            glow.transform.localScale = new Vector3(1.35f, 1.25f, 1f);
            glow.sprite = c.world.glow;
            glow.sortingOrder = -5;
            glow.color = new Color(0.25f, 0.72f, 0.91f, 0.2f);

            var body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(go.transform, false);
            body.sprite = c.world.rackStable;
            body.sortingOrder = 0;
            body.spriteSortPoint = SpriteSortPoint.Pivot;

            // Status marker: bottom-centre 22 px above the cell base (design markerOffsetPx), above Noor.
            var icon = new GameObject("Status").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(go.transform, false);
            icon.transform.localPosition = new Vector3(0f, 22f / 16f + 1f / 16f, 0f);
            icon.sprite = c.world.statusStable;
            icon.sortingOrder = 50;

            st.body = body;
            st.glow = glow;
            st.statusIcon = icon;
            st.decorSprite = c.world.rackDecor[0];
            st.alertFx = Fx(go.transform, "AlertFx", new Vector3(0f, rackCentre, 0f), 1);
            st.scanFx = Fx(go.transform, "ScanFx", new Vector3(0f, rackCentre, 0f), 2);
            st.errorFx = Fx(go.transform, "ErrorFx", new Vector3(0f, rackCentre + 0.25f, 0f), 3);
            shadow.enabled = true;
            return Save(go, ProjectBuilder.PrefabsFolder + "/ServerRack.prefab");
        }

        static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector3 pos, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.localPosition = pos;
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        static SpriteFx Fx(Transform parent, string name, Vector3 pos, int order)
        {
            var sr = Sprite(parent, name, null, pos, order);
            sr.enabled = false;
            var fx = sr.gameObject.AddComponent<SpriteFx>();
            fx.target = sr;
            return fx;
        }

        static GameObject BuildPlayer(GameCatalog c)
        {
            var matPath = ProjectBuilder.DataFolder + "/Physics/PlayerNoFriction.physicsMaterial2D";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
            if (mat == null)
            {
                ProjectBuilder.EnsureFolder(ProjectBuilder.DataFolder + "/Physics");
                mat = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var go = new GameObject("Player");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            // Circle at the feet: slides along the per-cell wall boxes without catching on their seams.
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.24f;
            col.offset = new Vector2(0f, 0.24f);
            col.sharedMaterial = mat;

            // Shadow and proximity ring sit under Noor's feet (design player_shadow / vfx_proximity_ring).
            Sprite(go.transform, "Shadow", c.world.playerShadow, new Vector3(0f, 1f / 16f, 0f), -4);
            var ring = Fx(go.transform, "ProximityRing", new Vector3(0f, 1f / 16f, 0f), -3);

            var sr = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(go.transform, false);
            sr.sprite = c.world.noor.idle.down[0];
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.sortingOrder = 0;

            var anim = go.AddComponent<SpriteFrameAnimator>();
            anim.target = sr;
            var pc = go.AddComponent<PlayerController>();
            pc.animator = anim;
            pc.proximityFx = ring;
            return Save(go, ProjectBuilder.PrefabsFolder + "/Player.prefab");
        }

        static GameObject BuildSettingsPanel()
        {
            var canvas = UIFactory.Canvas("TempCanvas", 0);
            var panel = UIBuilders.SettingsPanel(canvas.transform);
            panel.transform.SetParent(null, false);
            var prefab = Save(panel.gameObject, ProjectBuilder.PrefabsFolder + "/UI/SettingsPanel.prefab");
            Object.DestroyImmediate(canvas.gameObject);
            return prefab;
        }
    }
}
