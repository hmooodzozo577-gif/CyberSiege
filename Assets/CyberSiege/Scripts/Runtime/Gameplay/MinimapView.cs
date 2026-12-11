using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Simplified minimap generated from the room map (one pixel per cell, point filtered) with markers
    /// for the player and every scheduled target (blue standby, coral alert, green secured).
    /// Orientation is identical in Arabic and English.
    /// </summary>
    public class MinimapView : MonoBehaviour
    {
        public RawImage mapImage;
        public RectTransform markerLayer;

        sealed class Marker
        {
            public ServerStation Station;
            public Image Image;
            public RectTransform Rect;
        }

        readonly List<Marker> markers = new List<Marker>();
        RoomMap map;
        Transform player;
        RectTransform playerMarker;
        Texture2D texture;

        public void Build(RoomMap roomMap, IEnumerable<ServerStation> targets, Transform playerTransform)
        {
            map = roomMap;
            player = playerTransform;
            UIFactory.EnsureSkin();
            var skin = UIFactory.Skin;

            texture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "MinimapTexture"
            };
            var floor = UIFactory.Hex("283653");
            var wall = UIFactory.Hex("3A5C86");
            var rack = UIFactory.Hex("1B2438");
            var prop = UIFactory.Hex("1F2A42");
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    char c = map.At(x, y);
                    Color col = floor;
                    if (c == '#') col = wall;
                    else if (RoomMap.IsServerChar(c)) col = rack;
                    else if (RoomMap.IsSolidChar(c)) col = prop;
                    texture.SetPixel(x, y, col);
                }
            }
            texture.Apply(false, false);
            mapImage.texture = texture;

            foreach (var st in targets)
            {
                var img = UIFactory.Image(markerLayer, "Marker_" + st.serverId, skin.markerDot, UIFactory.Cyan);
                var rt = img.rectTransform;
                PlaceMarker(rt, st.Center, new Vector2(9, 9));
                markers.Add(new Marker { Station = st, Image = img, Rect = rt });
            }

            var p = UIFactory.Image(markerLayer, "Marker_Player", skin.markerPlayer, Color.white);
            playerMarker = p.rectTransform;
            PlaceMarker(playerMarker, player.position, new Vector2(10, 10));
        }

        void PlaceMarker(RectTransform rt, Vector2 world, Vector2 size)
        {
            var n = new Vector2(Mathf.Clamp01(world.x / map.Width), Mathf.Clamp01(world.y / map.Height));
            rt.anchorMin = n;
            rt.anchorMax = n;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        void Update()
        {
            if (map == null) return;
            if (player != null) PlaceMarker(playerMarker, (Vector2)player.position + new Vector2(0f, 0.3f), new Vector2(10, 10));
            bool calm = GameSession.Settings.reduceFlashing;
            foreach (var m in markers)
            {
                switch (m.Station.State)
                {
                    case TargetState.Active:
                        var c = UIFactory.Coral;
                        if (!calm) c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                        m.Image.color = c;
                        m.Rect.sizeDelta = new Vector2(11, 11);
                        break;
                    case TargetState.Secured:
                        m.Image.color = UIFactory.Green;
                        m.Rect.sizeDelta = new Vector2(9, 9);
                        break;
                    default:
                        m.Image.color = UIFactory.Cyan;
                        m.Rect.sizeDelta = new Vector2(8, 8);
                        break;
                }
            }
        }

        void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }
    }
}
