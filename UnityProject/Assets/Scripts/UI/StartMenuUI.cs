using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnKhe
{
    public sealed class StartMenuUI : MonoBehaviour
    {
        public Button keyboard;
        public Button webcam;
        public Text best;

        public void Show(int highScore)
        {
            best.text = $"Kỷ lục  {highScore}";
            EventSystem.current.SetSelectedGameObject(keyboard.gameObject);
        }
    }
}
