using UnityEngine;

namespace Canicule
{
    public struct BodyTempData
    {
        public float exhaustion; 
    }


    public class BodyTemperatureExhaustionManager : ExhaustionElement
    {

        public float ModifyExhaustionOverTime( float exhaustion, float target, float upSpeed, float downSpeed)
        {
            if(exhaustion <= target)
            {
                exhaustion += upSpeed * TimerManager.GetDeltaTime();
            }
            else
            {
                exhaustion -= downSpeed * TimerManager.GetDeltaTime();
            }

            return exhaustion;
        }
    }
}
