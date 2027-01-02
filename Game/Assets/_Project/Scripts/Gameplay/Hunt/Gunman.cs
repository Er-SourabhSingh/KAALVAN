using System;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Player;
using UnityEngine;

namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>
    /// Carries a gun in the right hand, brings it to the shoulder, aims over real sights and fires.
    /// Runs after the body has been animated, so both hands can hold the gun.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class Gunman : MonoBehaviour
    {
        private const float SightHeight = 0.0515f, EyeBehind = 0.25f, WideView = 58f, AimView = 19f;
        private const float RifleShootsHigh = 0.2f; // degrees: it was sighted for sea level (chapter 1)
        private const float LongView = 4.5f, RestSway = 0.22f; // lying down with the rifle on a rest (SPEC-29)

        private static readonly int LeavesOpen = Shader.PropertyToID("_LeavesOpen");

        private Transform _body, _eye;
        private Camera _camera;
        private FollowCamera _follow;
        private PlayerMotor _motor;
        private SoundSet _sounds;
        private FearModel _fear;
        private AudioSource _voice;
        private GunSmoke _smoke;
        private Transform _rifle, _shotgun, _martini, _head;
        private Hand _right, _left;
        private bool _wasEye;
        private float _raise, _kick, _loading, _pulse;
        private Quaternion _aim = Quaternion.identity;

        private sealed class Hand
        {
            public Transform Upper, Lower, Wrist, Index, Middle, Pinky;
            public Transform[] Fingers;
            public float PalmSign;
            public Vector3 Along => (Middle.position - Wrist.position).normalized;
            public Vector3 Palm => Vector3.Cross(Along, Index.position - Pinky.position).normalized * PalmSign;
        }

        public Magazine Magazine { get; private set; }
        public bool HasShotgun { get; private set; }
        /// <summary>The old single-shot rifle of the ghooral hunt (SPEC-29).</summary>
        public bool HasMartini { get; private set; }
        public bool Aiming { get; private set; }
        public bool Loading => _loading > 0f;
        /// <summary>0 to 1: hunger and thirst make the hands unsteady.</summary>
        public float Weak { get; set; }
        /// <summary>Lets the automatic check photograph the shooter from outside.</summary>
        public bool SeenFromOutside { get; set; }
        /// <summary>Where the bullet will go now.</summary>
        public Ray Line => new Ray(_eye.position, _aim * Quaternion.Euler(HasShotgun || HasMartini ? 0f : -RifleShootsHigh, 0f, 0f) * Vector3.forward);
        public Transform Gun => HasMartini ? _martini : HasShotgun ? _shotgun : _rifle;
        public event Action<Ray> Fired;
        private const float Heard = 260f;

        public void Initialise(Transform body, Camera view, FollowCamera follow, PlayerMotor motor, SoundSet sounds, FearModel fear, GameObject rifle, GameObject shotgun, Material smoke)
        {
            _body = body;
            _camera = view;
            _eye = view.transform;
            _follow = follow;
            _motor = motor;
            _sounds = sounds;
            _fear = fear;
            _rifle = rifle.transform;
            _shotgun = shotgun.transform;
            _head = FourLegs.Bone(body, "head");
            _right = Find("_r", 1f);
            _left = Find("_l", -1f);
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _smoke = new GameObject("Smoke").AddComponent<GunSmoke>();
            _smoke.Initialise(smoke);
            Restart(3);
        }

        private Hand Find(string side, float palm)
        {
            var hand = new Hand
            {
                Upper = FourLegs.Bone(_body, "upperarm" + side), Lower = FourLegs.Bone(_body, "lowerarm" + side), Wrist = FourLegs.Bone(_body, "hand" + side),
                Index = FourLegs.Bone(_body, "index_01" + side), Middle = FourLegs.Bone(_body, "middle_01" + side), Pinky = FourLegs.Bone(_body, "pinky_01" + side), PalmSign = palm
            };
            hand.Fingers = new Transform[12];
            string[] names = { "index", "middle", "ring", "pinky" };
            for (int i = 0; i < 12; i++) hand.Fingers[i] = FourLegs.Bone(_body, $"{names[i / 3]}_0{i % 3 + 1}{side}");
            return hand;
        }

        public void Restart(int cartridges)
        {
            Magazine = new Magazine(cartridges);
            HasShotgun = HasMartini = false;
            _loading = _kick = _raise = 0f;
            SetAim(false);
        }

        public void TakeMartini(GameObject model, int cartridges)
        {
            _martini = model.transform;
            Restart(0);
            HasMartini = true;
            Magazine = new Magazine(cartridges, 1);
        }

        public void TakeShotgun()
        {
            SetAim(false);
            HasShotgun = true;
            Magazine = new Magazine(2);
        }

        /// <summary>Free roaming: he takes one of his own guns, with the cartridges that belong to it.</summary>
        public void Carry(bool shotgun, Magazine magazine)
        {
            if (Loading) return;
            SetAim(false);
            HasShotgun = shotgun;
            Magazine = magazine;
        }

        public void SetAim(bool on)
        {
            if (on && (Loading || _motor.Tree != null && !_motor.Perched)) return; // both hands are on the bark
            Aiming = on;
            _motor.Aiming = on;
        }

        public void Load()
        {
            if (Loading || !Magazine.CanLoad) return;
            SetAim(false);
            _loading = HasMartini ? Mathf.Lerp(2.8f, 4f, _fear.Fear) : Mathf.Lerp(3.4f, 5f, _fear.Fear); // fingers shake
            _voice.PlayOneShot(_sounds.gunLoad, 0.7f);
        }

        /// <summary>A beat of the heart moves the sights.</summary>
        public void Beat() => _pulse = 1f;

        public void Fire()
        {
            if (!Aiming || _raise < 0.95f || Loading || _kick > 0.3f) return;
            if (!Magazine.Fire()) { _voice.PlayOneShot(_sounds.gunEmpty, 0.6f); return; }
            Ray line = Line;
            _voice.PlayOneShot(HasShotgun ? _sounds.shotShotgun : _sounds.shotRifle, 1f);
            _smoke.Puff(Gun.TransformPoint(0f, 0.03f, HasMartini ? 1.0f : HasShotgun ? 0.95f : 0.85f), line.direction, HasMartini);
            _kick = 1f;
            NoiseSystem.Emit(_motor.transform.position, Heard);
            Fired?.Invoke(line);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _raise = Mathf.MoveTowards(_raise, Aiming ? 1f : 0f, dt / 0.32f);
            _kick = Mathf.MoveTowards(_kick, 0f, dt / (_kick > 0.7f ? 0.4f : 0.9f));
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt / 0.3f);
            if (_loading <= 0f) return;
            _loading -= dt;
            if (_loading <= 0f) Magazine.Load();
        }

        private void LateUpdate()
        {
            if (_body == null) return;
            _rifle.gameObject.SetActive(Gun == _rifle);
            _shotgun.gameObject.SetActive(Gun == _shotgun);
            float raise = Mathf.SmoothStep(0f, 1f, _raise);
            bool eye = _raise > 0.55f && !SeenFromOutside;
            if (eye != _wasEye)
            {
                _wasEye = eye;
                _follow.enabled = !eye;
            }
            _follow.TurnFactor = !eye ? 1f : _motor.Prone ? 0.07f : 0.3f;
            _head.localScale = eye ? Vector3.one * 0.001f : Vector3.one; // the camera stands where the head is
            _camera.fieldOfView = Mathf.Lerp(WideView, _motor.Prone ? LongView : AimView, Mathf.InverseLerp(0.55f, 1f, raise));
            _camera.nearClipPlane = eye ? 0.03f : 0.1f;
            Shader.SetGlobalFloat(LeavesOpen, eye && _motor.Perched ? 3.2f : 0.35f); // he bends the twigs aside
            Quaternion look = Quaternion.Euler(_follow.Pitch, _follow.Yaw, 0f);
            if (eye)
            {
                Vector3 at = _motor.transform.position + Quaternion.Euler(0f, _follow.Yaw, 0f) * EyePlace;
                _eye.SetPositionAndRotation(at, look * Quaternion.Euler(-2.5f * _kick * _kick, 0f, 0f));
            }

            // Two slow waves and the heart. The shooter can wait for the quiet moment between two beats.
            float sway = _fear.SwayDegrees * Steadiness(_motor.CurrentSpeed > 0.3f, _motor.Crouching, _motor.Prone) * (1f + 1.6f * Weak), t = Time.time;
            float side = (Mathf.PerlinNoise(t * 0.55f, 1.3f) - 0.5f) * 2f * sway, up = (Mathf.PerlinNoise(7.7f, t * 0.62f) - 0.5f) * 2f * sway + _pulse * sway * 0.45f;
            _aim = look * Quaternion.Euler(-up, side, 0f);

            Transform gun = Gun;
            Pose hip = _motor.Tree != null && !_motor.Perched ? OnTheBack() : Carried();
            Quaternion turn = _aim * Quaternion.Euler(-9f * _kick * _kick, 0f, 0f);
            Vector3 shoulder = (eye ? _eye.position : _motor.transform.position + Quaternion.Euler(0f, _follow.Yaw, 0f) * EyePlace) + turn * new Vector3(0f, -SightHeight, EyeBehind - 0.05f * _kick);
            if (Loading)
            {
                // Held low and open in both hands, muzzles down.
                turn = Quaternion.Euler(38f, _motor.transform.eulerAngles.y - 25f, 0f);
                shoulder = _motor.transform.position + _motor.transform.rotation * new Vector3(0.12f, _motor.Crouching ? 0.75f : 1.12f, 0.22f);
                raise = 1f;
            }
            else if (_motor.Prone && !eye)
            {
                // On the elbows, the rifle before him.
                turn = Quaternion.Euler(4f, _motor.transform.eulerAngles.y, 0f);
                shoulder = _motor.transform.position + _motor.transform.rotation * new Vector3(0.10f, 0.22f, 0.62f);
                raise = 1f;
            }
            if (Loading && _motor.Prone) shoulder = _motor.transform.position + _motor.transform.rotation * new Vector3(0.12f, 0.24f, 0.55f);
            if (Loading && _motor.Prone) turn = Quaternion.Euler(6f, _motor.transform.eulerAngles.y - 20f, 0f);
            gun.SetPositionAndRotation(Vector3.Lerp(hip.position, shoulder, raise), Quaternion.Slerp(hip.rotation, turn, raise));
            if (raise > 0.02f)
            {
                Hold(_right, gun, new Vector3(0.035f, -0.045f, -0.065f), new Vector3(-0.30f, 0.12f, 0.95f), new Vector3(-0.9f, 0.35f, 0.3f), raise);
                Hold(_left, gun, new Vector3(-0.030f, -0.055f, 0.255f), new Vector3(0.18f, 0.10f, 0.97f), new Vector3(0.25f, 0.95f, -0.1f), raise);
            }
            // The right hand lies at the cheek, too close to be seen sharply; the sights must stay free.
            _right.Upper.localScale = eye ? Vector3.one * 0.001f : Vector3.one;
            Curl(_right, _motor.Tree != null && !_motor.Perched ? 14f : 46f);
            Curl(_left, 40f * raise);
        }

        /// <summary>In the fork of a tree he leans forward, away from the stem: there the eye is higher and further out, or it would look into his own coat.</summary>
        private Vector3 EyePlace => _motor.Perched ? new Vector3(0.03f, 1.20f, 0.28f) : _motor.Prone ? new Vector3(0.05f, LyingEye, 0.45f) : new Vector3(0.06f, _motor.Crouching ? 1.02f : 1.56f, 0.04f);
        public const float LyingEye = 0.34f;

        /// <summary>How much of the sway is left. Lying down with a rest is steadiest.</summary>
        public static float Steadiness(bool walking, bool crouching, bool lying) => lying ? RestSway : (walking ? 2f : 1f) * (crouching ? 0.75f : 1f);

        /// <summary>Slung across the back while he climbs.</summary>
        private Pose OnTheBack()
        {
            Transform t = _motor.transform;
            Quaternion turn = Quaternion.LookRotation(t.up * 0.88f + t.right * 0.47f, -t.forward);
            return new Pose(t.position + t.up * 1.12f - t.forward * 0.21f - turn * new Vector3(0f, 0f, 0.2f), turn);
        }

        /// <summary>At the trail: the gun hangs level in the right hand, at its balance point.</summary>
        private Pose Carried()
        {
            Vector3 grip = _right.Wrist.position + _right.Along * 0.085f + _right.Palm * 0.025f;
            Quaternion turn = Quaternion.Euler(6f, _motor.transform.eulerAngles.y - 3f, 0f);
            return new Pose(grip - turn * new Vector3(0f, 0.0f, 0.115f), turn);
        }

        private static void Hold(Hand hand, Transform gun, Vector3 wrist, Vector3 along, Vector3 palm, float amount)
        {
            Vector3 goal = Vector3.Lerp(hand.Wrist.position, gun.TransformPoint(wrist), amount);
            PersonMoves.Reach(hand.Upper, hand.Lower, hand.Wrist, goal);
            Quaternion now = Quaternion.LookRotation(hand.Along, hand.Palm), wanted = Quaternion.LookRotation(gun.TransformDirection(along), gun.TransformDirection(palm));
            hand.Wrist.rotation = Quaternion.Slerp(Quaternion.identity, wanted * Quaternion.Inverse(now), amount) * hand.Wrist.rotation;
        }

        private static void Curl(Hand hand, float degrees)
        {
            if (degrees < 1f) return;
            Vector3 axis = Vector3.Cross(hand.Along, hand.Palm).normalized;
            for (int i = 0; i < hand.Fingers.Length; i++)
                hand.Fingers[i].rotation = Quaternion.AngleAxis(degrees * (i % 3 == 0 ? 0.7f : 1f), axis) * hand.Fingers[i].rotation;
        }
    }
}
