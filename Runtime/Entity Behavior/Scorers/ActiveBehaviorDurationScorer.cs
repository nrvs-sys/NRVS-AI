using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Active Behavior Duration Scorer_ New", menuName = "Entity Behavior/Scorers/Active Behavior Duration")]
    public class ActiveBehaviorDurationScorer : EntityBehaviorScorer
    {
        [Header("Active Behavior Duration Settings")]
        public EntityBehavior entityBehavior;
        public MathComparisonType comparisonType;
        [Min(0), Tooltip("The time the current behavior has been active is compared to this value (activeTime <comparison> time)")]
        public float time = 3f;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            if (behaviorController.currentBehavior == entityBehavior)
            {
                // Calculate the time the current behavior has been active
                float activeTime = Time.time - behaviorController.currentBehaviorStartTime;

                // Check the comparison
                bool comparison = MathComparison.Compare(comparisonType, activeTime, time);

                // Return the score if the comparison is true, otherwise return 0
                return comparison ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
            }
            else
                return 0;
        }
    }
}
