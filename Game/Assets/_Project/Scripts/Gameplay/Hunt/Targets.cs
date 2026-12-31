using System;
using System.Collections.Generic;
using Kaalvan.Gameplay.Animals;
using UnityEngine;

namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>What a living body does when it is hit (SPEC-25, section 3).</summary>
    public enum Effect { None, Wounded, FallsSoon, Falls }

    /// <summary>Everything alive that a bullet can meet.</summary>
    public interface ITarget
    {
        bool Alive { get; }
        bool IsPerson { get; }
        string Name { get; }
        Transform Root { get; }
        /// <summary>How thick the body is; the tigress is 1.</summary>
        float Thick { get; }
        BodyPose Pose();
        Effect Struck(BodyPart part, Vector3 from);
    }

    public readonly struct Strike
    {
        public readonly ITarget Who;
        public readonly BodyPart Part;
        public readonly Effect Effect;
        public readonly float Distance;
        public Strike(ITarget who, BodyPart part, Effect effect, float distance) { Who = who; Part = part; Effect = effect; Distance = distance; }
    }

    public static class Targets
    {
        public static readonly List<ITarget> All = new List<ITarget>();
        private static readonly RaycastHit[] Touched = new RaycastHit[32];

        /// <summary>For a new scene.</summary>
        public static void Clear() => All.Clear();

        /// <summary>What a wound does. Small animals and people die from any hit in the body, larger animals only from head and heart (D-18). A second hit always kills.</summary>
        public static Effect Rule(BodyPart part, bool person, bool small, bool alreadyHurt)
        {
            if (part == BodyPart.None) return Effect.None;
            if (part == BodyPart.Head || alreadyHurt || small) return Effect.Falls;
            if (person) return part == BodyPart.Limb ? Effect.Wounded : Effect.Falls;
            return part == BodyPart.Heart ? Effect.FallsSoon : Effect.Wounded;
        }

        /// <summary>Follows the bullet to the first living thing on its line and tells it. Walls, trees and rocks stop it.</summary>
        public static Strike Shoot(Ray line, Transform shooter, float reach)
        {
            ITarget best = null;
            BodyPart part = BodyPart.None;
            float nearest = reach;
            foreach (ITarget t in All)
            {
                if (!t.Alive || !t.Root.gameObject.activeInHierarchy) continue;
                Vector3 to = t.Root.position + Vector3.up * 0.4f - line.origin;
                float along = Vector3.Dot(to, line.direction);
                if (along < 0f || along > nearest + 2f || Vector3.Cross(line.direction, to).magnitude > 3f) continue;
                BodyPart p = HitRules.Part(line.origin, line.direction, t.Pose(), t.Thick);
                if (p == BodyPart.None || along >= nearest) continue;
                nearest = along;
                part = p;
                best = t;
            }
            if (best == null || Stopped(line, nearest - 0.5f * best.Thick, shooter)) return default;
            return new Strike(best, part, best.Struck(part, line.origin), nearest);
        }

        /// <summary>Something hard lies in the way. Bodies are judged by their own shape, so their simple colliders do not count.</summary>
        private static bool Stopped(Ray line, float distance, Transform shooter)
        {
            int n = Physics.RaycastNonAlloc(line, Touched, Mathf.Max(0f, distance), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Transform t = Touched[i].transform;
                if (!t.IsChildOf(shooter) && !All.Exists(a => a.Root != null && t.IsChildOf(a.Root))) return true;
            }
            return false;
        }
    }

    /// <summary>Points of a living body, measured once in a standing pose and carried by the nearest bones.</summary>
    public sealed class BodyMarks
    {
        private readonly Transform[] _bones = new Transform[13];
        private readonly Vector3[] _in = new Vector3[13];

        /// <param name="limbs">Left and right elbow, left and right knee, left and right hand, left and right foot.</param>
        public BodyMarks(Transform root, (string bone, Vector3 point)[] trunk, string[] limbs)
        {
            for (int i = 0; i < 5; i++)
            {
                _bones[i] = FourLegs.Bone(root, trunk[i].bone);
                _in[i] = _bones[i].InverseTransformPoint(root.TransformPoint(trunk[i].point));
            }
            for (int i = 0; i < 8; i++) _bones[5 + i] = FourLegs.Bone(root, limbs[i]);
        }

        public BodyPose Pose()
        {
            Vector3 P(int i) => _bones[i].TransformPoint(_in[i]);
            return new BodyPose
            {
                Head = P(0), Neck = P(1), Heart = P(2), Chest = P(3), Hips = P(4),
                LeftElbow = P(5), RightElbow = P(6), LeftKnee = P(7), RightKnee = P(8),
                LeftHand = P(9), RightHand = P(10), LeftFoot = P(11), RightFoot = P(12)
            };
        }

        /// <summary>For the animals of kakar.py, cow.py and beasts.py: one skeleton, other sizes. It must be standing.</summary>
        public static BodyMarks FourLegged(Transform root)
        {
            Vector3 At(string bone) => root.InverseTransformPoint(FourLegs.Bone(root, bone).position);
            Vector3 head = At("head"), shoulder = (At("humerus.L") + At("humerus.R")) / 2f, hips = At("pelvis");
            return new BodyMarks(root, new[]
            {
                ("head", head + new Vector3(0f, -0.012f, 0.045f)), ("neck2", Vector3.Lerp(At("neck2"), head, 0.4f)),
                ("chest", shoulder + new Vector3(0f, 0.015f, -0.055f)), ("chest", shoulder + new Vector3(0f, 0.045f, -0.02f)), ("pelvis", hips + new Vector3(0f, -0.01f, 0f))
            }, new[] { "radius.L", "radius.R", "tibia.L", "tibia.R", "forehoof.L", "forehoof.R", "hindhoof.L", "hindhoof.R" });
        }

        /// <summary>For hens (hen.py), which are built four times too large.</summary>
        public static BodyMarks Bird(Transform root) => new BodyMarks(root, new[]
            { ("head", new Vector3(0f, 1.47f, 0.45f)), ("neck1", new Vector3(0f, 1.15f, 0.34f)), ("body", new Vector3(0f, 0.86f, 0.05f)), ("body", new Vector3(0f, 0.90f, 0.22f)), ("body", new Vector3(0f, 0.92f, -0.28f)) },
            new[] { "shin.L", "shin.R", "shin.L", "shin.R", "toes.L", "toes.R", "toes.L", "toes.R" });

        public static BodyMarks Person(Transform root) => new BodyMarks(root, new[]
            { ("head", root.InverseTransformPoint(FourLegs.Bone(root, "head").position) + new Vector3(0f, 0.09f, 0.025f)), ("neck_01", root.InverseTransformPoint(FourLegs.Bone(root, "neck_01").position)),
              ("spine_03", root.InverseTransformPoint(FourLegs.Bone(root, "spine_03").position) + new Vector3(0f, 0.04f, 0.03f)), ("spine_03", root.InverseTransformPoint(FourLegs.Bone(root, "spine_03").position) + new Vector3(0f, 0.08f, 0f)), ("pelvis", root.InverseTransformPoint(FourLegs.Bone(root, "pelvis").position)) },
            new[] { "lowerarm_l", "lowerarm_r", "calf_l", "calf_r", "hand_l", "hand_r", "foot_l", "foot_r" });
    }

    /// <summary>The life of one animal: hit, hurt, dead. Its brain listens to this.</summary>
    public sealed class Quarry : MonoBehaviour, ITarget
    {
        private const float LastSteps = 1.5f;
        private BodyMarks _marks;
        private bool _small;
        private float _fallsIn = -1f;

        public bool Alive { get; private set; } = true;
        public bool Hurt { get; private set; }
        public bool IsPerson => false;
        public string Name { get; private set; }
        public Transform Root => transform;
        public float Thick { get; private set; }
        /// <summary>It is hit but still on its legs; the place the shot came from.</summary>
        public event Action<Vector3> Wounded;
        public event Action Died;

        public void Initialise(string kind, BodyMarks marks, float thick, bool small)
        {
            Name = kind;
            _marks = marks;
            Thick = thick;
            _small = small;
            Targets.All.Add(this);
        }

        public BodyPose Pose() => _marks.Pose();

        public Effect Struck(BodyPart part, Vector3 from)
        {
            Effect e = Alive ? Targets.Rule(part, false, _small, Hurt) : Effect.None;
            if (e == Effect.None) return e;
            if (e == Effect.Falls) { Die(); return e; }
            Hurt = true;
            if (e == Effect.FallsSoon) _fallsIn = LastSteps;
            Wounded?.Invoke(from);
            return e;
        }

        private void Die()
        {
            Alive = false;
            _fallsIn = -1f;
            Died?.Invoke();
        }

        private void Update()
        {
            if (_fallsIn > 0f && (_fallsIn -= Time.deltaTime) <= 0f) Die();
        }

        private void OnDestroy() => Targets.All.Remove(this);
    }
}
