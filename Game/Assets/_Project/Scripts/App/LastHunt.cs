using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Sound;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Plays the last hunt (SPEC-22): moves the tigress, the sounds and the words along the steps of HuntCourse.</summary>
    public sealed class LastHunt : MonoBehaviour
    {
        public static readonly Vector2Int Middle = new Vector2Int(100, -100);
        public static readonly Vector2 StartPlace = new Vector2(64f, -197f), Cover = new Vector2(112f, -168f), ShotgunPlace = new Vector2(151f, -192f), RockPlace = new Vector2(95f, -130f);
        private const float RockClose = 11f, ShotgunReach = 14f, SheKeepsAway = 17f;

        private Land _land;
        private Camera _view;
        private FollowCamera _follow;
        private PlayerMotor _player;
        private PlayerInputReader _input;
        private Gunman _gun;
        private HuntedTigress _cat;
        private FearModel _fear;
        private ForestSound _forest;
        private HuntHud _hud;
        private SoundSet _sounds;
        private AudioSource _beat, _far, _throat;
        private Transform _spareGun;
        private HuntPeople _folk;
        private Vector3 _ledge;
        private float _growlIn, _stepTime;
        private int _part;
        private bool _nearing;

        public HuntCourse Course { get; private set; }
        public HuntedTigress Cat => _cat;
        public Gunman Gun => _gun;
        public HuntHud Hud => _hud;
        public int Retries { get; private set; }
        /// <summary>How much danger the player feels now, 0 to 1.</summary>
        public float Pressure { get; private set; }

        public void Initialise(Land land, Camera view, FollowCamera follow, PlayerMotor player, PlayerInputReader input, Gunman gun, HuntedTigress cat, FearModel fear, ForestSound forest, SoundSet sounds, Transform spareGun, Vector3 ledge, HuntPeople folk)
        {
            _land = land; _view = view; _follow = follow; _player = player; _input = input; _gun = gun; _cat = cat; _fear = fear; _forest = forest; _sounds = sounds; _spareGun = spareGun; _ledge = ledge; _folk = folk;
            _hud = new GameObject("Hunt UI").AddComponent<HuntHud>();
            _hud.Initialise();
            _hud.AimTapped += () => _gun.SetAim(!_gun.Aiming);
            _hud.FireTapped += _gun.Fire;
            _hud.LoadTapped += _gun.Load;
            _hud.StoryTapped += Next;
            _gun.Fired += OnFired;
            _beat = ForestSound.Loop(gameObject, sounds.beatFar, 0f);
            _far = gameObject.AddComponent<AudioSource>();
            _throat = cat.gameObject.AddComponent<AudioSource>();
            _throat.spatialBlend = 0.85f;
            _throat.dopplerLevel = 0f;
            _throat.minDistance = 9f;
            _throat.maxDistance = 300f;
            Course = new HuntCourse();
            Course.Changed += OnStep;
            _cat.PutAt(new Vector2(238f, -78f), Cover, TigressMove.Stand);
            _hud.Curtain(true, 0.01f, "Champawat, Kumaon, 1907\n\nTwo hundred and ninety-eight men stand along the ridge with drums, pots and old guns.\nWhen you wave your handkerchief, they will drive the man-eater down to the gorge.\n\nYou have three cartridges.", true);
        }

        public void Store(SaveData d)
        {
            d.step = (int)Course.Step;
            d.cartridges = _gun.Magazine.Total;
            Vector3 p = _player.StandPlace;
            d.x = p.x;
            d.z = p.z;
        }

        /// <summary>Goes on in the grass by the stream. The minutes with the tigress have to be lived in one piece.</summary>
        public void Restore(SaveData d)
        {
            if (d.step == (int)HuntStep.TooEarly) { Next(); return; }
            Again();
            Retries = 0;
        }

        private bool _over, _failed;

        /// <summary>He has shot one of the men. Back to the grass by the stream (R-25.20).</summary>
        private void Fail()
        {
            _failed = true;
            _gun.SetAim(false);
            _hud.Task("");
            _hud.Say("A man falls. The drums stop.", 4f);
            _failedFor = 0f;
        }

        public bool Failed => _failed;
        private float _failedFor;

        private void AfterTheShot(float dt)
        {
            float before = _failedFor;
            _failedFor += dt;
            _hud.ShowGun(false, false, false, "");
            _hud.Mark(_view, null);
            _beat.volume = Mathf.MoveTowards(_beat.volume, 0f, dt * 0.4f);
            if (before < 4f && _failedFor >= 4f) _hud.Curtain(true, 1.5f, "You have shot one of the men who came to help you.\n\nJim Corbett never did this, and the story cannot go on from here.\n\nYou go back to the last saved moment.", true);
        }

        private void Next()
        {
            if (_over) { GorgeBootstrap.StartMission(12); return; }
            if (_failed) { GorgeBootstrap.Repeat(GameMode.Hunt); return; }
            _hud.Curtain(false, 1.2f);
            OnStep(HuntStep.TooEarly);
        }

        private void OnStep(HuntStep step)
        {
            _stepTime = 0f;
            _part = 0;
            _folk.OnStep(step);
            switch (step)
            {
                case HuntStep.TooEarly:
                    _hud.Task("Run down to the short grass by the stream");
                    _hud.Say("The signal went wrong. The beat has begun too soon!");
                    break;
                case HuntStep.Cover:
                    _hud.Task("Crouch in the grass and keep still");
                    break;
                case HuntStep.TurnedBack:
                    _hud.Task("Watch the far slope");
                    _cat.PutAt(new Vector2(238f, -78f), new Vector2(214f, -92f), TigressMove.Stand);
                    _cat.Go(8f, TigressMove.Stand, new Vector2(224f, -86f), new Vector2(210f, -95f), new Vector2(196f, -104f));
                    break;
                case HuntStep.SheStops:
                    _hud.Task("She has broken out on the left");
                    _cat.PutAt(new Vector2(162f, -70f), new Vector2(155f, -92f), TigressMove.Stand);
                    _cat.Go(9f, TigressMove.Stand, new Vector2(156f, -92f), new Vector2(149f, -110f), new Vector2(137f, -124f));
                    break;
                case HuntStep.SheTurns:
                    _hud.Task("She is coming. The point of the shoulder, or the head");
                    Growl(true);
                    Approach();
                    break;
                case HuntStep.EmptyRifle:
                    _hud.Task("Do not move");
                    _hud.Say(_gun.Magazine.Total == 0 ? "She is hit. Both barrels are empty." : "She is hit, and she knows where you are.");
                    _cat.Moves.Play(TigressMove.Threat);
                    _growlIn = 1.2f;
                    break;
                case HuntStep.TheRock:
                    _hud.Say("She turns away and crosses the stream.");
                    _cat.Go(5f, TigressMove.Stand, new Vector2(116f, -140f), new Vector2(105f, -136f), new Vector2(100.5f, -133f));
                    break;
                case HuntStep.Silence:
                    _cat.Die();
                    SaveGame.Close(11);
                    _hud.Task("");
                    _hud.Mark(_view, null);
                    break;
                case HuntStep.Charge:
                    _hud.Task("");
                    _gun.SetAim(false);
                    SoundOf(SoundSet.Any(_sounds.tigressRoar), 1f);
                    _fear.Shock(1f);
                    Vector3 p = _player.Position;
                    _cat.Go(10f, TigressMove.Stand, new Vector2(p.x, p.z));
                    break;
            }
        }

        /// <summary>She comes straight at him, but stops at the length of a spring.</summary>
        private void Approach()
        {
            Vector3 gap = _cat.Position - _player.Position;
            gap.y = 0f;
            Vector3 stop = _player.Position + gap.normalized * Mathf.Min(SheKeepsAway, gap.magnitude * 0.7f);
            _nearing = false;
            _cat.Go(5.5f, TigressMove.Threat, new Vector2(stop.x, stop.z));
        }

        private void OnFired(Ray line)
        {
            _fear.Shock(0.12f);
            if (_failed) return;
            // The tigress keeps to the order of the story. A shot at her never counts for a beater far behind her.
            bool atHer = Vector3.Cross(line.direction, _cat.ChestPosition - line.origin).magnitude < 4f && Vector3.Dot(line.direction, _cat.ChestPosition - line.origin) > 0f;
            if (!atHer && Targets.Shoot(line, _player.transform, 400f).Who != null) { Fail(); return; }
            Hit hit = HitRules.Judge(line.origin, line.direction, _cat.Pose());
            float distance = Vector3.Distance(line.origin, _cat.ChestPosition);
            if (hit != Hit.Miss && Physics.Raycast(line, out RaycastHit stop, distance - 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !stop.transform.IsChildOf(_player.transform) && !stop.transform.IsChildOf(_cat.transform)) hit = Hit.Miss;
            if (hit != Hit.Miss && _gun.HasShotgun && distance > ShotgunReach) hit = Hit.Miss;
            HuntStep step = Course.Step;
            LastHit = hit;
            hit = Course.Shot(hit, distance < ShotgunReach);
            if (step == HuntStep.TurnedBack) _hud.Say(hit == Hit.Miss ? "Much too far." : "Did it touch her? She does not even look.");
            else if (step == HuntStep.SheStops) _hud.Say(hit == Hit.Miss ? "Too high. She has heard it." : "Too far back. She turns.");
            else if (step == HuntStep.SheTurns && Course.Step == HuntStep.SheTurns) _hud.Say(hit == Hit.Miss ? "Missed!" : "Hit, but not deadly. Again!");
            else if (step == HuntStep.TheRock && Course.Step == HuntStep.TheRock) _hud.Say(distance > ShotgunReach ? "Too far for this gun. Go closer." : "Missed.");
        }

        public Hit LastHit { get; private set; }

        private void Growl(bool loud = false) => SoundOf(SoundSet.Any(_sounds.tigressGrowl), loud ? 1f : 0.75f);

        private void SoundOf(AudioClip clip, float volume)
        {
            _throat.pitch = Random.Range(0.93f, 1.05f);
            _throat.PlayOneShot(clip, volume);
        }

        private void Update()
        {
            if (Course == null) return;
            float dt = Time.deltaTime;
            if (_failed) { AfterTheShot(dt); return; }
            _stepTime += dt;
            HuntStep step = Course.Step;
            float away = Vector3.Distance(_cat.Position, _player.Position);
            bool playing = !_hud.Black;
            if (playing && !_over)
                Course.Tick(dt, new HuntFacts
                {
                    AtCover = Flat(_player.Position, Cover) < 6f, Crouching = _player.Crouching, PlayerSpeed = _player.CurrentSpeed,
                    TigressArrived = step == HuntStep.TurnedBack ? _part == 3 : _cat.Arrived, Cartridges = _gun.Magazine.Total, HasShotgun = _gun.HasShotgun, NearRock = away < RockClose
                });

            switch (step)
            {
                case HuntStep.TurnedBack: TurnBack(); break;
                case HuntStep.SheStops: if (_cat.Arrived) _hud.Task("Aim low, behind her shoulder"); break;
                case HuntStep.SheTurns:
                    _cat.Watch(_player.Position, 80f);
                    if (!_nearing && away < SheKeepsAway + 9f) // the last metres she walks
                    {
                        _nearing = true;
                        _cat.Slow(1.5f);
                    }
                    if ((_growlIn -= dt) < 0f) { Growl(); _growlIn = Random.Range(3f, 5f); }
                    break;
                case HuntStep.EmptyRifle:
                    _cat.Watch(_player.Position, 60f);
                    if ((_growlIn -= dt) < 0f) { Growl(true); _growlIn = Random.Range(2.4f, 3.6f); }
                    break;
                case HuntStep.TheRock: OnTheRock(away); break;
                case HuntStep.Silence: End(); break;
                case HuntStep.Charge:
                    if (_part == 0 && (away < 6.5f || _stepTime > 4f)) { _part = 1; _hud.Curtain(true, 0.12f, "She did not miss.\n\nYou go back to the grass by the stream."); _stepTime = 0f; }
                    else if (_part == 1 && _stepTime > 2.6f) Again();
                    break;
            }
            Feel(step, away, dt);
            Magazine m = _gun.Magazine;
            string pocket = _gun.HasShotgun ? "shotgun" : m.Pocket > 0 ? "+ " + m.Pocket : "";
            _hud.ShowGun(_gun.Aiming, _gun.Aiming, !_gun.Loading && m.CanLoad, _gun.Loading ? "loading…" : $"{new string('●', m.Loaded)}{new string('○', Gameplay.Hunt.Magazine.Barrels - m.Loaded)}  {pocket}");
            _hud.Mark(_view, Target(step));
        }

        private Vector3? Target(HuntStep step)
        {
            if (step == HuntStep.TooEarly) return _land.Point(Cover.x, Cover.y) + Vector3.up;
            if (step != HuntStep.TheRock || _gun.Aiming) return null;
            return NeedsShotgun ? _folk.Tahsildar.transform.position + Vector3.up * 1.9f : _ledge + Vector3.up;
        }

        private bool NeedsShotgun => !_gun.HasShotgun && _gun.Magazine.Total == 0;

        /// <summary>The Tahsildar fires twice from the ridge; she turns and goes back over the crest.</summary>
        private void TurnBack()
        {
            if (_part == 0 && _cat.Arrived)
            {
                _part = 1;
                _stepTime = 0f;
                _far.PlayOneShot(_sounds.shotFar, 0.8f);
                _hud.Say("The Tahsildar fires from the ridge!");
            }
            else if (_part == 1 && _stepTime > 1.1f)
            {
                _part = 2;
                _far.PlayOneShot(_sounds.shotFar, 0.7f);
                _cat.Go(9f, TigressMove.Stand, new Vector2(204f, -92f), new Vector2(218f, -84f), new Vector2(240f, -76f));
            }
            else if (_part == 2 && _cat.Arrived)
            {
                _hud.Say("She is gone. Wait.");
                if (_stepTime > 11f) _part = 3;
            }
        }

        private void OnTheRock(float away)
        {
            if (_part == 0 && _cat.Arrived)
            {
                _part = 1;
                Vector3 to = _player.Position - _ledge;
                _cat.LeapTo(_ledge, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            }
            if (NeedsShotgun)
            {
                _hud.Task("Run to the Tahsildar for his shotgun");
                if (Vector3.Distance(_player.Position, _folk.Tahsildar.transform.position) > 2.4f) return;
                _gun.TakeShotgun();
                _spareGun.gameObject.SetActive(false);
                _folk.GunTaken();
                _hud.Say("\"Take it, Sahib! The breech does not close well.\"");
                return;
            }
            _hud.Task(away > ShotgunReach - 2f ? "Go close to the rock" : "Aim and fire");
            if (_gun.HasShotgun && _gun.Magazine.Total == 0) _gun.TakeShotgun();
        }

        private void End()
        {
            if (_over || _stepTime < 15f) return;
            _over = true;
            _gun.SetAim(false);
            _hud.Curtain(true, 3f, "Her two right canine teeth were broken, an old wound from a gun.\nShe could no longer kill what a tiger kills.\n\nThat evening, for the first time in years, people walked the road to Champawat after dark, with torches.\n\nThe count of the dead was given as 436.\nThey had names.", true);
        }

        private void Again()
        {
            Retries++;
            _gun.Restart(3);
            _spareGun.gameObject.SetActive(true);
            _folk.GunBack(_spareGun);
            _player.PutAt(_land.Point(Cover.x, Cover.y) + Vector3.up * 0.1f, 40f);
            _follow.Follow(_player.transform, 40f);
            _input.Clear();
            _cat.PutAt(new Vector2(238f, -78f), Cover, TigressMove.Stand);
            _fear.Calm();
            Course.Retry();
            _hud.Curtain(false, 1.2f);
        }

        private void Feel(HuntStep step, float away, float dt)
        {
            float least = step switch { HuntStep.TooEarly => 0.28f, HuntStep.Cover => 0.22f, HuntStep.TurnedBack => 0.42f, HuntStep.SheStops => 0.55f, HuntStep.SheTurns => 0.7f, HuntStep.EmptyRifle => 1f, HuntStep.TheRock => 0.6f, HuntStep.Charge => 1f, _ => 0f };
            Pressure = step == HuntStep.Silence ? 0f : Mathf.Max(least, step >= HuntStep.SheStops ? Mathf.InverseLerp(60f, 12f, away) * 0.9f : 0f);
            bool near = step >= HuntStep.SheStops && step != HuntStep.Silence || step == HuntStep.Silence && _stepTime < 5f;
            _forest.Danger = near ? 1f : 0f;
            float men = step switch { HuntStep.TooEarly => 0.42f, HuntStep.Cover => 0.36f, HuntStep.TurnedBack => 0.36f, HuntStep.SheStops => 0.22f, HuntStep.SheTurns => 0.10f, _ => 0f };
            _beat.volume = Mathf.MoveTowards(_beat.volume, men, dt * 0.12f);
        }

        private static float Flat(Vector3 a, Vector2 b) => Vector2.Distance(new Vector2(a.x, a.z), b);
    }
}
