using UnityEngine;
using UnityEngine.Events;

namespace Canicule.Temperature
{
    [System.Serializable]
    public struct EnvirommentDayTemperature
    {
        public AnimationCurve m_temperaturePerHour;
        public float m_morningTemperature;
    }

    public class EnvirommentHeatSource : MonoBehaviour
    {
        private NightDayManager m_nightDayManager = null;

        [SerializeField] private EnvirommentDayTemperature[] m_dayTemperature;

        [HideInInspector] public UnityEvent<float> OnTemperatureUpdate;

        #region Unity Functions
        private void Start()
        {
            m_nightDayManager = GameManager.GetNightDayManager();
            GameManager.SubcribeToOnGameEventChange(OnGameStateChange);
        }

        public void Update()
        {
            if (GameManager.GetCurrentGamePhase() == GamePhase.NIGHT)
            {
                UpdateHeatSource();
            }

            // Debug.Log($"[Environment Heat Source] Current Outside Temperature: {GetEnvironmentTemperature()}");
            //Debug.Log("[Environment Heat Source] Day:" + m_nightDayManager.GetDay());
            //Debug.Log("[Environment Heat Source] Hour:" + m_nightDayManager.GetHourRatio());
        }
        #endregion

        public void UpdateHeatSource()
        {
            int day = m_nightDayManager.GetDay();
            float hourRatio = m_nightDayManager.GetHourRatio();
            float degree = m_dayTemperature[day-1].m_temperaturePerHour.Evaluate(hourRatio);
            OnTemperatureUpdate?.Invoke(degree);
        }

        private void OnGameStateChange(GamePhase phase)
        {
            if(phase == GamePhase.MORNING)
            {
                int day = m_nightDayManager.GetDay();
                OnTemperatureUpdate?.Invoke(m_dayTemperature[day].m_morningTemperature);
            }
           
        }

        #region Getter
        public float GetEnvironmentTemperature()
        {
            int day = m_nightDayManager.GetDay();
            float hourRatio = m_nightDayManager.GetHourRatio();
            return m_dayTemperature[day].m_temperaturePerHour.Evaluate(hourRatio);
        }

        public float GetMorningTemperature()
        {
            int day = m_nightDayManager.GetDay();
            return m_dayTemperature[day].m_morningTemperature;
        }
        #endregion

    }
}
