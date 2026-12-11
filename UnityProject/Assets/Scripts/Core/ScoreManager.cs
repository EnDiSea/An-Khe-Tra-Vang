using UnityEngine;

namespace AnKhe
{
    public sealed class ScoreManager : MonoBehaviour
    {
        private const string HighScoreKey = "HighScore";

        public int Score { get; private set; }
        public int Best { get; private set; }

        private void Awake() => Best = PlayerPrefs.GetInt(HighScoreKey, 0);

        public void ResetScore() => Score = 0;
        public void Add(int amount) => Score += amount;

        public bool SaveRecord()
        {
            if (Score <= Best) return false;
            Best = Score;
            PlayerPrefs.SetInt(HighScoreKey, Best);
            PlayerPrefs.Save();
            return true;
        }
    }
}
