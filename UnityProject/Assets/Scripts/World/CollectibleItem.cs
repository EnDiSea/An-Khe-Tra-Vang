using UnityEngine;

namespace AnKhe
{
    public sealed class CollectibleItem : MonoBehaviour
    {
        public bool gold;
        private Vector3 origin;
        private float phase;

        public void Arm(Vector3 position)
        {
            origin = position;
            phase = Random.value * Mathf.PI * 2f;
            transform.localPosition = position;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * 3.5f + phase) * 0.15f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out BirdController bird) && bird.Collect(gold, transform.position))
                gameObject.SetActive(false);
        }
    }
}
