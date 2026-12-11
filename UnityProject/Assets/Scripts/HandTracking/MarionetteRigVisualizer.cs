using UnityEngine;

namespace AnKhe
{
    [DefaultExecutionOrder(30)]
    public sealed class MarionetteRigVisualizer : MonoBehaviour
    {
        private static readonly int[][] Bones =
        {
            new[] { 0, 1, 2, 3, 4 }, new[] { 0, 5, 6, 7, 8 }, new[] { 5, 9, 10, 11, 12 },
            new[] { 9, 13, 14, 15, 16 }, new[] { 13, 17, 18, 19, 20 }, new[] { 17, 0 }
        };
        private static readonly Color Mint = new Color32(127, 255, 212, 255);
        private static readonly Color Cream = new Color32(231, 214, 172, 255);
        private static readonly Color Shadow = new Color32(39, 84, 82, 255);
        private readonly Vector3[] joints = new Vector3[HandPacket.JointCount];
        private readonly LineRenderer[] wire = new LineRenderer[Bones.Length];
        private readonly LineRenderer[] outline = new LineRenderer[Bones.Length];
        private readonly SpriteRenderer[] dots = new SpriteRenderer[HandPacket.JointCount];
        private LineRenderer headString;
        private LineRenderer wingString;
        private Vector3 indexTip;
        private Vector3 middleTip;
        private float opacity;
        private bool wasVisible;

        public GameManager game;
        public Material material;
        public Sprite dotSprite;
        public bool IsVisible => opacity > 0.01f;

        private void Awake()
        {
            for (int i = 0; i < Bones.Length; i++)
            {
                outline[i] = MakeLine("Hand Outline", Bones[i].Length, 0.075f, 16);
                wire[i] = MakeLine("Hand Bone", Bones[i].Length, 0.043f, 17);
            }
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = new GameObject("Hand Joint").AddComponent<SpriteRenderer>();
                dots[i].transform.SetParent(transform, false);
                dots[i].sprite = dotSprite;
                dots[i].sharedMaterial = material;
                dots[i].sortingOrder = 18;
                dots[i].transform.localScale = Vector3.one * 0.09f / dotSprite.bounds.size.x;
                dots[i].enabled = false;
            }
            headString = MakeLine("Index to Crest", 2, 0.03f, 15);
            wingString = MakeLine("Middle to Wing", 2, 0.03f, 15);
        }

        private void Update()
        {
            bool show = game.State == GameState.Playing && game.Mode == ControlMode.WebcamHand && game.hand.HasHand;
            if (game.State == GameState.StartMenu || game.Mode != ControlMode.WebcamHand)
                opacity = 0f;
            else
                opacity = Mathf.MoveTowards(opacity, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            if (show)
            {
                float smoothing = wasVisible ? Time.unscaledDeltaTime * 20f : 1f;
                float wristX = game.hand.Points[0].x;
                for (int i = 0; i < joints.Length; i++)
                    joints[i] = Vector3.Lerp(joints[i], ToWorld(game.hand.Points[i], wristX), smoothing);
                indexTip = Vector3.Lerp(indexTip, ToWorld(game.hand.Frame.IndexTip, wristX), smoothing);
                middleTip = Vector3.Lerp(middleTip, ToWorld(game.hand.Frame.MiddleTip, wristX), smoothing);
            }
            wasVisible = show;
        }

        private void LateUpdate()
        {
            bool drawn = IsVisible;
            for (int i = 0; i < Bones.Length; i++)
            {
                SetLine(wire[i], Mint, drawn);
                SetLine(outline[i], Shadow, drawn);
                if (!drawn) continue;
                for (int j = 0; j < Bones[i].Length; j++)
                {
                    Vector3 joint = joints[Bones[i][j]];
                    wire[i].SetPosition(j, joint);
                    outline[i].SetPosition(j, joint + Vector3.forward * 0.02f);
                }
            }
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].enabled = drawn;
                if (!drawn) continue;
                dots[i].transform.position = joints[i];
                dots[i].color = WithAlpha(Cream);
            }
            SetLine(headString, Cream, drawn);
            SetLine(wingString, Cream, drawn);
            if (!drawn) return;
            headString.SetPosition(0, indexTip);
            headString.SetPosition(1, game.bird.Puppet.anchorHead.position);
            wingString.SetPosition(0, middleTip);
            wingString.SetPosition(1, game.bird.Puppet.anchorWingTip.position);
        }

        private Vector3 ToWorld(Vector2 point, float wristX)
        {
            const float verticalSpan = 0.26f;
            const float captureAspect = 640f / 480f;
            float x = Mathf.Lerp(0.12f, 0.88f, wristX)
                + (Mathf.Clamp01(point.x) - Mathf.Clamp01(wristX)) * verticalSpan * captureAspect / game.view.aspect;
            float y = Mathf.Lerp(0.72f + verticalSpan, 0.72f, point.y);
            return game.view.ViewportToWorldPoint(new Vector3(x, y, -game.view.transform.position.z));
        }

        private LineRenderer MakeLine(string name, int count, float width, int order)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = count;
            line.startWidth = line.endWidth = width;
            line.numCapVertices = line.numCornerVertices = 3;
            line.sortingOrder = order;
            line.enabled = false;
            return line;
        }

        private void SetLine(LineRenderer line, Color color, bool show)
        {
            line.enabled = show;
            if (show) line.startColor = line.endColor = WithAlpha(color);
        }

        private Color WithAlpha(Color color)
        {
            color.a = opacity;
            return color;
        }
    }
}
