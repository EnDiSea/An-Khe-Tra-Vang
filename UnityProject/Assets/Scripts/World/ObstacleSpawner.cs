using UnityEngine;

namespace AnKhe
{
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        public ObstaclePair prefab;
        private readonly ObstaclePair[] pool = new ObstaclePair[6];
        private float delay;

        public float Speed { get; private set; } = 3.2f;

        private void Awake()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = Instantiate(prefab, transform);
                pool[i].gameObject.SetActive(false);
            }
        }

        public void ResetPool()
        {
            foreach (var pair in pool) pair.gameObject.SetActive(false);
            delay = 0f;
            Speed = 3.2f;
        }

        public void Step(int score, float halfWidth, bool webcam)
        {
            float difficulty = Mathf.Clamp01(score / 40f);
            Speed = Mathf.Lerp(3.2f, 4.6f, difficulty);
            ObstaclePair available = null;
            foreach (var pair in pool)
            {
                if (pair.gameObject.activeSelf && pair.X < -halfWidth - 2.4f)
                    pair.gameObject.SetActive(false);
                if (pair.gameObject.activeSelf) pair.Move(Speed * Time.fixedDeltaTime);
                else available = pair;
            }

            delay -= Time.fixedDeltaTime;
            if (delay > 0f || available == null) return;
            float gap = Mathf.Lerp(4f, 3.4f, difficulty);
            float maxCenter = webcam ? 2.2f - gap / 2f : 1.5f;
            available.Spawn(new Vector2(halfWidth + 1.9f, Random.Range(-1.8f, maxCenter)), gap);
            delay = Mathf.Lerp(2.1f, 1.55f, difficulty);
        }
    }
}
