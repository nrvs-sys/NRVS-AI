using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Time Alive Scorer_ New", menuName = "Entity Behavior/Scorers/Time Alive")]
    public class TimeAliveScorer : EntityBehaviorScorer
    {
        [Header("Time Alive Settings")]
        public MathComparisonType comparisonType;
        [Min(0), Tooltip("The time since the entity behavior controller started is compared to this value (timeSinceStart <comparison> time)")]
        public float time = 3f;


        public override float GetScore(EntityBehaviorController behaviorController)
        {
            bool comparison = MathComparison.Compare(comparisonType, behaviorController.timeSinceStart, time);

            return comparison ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
        }
    }
}
