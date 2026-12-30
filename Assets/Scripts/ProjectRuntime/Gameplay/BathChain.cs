using UnityEngine;

namespace ProjectRuntime.Gameplay
{
    internal static class BathChain
    {
        private static readonly Color32 OUTLINE = new(75, 44, 39, 255);
        private static readonly Color32 GOLD = new(255, 206, 89, 255);

        // Attach to the closest occupied cells, including on L-shaped baths. The
        // offset stays fixed until separation, so no per-frame redraw is needed.
        public static GameObject Create(BathSlideTile first, BathSlideTile second, SpriteRenderer sprite)
        {
            var start = Vector3.zero;
            var end = Vector3.zero;
            var closest = float.MaxValue;
            var secondCells = second.TileShape.GetGridInfoList();
            foreach (var a in first.TileShape.GetGridInfoList())
            {
                var from = first.BottomLeftTransform.TransformPoint(a.y, a.x, 0f);
                foreach (var b in secondCells)
                {
                    var to = second.BottomLeftTransform.TransformPoint(b.y, b.x, 0f);
                    var distance = (to - from).sqrMagnitude;
                    if (distance < closest)
                    {
                        closest = distance;
                        start = from;
                        end = to;
                    }
                }
            }

            var chain = new GameObject("Bath chain");
            chain.transform.SetParent(first.transform, false);
            chain.transform.position = (start + end) * 0.5f;
            chain.transform.right = end - start;
            var length = Mathf.Max(0.56f, Vector3.Distance(start, end) - 0.5f);
            var count = Mathf.Max(3, Mathf.RoundToInt(length / 0.4f) * 2 + 1);
            var spacing = length / count;
            for (var i = 0; i < count; i++)
            {
                var center = (i - count / 2) * spacing;
                var height = i % 2 == 0 ? 0.083f : 0.026f;
                var points = new Vector3[16];
                for (var j = 0; j < points.Length; j++)
                {
                    var angle = j * 2f * Mathf.PI / points.Length;
                    points[j] = new Vector3(center + spacing * 0.76f * Mathf.Cos(angle), height * Mathf.Sin(angle));
                }

                DrawRing(chain.transform, sprite, points, OUTLINE, 0.096f, 2);
                DrawRing(chain.transform, sprite, points, GOLD, 0.05f, 3);
            }

            return chain;
        }

        private static void DrawRing(Transform parent, SpriteRenderer sprite, Vector3[] points, Color color, float width, int order)
        {
            var ring = new GameObject("Link").AddComponent<LineRenderer>();
            ring.transform.SetParent(parent, false);
            ring.sharedMaterial = sprite.sharedMaterial;
            ring.sortingLayerID = sprite.sortingLayerID;
            ring.sortingOrder = order;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.startColor = ring.endColor = color;
            ring.widthMultiplier = width;
            ring.positionCount = points.Length;
            ring.SetPositions(points);
        }
    }
}
