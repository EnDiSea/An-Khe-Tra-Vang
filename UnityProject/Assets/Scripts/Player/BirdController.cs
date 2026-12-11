using UnityEngine;

namespace AnKhe
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BagWeightManager), typeof(BirdPuppetAnimator))]
    public sealed class BirdController : MonoBehaviour
    {
        [SerializeField] private float flapForce = 7.2f;
        [SerializeField] private float baseGravity = 2.1f;
        [SerializeField] private float maxGravity = 3.3f;
        [SerializeField] private float maxFallSpeed = -9.5f;

        private Rigidbody2D body;
        private CircleCollider2D hitbox;
        private BirdPuppetAnimator puppet;
        private GameManager game;
        private bool flying;
        private bool dying;

        public BagWeightManager Bag { get; private set; }
        public BirdPuppetAnimator Puppet => puppet;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<CircleCollider2D>();
            Bag = GetComponent<BagWeightManager>();
            puppet = GetComponent<BirdPuppetAnimator>();
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Place(GameManager manager, Vector2 position)
        {
            game = manager;
            flying = dying = false;
            Bag.ResetWeight();
            body.simulated = true;
            body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            body.rotation = 0;
            body.position = position;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            body.gravityScale = 0;
            hitbox.enabled = true;
            puppet.ResetPose();
        }

        public void Flap()
        {
            if (dying) return;
            flying = true;
            body.linearVelocity = new Vector2(0, flapForce);
            body.gravityScale = Mathf.Lerp(baseGravity, maxGravity, Bag.Normalized);
            puppet.Flap();
        }

        public void Fall()
        {
            flying = false;
            dying = true;
            hitbox.enabled = false;
            body.constraints = RigidbodyConstraints2D.None;
            body.gravityScale = baseGravity;
            body.linearVelocity = new Vector2(1.4f, Mathf.Min(1f, body.linearVelocity.y));
            body.angularVelocity = -280f;
        }

        private void FixedUpdate()
        {
            if (!flying) return;
            body.gravityScale = Mathf.Lerp(baseGravity, maxGravity, Bag.Normalized);
            if (body.linearVelocity.y < maxFallSpeed)
                body.linearVelocity = new Vector2(0, maxFallSpeed);
            if (Mathf.Abs(body.position.y) >= game.FlightLimit)
                game.EndRun();
        }

        private void LateUpdate()
        {
            if (!dying) puppet.Pose(flying ? body.linearVelocity.y : 0f);
        }

        private void OnCollisionEnter2D(Collision2D collision) => game?.EndRun();
        public bool Collect(bool gold, Vector3 position) => game.Collect(gold, position);
    }
}
