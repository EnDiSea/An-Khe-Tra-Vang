using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnKhe
{
    public sealed class GameHUD : MonoBehaviour
    {
        public Text score;
        public Text mode;
        public Text hint;
        public Text connection;
        public Image fill;
        public Button pause;
        public Button resume;
        public Button menu;
        public GameObject pausePanel;

        private static readonly Color Safe = new Color32(102, 141, 116, 255);
        private static readonly Color Heavy = new Color32(214, 159, 67, 255);
        private static readonly Color Full = new Color32(217, 67, 38, 255);
        private float hideHintAt;
        private int connectionState;

        public void Begin(ControlMode control)
        {
            ShowScore(0);
            mode.text = control == ControlMode.Keyboard ? "[SPACE]" : "[HAND]";
            hint.text = control == ControlMode.Keyboard ? "Nhấn Space hoặc click để vỗ cánh"
                : "Hất ngón tay lên để kéo dây vỗ cánh";
            hint.transform.parent.gameObject.SetActive(true);
            connection.transform.parent.gameObject.SetActive(control == ControlMode.WebcamHand);
            connection.text = "Đang chờ HandTracker…";
            connectionState = 0;
            fill.fillAmount = 0f;
            fill.color = Safe;
            hideHintAt = float.PositiveInfinity;
            ShowPause(false);
        }

        public void Launch() => hideHintAt = Time.time + 3f;
        public void ShowScore(int points) => score.text = points.ToString();

        public void ShowTracker(UdpHandReceiver tracker)
        {
            int state = tracker.LastError != null ? 3 : tracker.HasHand ? 2 : tracker.Connected ? 1 : 0;
            if (state == connectionState) return;
            connectionState = state;
            connection.text = state switch
            {
                1 => "Đã kết nối · đưa tay vào khung",
                2 => "Đã nhận diện bàn tay",
                3 => "Cổng 5055 không khả dụng",
                _ => "Đang chờ HandTracker…"
            };
        }

        public void Refresh(float weight)
        {
            fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, weight, Time.deltaTime * 0.85f);
            float displayed = fill.fillAmount;
            fill.color = displayed > 0.75f ? Color.Lerp(Full, Heavy, 0.12f * (Mathf.Sin(Time.time * 8f) + 1f))
                : displayed >= 0.45f ? Heavy : Safe;
            if (hint.transform.parent.gameObject.activeSelf && Time.time >= hideHintAt)
                hint.transform.parent.gameObject.SetActive(false);
        }

        public void ShowPause(bool paused)
        {
            pausePanel.SetActive(paused);
            EventSystem.current.SetSelectedGameObject(paused ? resume.gameObject : null);
        }
    }
}
