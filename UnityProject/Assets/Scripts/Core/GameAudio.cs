using UnityEngine;

namespace AnKhe
{
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        public AudioSource music;
        public AudioSource effects;
        public AudioClip wingFlap;
        public AudioClip starfruit;
        public AudioClip gold;
        public AudioClip impact;

        private float musicVolume = 0.40f;

        public void SetMix(GameState state, bool paused = false)
        {
            musicVolume = state switch
            {
                GameState.Playing when paused => 0.14f,
                GameState.Playing => 0.32f,
                GameState.GameOver => 0.19f,
                _ => 0.40f
            };

            if (state != GameState.GameOver) effects.Stop();
        }

        private void Update()
        {
            if (music.volume != musicVolume)
                music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.unscaledDeltaTime * 0.9f);
        }

        public void PlayFlap() => effects.PlayOneShot(wingFlap, 0.57f);

        public void PlayPickup(bool isGold) => effects.PlayOneShot(isGold ? gold : starfruit, 0.65f);

        public void PlayImpact()
        {
            effects.Stop();
            effects.PlayOneShot(impact, 0.74f);
        }
    }
}
