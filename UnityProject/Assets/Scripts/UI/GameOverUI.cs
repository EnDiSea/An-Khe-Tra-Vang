using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnKhe
{
    public sealed class GameOverUI : MonoBehaviour
    {
        public Text points;
        public Text best;
        public Text record;
        public Button retry;
        public Button changeMode;

        public void Show(int score, int highScore, bool newRecord)
        {
            points.text = score.ToString();
            best.text = $"Kỷ lục  {highScore}";
            record.gameObject.SetActive(newRecord);
            EventSystem.current.SetSelectedGameObject(retry.gameObject);
        }
    }
}
