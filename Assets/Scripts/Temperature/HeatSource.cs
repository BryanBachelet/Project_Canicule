using System;
using UnityEngine;

namespace Canicule.Temperature
{
    public class HeatSource : MonoBehaviour, IComparable<HeatSource>
    {
        [SerializeField] private string m_name = "";
        [SerializeField] protected float m_temperature = 0.0f;
        [SerializeField] protected bool m_isActive = true;
        [SerializeField] protected float m_baseHeatScoreRatio = 1.0f;

        [SerializeField] private bool m_deactiveAutomaticRegistering = false;

        [Header("Window Parameters")]
        [SerializeField] protected bool m_isWindow;

        private Rooms.Room m_room;

#if UNITY_EDITOR || UNITY_DEVELOPMENT
        private float m_lastHeatScore = 0.0f;
#endif

        #region Unity Function
        public void Start()
        {
            m_room = GetComponentInParent<Rooms.Room>();

            if (!m_room) return;

            if (!m_deactiveAutomaticRegistering)
            {
                HeatManager heatManager = m_room.GetHeatManager();
                heatManager.RegisterHeatSource(this);
            }
        }
        #endregion

        public virtual float ComputeHeatScore(float refTemperature, float heatScore)
        {
            if (!m_isActive) return 0;

            float sign = Mathf.Sign((m_temperature - refTemperature));
            float baseHeatScore = HeatGeneralData.GetPositifHeatScoreGain();
            if (sign < 0)
            {
                baseHeatScore = HeatGeneralData.GetNegatifHeatScoreGain();
            }
            else if (m_temperature == refTemperature)
            {
                baseHeatScore = 0;
            }

            float m_heatScore = baseHeatScore + ((m_temperature - refTemperature) * HeatGeneralData.GetRatioPerDegreeGap());
#if UNITY_EDITOR || UNITY_DEVELOPMENT
            m_lastHeatScore = m_heatScore * m_baseHeatScoreRatio;
#endif
            return m_heatScore * m_baseHeatScoreRatio;
        }

        public void ActiveHeatSource() { m_isActive = true; }

        public void DeactiveHeatSource() { m_isActive = false; }

        public float GetTemperature() { return m_temperature; }

        public void SetTemperature(float degree)
        {
            m_temperature = degree;
        }

        public void SetTemperatureScoreRatio(float scoreRatio)
        {
            m_baseHeatScoreRatio = Mathf.Clamp(scoreRatio, 0.001f, float.MaxValue);
        }

        public void SetDeactivateAutomaticRegisteringOption(bool state)
        {
            m_deactiveAutomaticRegistering = state;
        }

        public bool IsWindow()
        {
            return m_isWindow;
        }

        public int CompareTo(HeatSource other)
        {
            if (other == null)
                return 1;
            if (other.m_isWindow == m_isWindow)
            {
                return 0;
            }
            else 
            {
                if (m_isWindow)
                {
                    return 1;
                }
                else
                {
                    return -1;
                }
            }


        }

        #region Debug Functions

#if UNITY_EDITOR || UNITY_DEVELOPMENT

        public void OnDrawGizmosSelected()
        {
            BorsalinoTools.ScreenDebuggerTool.AddMessage($"[HeatSource] Current temperutre {m_temperature}");
            BorsalinoTools.ScreenDebuggerTool.AddMessage($"[HeatSource] Current gain degree score point {m_lastHeatScore}");
        }


#endif

        #endregion

    }

}
