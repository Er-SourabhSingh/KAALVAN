using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Kaalvan.Gameplay.Tracking
{
    public static class TrailBuilder
    {
        private const float Spacing = 1.5f;
        private const int PrintsInGroup = 9;
        private const int MissingPrints = 3;
        private const float OldestHours = 7f;

        /// <summary>Prints along the herd's path. Short gaps make the player look around.</summary>
        public static List<Footprint> CreatePrints(ForestMap map)
        {
            var random = new Random(map.Seed + 2);
            var prints = new List<Footprint>();
            IReadOnlyList<Vector2> path = map.TrailPath;
            float walked = 0f, next = 0f;
            int step = 0;
            for (int i = 0; i < path.Count - 1; i++)
            {
                if (walked >= next)
                {
                    next += Spacing;
                    int inPattern = step++ % (PrintsInGroup + MissingPrints);
                    if (inPattern < PrintsInGroup)
                    {
                        Vector2 forward = (path[i + 1] - path[i]).normalized;
                        var side = new Vector2(-forward.y, forward.x);
                        float offset = (step % 2 == 0 ? 0.16f : -0.16f) + (float)random.NextDouble() * 0.1f - 0.05f;
                        Vector2 p = path[i] + side * offset;
                        float progress = i / (float)(path.Count - 1);
                        prints.Add(new Footprint(map.GroundPoint(p), new Vector3(forward.x, 0f, forward.y),
                            "Chital (spotted deer)", Mathf.Lerp(OldestHours, 0.2f, progress)));
                    }
                }
                walked += Vector2.Distance(path[i], path[i + 1]);
            }
            return prints;
        }

        /// <summary>Draws every print in one mesh: two narrow halves, like a deer's hoof.</summary>
        public static void Draw(ForestMap map, IReadOnlyList<Footprint> prints, ForestPalette palette, Transform parent)
        {
            var b = new MeshBuilder();
            foreach (Footprint print in prints)
            {
                Vector3 up = map.NormalAt(print.Position.x, print.Position.z);
                Vector3 forward = Vector3.ProjectOnPlane(print.Direction, up).normalized;
                Vector3 right = Vector3.Cross(up, forward);
                Vector3 centre = print.Position + up * 0.025f;
                Half(b, centre + right * 0.045f, forward, right, false);
                Half(b, centre - right * 0.045f, forward, -right, true);
            }
            var go = new GameObject("Footprints");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.Build("Footprints");
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette.print;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Half(MeshBuilder b, Vector3 c, Vector3 forward, Vector3 outward, bool mirrored)
        {
            // Larger than a real print (about 7 cm), so it can be seen on a phone.
            Vector3 tip = c + forward * 0.17f - outward * 0.02f;
            Vector3 heel = c - forward * 0.13f;
            Vector3 outer = c + outward * 0.055f - forward * 0.03f;
            Vector3 inner = c - outward * 0.03f - forward * 0.03f;
            // Mirroring reverses the corner order, which would make the shape face the ground.
            b.Triangle(tip, mirrored ? heel : outer, mirrored ? outer : heel);
            b.Triangle(tip, mirrored ? inner : heel, mirrored ? heel : inner);
        }
    }
}
