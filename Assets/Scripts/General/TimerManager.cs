using UnityEngine;

namespace Canicule
{
    public static class TimerManager 
    {
        private static float m_deltaTimeMultiplier = 1;
        private static float m_fixedTimeMultiplier = 1;

        public static float GetDeltaTime()
        {
            return m_deltaTimeMultiplier * Time.deltaTime;
        }

        public static float GetFixedTime()
        {
            return m_fixedTimeMultiplier * Time.fixedDeltaTime;
        }

        public static void ChangeDeltaTimeSpeed(float value)
        {
            m_deltaTimeMultiplier = value;
        }

        public static void ChangeFixedTimeSpeed(float value)
        {
            m_fixedTimeMultiplier = value;
        }
    }
}
