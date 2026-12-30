using System;
using Kaalvan.Gameplay.Player;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>The clips are made for flat ground. This moves the four feet up or down to the real ground below them.</summary>
    public sealed class FourLegs
    {
        private readonly Transform _root;
        private readonly Func<float, float, float> _ground;
        private readonly Leg[] _legs = new Leg[4];

        private struct Leg { public Transform Upper, Lower, Cannon; }

        public FourLegs(Transform root, Func<float, float, float> ground)
        {
            _root = root;
            _ground = ground;
            for (int i = 0; i < 4; i++)
            {
                string side = i % 2 == 0 ? ".L" : ".R";
                _legs[i] = i < 2
                    ? new Leg { Upper = Bone(root, "humerus" + side), Lower = Bone(root, "radius" + side), Cannon = Bone(root, "metacarpal" + side) }
                    : new Leg { Upper = Bone(root, "femur" + side), Lower = Bone(root, "tibia" + side), Cannon = Bone(root, "metatarsal" + side) };
            }
        }

        public static Transform Bone(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>()) if (t.name == name) return t;
            throw new InvalidOperationException(root.name + " has no bone called " + name);
        }

        public void Fit(float maxStep, float amount)
        {
            foreach (Leg leg in _legs)
            {
                Vector3 under = _root.InverseTransformPoint(leg.Cannon.position);
                under.y = 0f;
                under = _root.TransformPoint(under);
                float move = Mathf.Clamp(_ground(under.x, under.z) - under.y, -maxStep, maxStep) * amount;
                Quaternion turn = leg.Cannon.rotation;
                PersonMoves.Reach(leg.Upper, leg.Lower, leg.Cannon, leg.Cannon.position + Vector3.up * move);
                leg.Cannon.rotation = turn;
            }
        }
    }
}
