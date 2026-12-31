using System.Collections.Generic;
using Kaalvan.Gameplay.People;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Lets the player speak to anybody outside, and lets neighbours talk to each other when he is near (SPEC-27).</summary>
    public sealed class VillageTalk : MonoBehaviour
    {
        private const float Within = 2.7f, Heard = 13f, Neighbours = 4.5f, NewsLasts = 150f;

        private VillageLife _life;
        private Transform _player;
        private HuntHud _hud;
        private bool _after;
        private readonly Dictionary<Duty, int> _turns = new Dictionary<Duty, int>(); // two reapers never say the same one after the other
        private Villager _speaker, _other;
        private PersonMove _was, _otherWas;
        private string[] _chat;
        private int _line, _lastChat = -1;
        private float _left, _next = 6f, _newsFor;
        private News _news;

        /// <summary>The story speaks now; the neighbours are quiet.</summary>
        public bool Quiet { get; set; }
        public int ChatsHeard { get; private set; }
        public string LastWords { get; private set; }

        public void Initialise(VillageLife life, Transform player, HuntHud hud, bool tigressGone) { _life = life; _player = player; _hud = hud; _after = tigressGone; }

        public void Tell(News news) { _news = news; _newsFor = NewsLasts; }

        /// <summary>Somebody who stands close and has time.</summary>
        public Villager Near()
        {
            Villager best = null;
            float least = Within;
            foreach ((Villager v, Duty _) in _life.OutsideNow)
            {
                float d = Vector3.Distance(v.transform.position, _player.position);
                if (!Free(v) || d > least) continue;
                least = d;
                best = v;
            }
            return best;
        }

        private static bool Free(Villager v) => v.Alive && v.Arrived && v.gameObject.activeSelf && v.Move != PersonMove.Reap;

        public void Speak(Villager v)
        {
            Duty duty = _life.DutyOf(v);
            string words = _newsFor > 0f && _news != News.None ? Talk.Answer(_news, duty) : null;
            _news = News.None;
            if (words == null)
            {
                string[] lines = Talk.Lines(duty, _after, _life.Mood.Fear);
                _turns.TryGetValue(duty, out int turn);
                words = lines[turn % lines.Length];
                _turns[duty] = turn + 1;
            }
            Stop();
            v.Face(_player.position);
            Say(v, null, words, true);
        }

        private void Say(Villager v, Villager to, string words, bool toPlayer)
        {
            _speaker = v;
            _was = v.Move;
            _life.Busy.Add(v);
            if (_was != PersonMove.Squat) v.Play(PersonMove.Talk);
            if (to != null) { v.Face(to.transform.position); to.Face(v.transform.position); }
            _left = 1.6f + words.Length * 0.055f;
            LastWords = words;
            _hud.Speak(v.transform, v.Move == PersonMove.Squat ? 1.25f : 1.95f, $"<b>{Talk.Title(_life.DutyOf(v))}</b>\n{words}", _left, toPlayer);
        }

        /// <summary>He is silent again and does what he did before.</summary>
        private void Rest()
        {
            if (_speaker == null) return;
            if (_speaker.Alive && _speaker.Arrived && _speaker.Move == PersonMove.Talk) _speaker.Play(_was);
            _life.Busy.Remove(_speaker);
            _speaker = null;
        }

        private void Stop()
        {
            Rest();
            if (_other != null) _life.Busy.Remove(_other);
            _other = null;
            _chat = null;
        }

        private void Update()
        {
            if (_life == null) return;
            float dt = Time.deltaTime;
            _newsFor -= dt;
            if (_speaker != null)
            {
                bool gone = !Free(_speaker) || _other != null && !Free(_other);
                if (gone) { Stop(); _hud.Hush(); return; }
                if ((_left -= dt) > 0f) return;
                if (_chat == null || ++_line >= _chat.Length) { Stop(); _next = Random.Range(9f, 18f); return; }
                Villager listener = _speaker, speaker = _other;
                PersonMove before = _otherWas;
                _otherWas = _was;
                Rest();
                _other = listener;
                _life.Busy.Add(listener);
                Say(speaker, listener, _chat[_line], false);
                _was = before;
                return;
            }
            if (Quiet || (_next -= dt) > 0f) return;
            _next = 2f;
            var near = new List<Villager>();
            foreach ((Villager v, Duty _) in _life.OutsideNow) if (Free(v) && Vector3.Distance(v.transform.position, _player.position) < Heard) near.Add(v);
            for (int i = 0; i < near.Count; i++)
                for (int j = i + 1; j < near.Count; j++)
                {
                    if (Vector3.Distance(near[i].transform.position, near[j].transform.position) > Neighbours) continue;
                    string[][] all = Talk.Chats(_after, _life.Mood.Fear);
                    int k = Random.Range(0, all.Length);
                    if (k == _lastChat) k = (k + 1) % all.Length;
                    _lastChat = k;
                    _chat = all[k];
                    _line = 0;
                    _other = near[j];
                    _otherWas = near[j].Move;
                    _life.Busy.Add(_other);
                    Say(near[i], _other, _chat[0], false);
                    ChatsHeard++;
                    return;
                }
        }
    }
}
