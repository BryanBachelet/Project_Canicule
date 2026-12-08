using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
namespace Canicule
{
    [ExecuteInEditMode]
    public class RoomPostProcessFeedback : MonoBehaviour
    {
        [Header("Volumes")]
        [SerializeField] private Volume m_defaultVolume;
        [SerializeField] private Volume m_hotVolume;

        [Header("Temperature")]
        [SerializeField] private float m_minTemperatureLerp = 30;
        [SerializeField] private float m_maxTemperatureLerp = 46;

        [Header("Debugs")]
        [SerializeField] private bool m_activateDebugTemperature = false;
        [SerializeField] [Range(28,50)]
        private float m_debugTemperature = 30;

        public void UpdateRoomTemperature(float temperature)
        {
            if(m_activateDebugTemperature)
            {
                temperature = m_debugTemperature;
            }

            float ratio = GameplayUtils.GetThresholdRatio(m_minTemperatureLerp, m_maxTemperatureLerp, temperature);
            m_defaultVolume.weight = 1.0f - ratio;
            m_hotVolume.weight = ratio;
        }
}
}
