using UnityEngine;

namespace AnKhe
{
    public sealed class BagWeightManager : MonoBehaviour
    {
        public float Weight { get; private set; }
        public float Normalized => Weight / 100f;

        public void ResetWeight() => Weight = 0f;
        public void Add(float weight) => Weight = Mathf.Clamp(Weight + weight, 0f, 100f);
    }
}
