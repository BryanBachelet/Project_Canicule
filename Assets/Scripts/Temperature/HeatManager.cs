using System.Collections.Generic;
using UnityEngine;

namespace Canicule.Temperature
{
    [System.Serializable]
    public class HeatManager
    {

        private float m_currentDegree;

        private float m_currentHeatScore;
        private float m_nextStepHeatScore;
        private float m_prevStepHeatScore;

        [SerializeField] private float m_heatScoreResistance = 0;

        private List<HeatSource> m_heatSourcesList = new List<HeatSource>();

        private const float m_minDegreeRoom = 0;
        private const float m_maxDegreeRoom = 55;

        [Header("Debugs parameters")]
        [SerializeField] private bool m_activeTemperaturDebug = false;
        [SerializeField] private bool m_activeRegisterDebug = false;

        public void InitHeatManager(float temperature, float heatResistance)
        {
            m_currentDegree = temperature;
            m_prevStepHeatScore = (- HeatGeneralData.GetValueNextDegreeHeatScore());
            m_nextStepHeatScore = HeatGeneralData.GetValueNextDegreeHeatScore();

            m_heatScoreResistance = heatResistance;
        }

        public void SetHeat(float temperature)
        {
            m_currentDegree = temperature;
        }

        public void UpdateHeatManager()
        {
            float nextHeatScore = m_currentHeatScore;
            float tempHeatScore = 0.0f;
           // tempHeatScore -= m_heatScoreResistance * TimerManager.GetDeltaTime();
            bool m_hasWindow = false;
            int windowCount = 1;

            for (int i = 0; i < m_heatSourcesList.Count; i++)
            {
                float heatScore = m_heatSourcesList[i].ComputeHeatScore(m_currentDegree, tempHeatScore);
               
                if (m_activeTemperaturDebug)
                    Debug.Log($"[Temperature] Add Heat {heatScore} score from {m_heatSourcesList[i].gameObject}");

                if(m_heatSourcesList[i].IsWindow())
                {
                    float windowMultipler = 1;
                    if(windowCount > 1)
                    {
                        windowMultipler = .5f;
                    }
                    nextHeatScore += heatScore * windowMultipler * TimerManager.GetDeltaTime();
                    m_hasWindow = true;
                    windowCount++;
                }
                else
                {
                    tempHeatScore += heatScore ;
                }
               
            }

            if(!m_hasWindow)
            {
                nextHeatScore += tempHeatScore * TimerManager.GetDeltaTime();
            }


            if (nextHeatScore > m_nextStepHeatScore)
            {
                m_currentHeatScore = nextHeatScore - m_nextStepHeatScore;
                IncreaseDegree();
                return;
            }

            if (nextHeatScore < m_prevStepHeatScore)
            {
                m_currentHeatScore = nextHeatScore - m_prevStepHeatScore;
                DecreaseDegree();
                return;
            }

            m_currentHeatScore = nextHeatScore;
            
            if (m_activeTemperaturDebug)
                Debug.Log($"[Temperature] CurrentHeatScore : {m_currentHeatScore}");

        }

        private void IncreaseDegree()
        {
            m_currentDegree++;
            m_nextStepHeatScore = HeatGeneralData.GetValueNextDegreeHeatScore();

            m_currentDegree = Mathf.Clamp(m_currentDegree, m_minDegreeRoom, m_maxDegreeRoom);
            if (m_activeTemperaturDebug)
                Debug.Log($"[Temperature] Increase Degree -> Prev {m_currentDegree - 1} / Current {m_currentDegree}");
        }

        private void DecreaseDegree()
        {
            m_currentDegree--;
            m_prevStepHeatScore = (-HeatGeneralData.GetValueNextDegreeHeatScore());

            m_currentDegree = Mathf.Clamp(m_currentDegree, m_minDegreeRoom, m_maxDegreeRoom);

            if (m_activeTemperaturDebug)
                Debug.Log($"[Temperature] Decrease Degree -> Prev {m_currentDegree +1 } / Current {m_currentDegree}");
        }

        public void RegisterHeatSource(HeatSource heatSource)
        {
            if (!heatSource || m_heatSourcesList.Contains(heatSource)) return;

            if (m_activeRegisterDebug)
                Debug.Log($"[Temperature] Register new heat source {heatSource.gameObject.name}");

            m_heatSourcesList.Add(heatSource);
            m_heatSourcesList.Sort();
        }

        public void UnregisterHeatSource(HeatSource heatSource)
        {
            if (!heatSource || !m_heatSourcesList.Contains(heatSource)) return;

            if (m_activeRegisterDebug)
                Debug.Log($"[Temperature] Unregister heat source {heatSource.gameObject.name}");

            m_heatSourcesList.Remove(heatSource);
            m_heatSourcesList.Sort();
        }

        #region Getter Functions
        public float GetDegree()
        {
            return m_currentDegree;
        }
        #endregion


    }
}
