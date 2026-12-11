using UnityEngine;

namespace AnKhe
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ObstaclePair : MonoBehaviour
    {
        public Transform canopy;
        public Transform cliff;
        public CollectibleItem starfruit;
        public CollectibleItem gold;
        public float canopyHalfHeight;
        public float cliffHalfHeight;
        private Rigidbody2D body;

        public float X => body.position.x;

        public void Spawn(Vector2 position, float gap)
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = position;
            transform.position = position;
            canopy.localPosition = Vector3.up * (gap * 0.5f + canopyHalfHeight);
            cliff.localPosition = Vector3.down * (gap * 0.5f + cliffHalfHeight);
            starfruit.gameObject.SetActive(false);
            gold.gameObject.SetActive(false);
            float roll = Random.value;
            if (roll < 0.60f) starfruit.Arm(Vector3.zero);
            else if (roll < 0.95f) gold.Arm(new Vector3(0.3f, Random.value < 0.5f ? -0.83f : 0.83f));
            gameObject.SetActive(true);
        }

        public void Move(float distance) => body.MovePosition(body.position + Vector2.left * distance);
    }
}
