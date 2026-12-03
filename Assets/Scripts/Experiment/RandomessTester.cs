using System.Text;
using UnityEngine;

namespace Canicule
{
    public class RandomessTester : MonoBehaviour
    {
        public int sampleSize = 10000;
        public int sampleNumber = 10;

        private float[,] m_samplesArray = { };
        private StringBuilder m_sb;
        private string[] m_samplerStringArray = { };
        public void Start()
        {
            m_samplesArray = new float[sampleNumber,sampleSize];
            m_samplerStringArray = new string[sampleNumber];
            RandomTest();
            SystemUtils.CreateCSV(ToCSV());
        }

        public void RandomTest()
        {
            for (int i = 0; i < sampleNumber; i++)
            {
                LaunchSample(i);
            }
        }

        public void LaunchSample(int columnIndex)
        {
            for (int i = 0; i < sampleSize; i++)
            {
                m_samplesArray[columnIndex, i] = RandomNumber(0.0f, 1.0f);
            }
        }

        public string ToCSV()
        {
            m_sb = new StringBuilder();
            for (int i = 0; i < sampleNumber; i++)
            {
                m_sb.Append($"Sample_{i};");
            }

            for (int i = 0; i < sampleSize; i++)
            {
                m_sb.Append('\n');
                for (int j = 0; j < sampleNumber; j++)
                {
                    m_sb.Append(m_samplesArray[j, i]).Append(';');
                }
            }

            return m_sb.ToString();
        }

        public float RandomNumber(float min, float max)
        {
            float value = UnityRandomNumber(min, max);
            return value;
        }

        private float UnityRandomNumber(float min, float max)
        {
            return UnityEngine.Random.Range(min,max);
        }
    }
}
