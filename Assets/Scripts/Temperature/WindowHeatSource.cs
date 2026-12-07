using UnityEngine;

namespace Canicule.Temperature
{
    public class WindowHeatSource : HeatSource
    {
        [Header("Window Parameters")]
        [SerializeField] private AnimationCurve m_windowHeatScoreRatio;

        public override float ComputeHeatScore(float refTemperature, float heatScore)
        {
            if (!m_isActive) return 0;
            float sign = Mathf.Sign((m_temperature - refTemperature));
            if(sign == -1)
            {
                heatScore = -heatScore;
            }

            return m_windowHeatScoreRatio.Evaluate(heatScore) * sign * m_baseHeatScoreRatio;
        }
    }
}
