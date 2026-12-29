using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Tracking;
using Kaalvan.Gameplay.World;
using Kaalvan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kaalvan.App
{
    /// <summary>Creates every system in a fixed order and connects them. The only class that knows them all.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private int seed = 7;
        [SerializeField] private ForestPalette palette;
        [SerializeField] private PlayerMovementConfig playerConfig;
        [SerializeField] private DeerConfig deerConfig;
        [SerializeField] private MissionConfig missionConfig;
        [SerializeField] private Camera viewCamera;

        private HerdMission _mission;
        private Herd _herd;

        public void Configure(ForestPalette forest, PlayerMovementConfig player, DeerConfig deer, MissionConfig mission, Camera view)
        {
            palette = forest;
            playerConfig = player;
            deerConfig = deer;
            missionConfig = mission;
            viewCamera = view;
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var map = new ForestMap(seed);
            Transform world = new GameObject("World").transform;
            ForestBuilder.Build(map, palette, world);
            List<Footprint> prints = TrailBuilder.CreatePrints(map);
            TrailBuilder.Draw(map, prints, palette, world);
            Physics.SyncTransforms();

            PlayerMotor motor = CreatePlayer(map, prints, out PlayerInputReader input, out PlayerInteractor interactor);

            _herd = new GameObject("Herd").AddComponent<Herd>();
            _herd.Initialise(deerConfig, playerConfig, map, motor, palette);

            _mission = new HerdMission(missionConfig.observeDistance, missionConfig.observeSeconds);
            _herd.Fled += _mission.HerdFled;

            Hud hud = new GameObject("UI").AddComponent<Hud>();
            hud.Initialise(input, interactor, _mission, _herd);
            hud.RestartAsked += () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            foreach (Footprint print in prints)
                print.WasExamined += (p, first) =>
                {
                    hud.ShowPrint(p);
                    if (first) _mission.PrintExamined();
                };
        }

        private PlayerMotor CreatePlayer(ForestMap map, List<Footprint> prints, out PlayerInputReader input, out PlayerInteractor interactor)
        {
            var player = new GameObject("Player");
            player.transform.position = map.GroundPoint(map.PlayerStart) + Vector3.up * 0.1f;
            player.AddComponent<CharacterController>();
            var motor = player.AddComponent<PlayerMotor>();
            motor.Initialise(playerConfig);
            player.AddComponent<PlayerVisual>().Initialise(motor, palette);

            var follow = viewCamera.gameObject.AddComponent<FollowCamera>();
            follow.Follow(player.transform, 0f);
            input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerController>().Initialise(input, motor, follow);
            interactor = player.AddComponent<PlayerInteractor>();
            interactor.Initialise(new List<IInteractable>(prints), viewCamera.transform, missionConfig.interactRange);
            return motor;
        }

        private void Update()
        {
            _mission?.Tick(Time.deltaTime, _herd.NearestDistance());
        }
    }
}
