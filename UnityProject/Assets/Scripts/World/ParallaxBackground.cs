using UnityEngine;

namespace AnKhe
{
    public sealed class ParallaxBackground : MonoBehaviour
    {
        public SpriteRenderer first;
        public SpriteRenderer second;
        public Camera view;
        private float offset;

        public void Move(float speed)
        {
            Vector2 size = first.sprite.bounds.size;
            float scale = Mathf.Max((view.orthographicSize * 2f + 0.35f) / size.y,
                (view.orthographicSize * view.aspect * 2f + 0.35f) / size.x);
            float width = size.x * scale;
            offset = Mathf.Repeat(offset + speed * 0.35f * Time.deltaTime, 2f * width);
            bool mirrored = offset >= width;
            float x = (width / 2f) - (view.orthographicSize * view.aspect) - offset % width - 0.15f;
            first.transform.SetLocalPositionAndRotation(new Vector3(x, 0, 0), Quaternion.identity);
            second.transform.SetLocalPositionAndRotation(new Vector3(x + width, 0, 0), Quaternion.identity);
            first.transform.localScale = second.transform.localScale = Vector3.one * scale;
            first.flipX = mirrored;
            second.flipX = !mirrored;
        }
    }
}
