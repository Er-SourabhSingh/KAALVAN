using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>All recorded and made sounds of the game. Sources and licences: ASSET_INVENTORY.md, section 5.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Sounds")]
    public sealed class SoundSet : ScriptableObject
    {
        public AudioClip forestWind, stream, cicadas, breathCalm, breathHard, beatFar;
        public AudioClip shotRifle, shotShotgun, shotFar, gunLoad, gunEmpty;
        public AudioClip[] stepLeaves, stepSoil, stepRock, twig, tigressGrowl, tigressRoar;

        public static AudioClip Any(AudioClip[] clips) => clips[Random.Range(0, clips.Length)];
    }
}
