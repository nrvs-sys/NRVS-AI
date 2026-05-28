using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Behavior Cooldown_ New", menuName = "Entity Behavior/Scorers/Behavior Cooldown")]
    public class BehaviorCooldownScorer : EntityBehaviorScorer
    {
        [Header("Behavior Cooldown Settings")]
        public EntityBehavior entityBehavior;

        public float cooldownTime = 1f;

        public MathComparisonType comparisonType;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            for (int i = behaviorController.behaviorHistory.Count - 1; i > 0; i--)
            {
                var item = behaviorController.behaviorHistory.Get(i);

                if (item.behavior == entityBehavior)
                {
                    var cooledDownScore = MathComparison.Compare(comparisonType, Time.time - item.startTime, cooldownTime) ? score : 0;

                    return Mathf.Clamp(cooledDownScore, scoreMin, scoreMax);
                }

            }

            // The behavior has not run, but the "cooled down" score is based on comparison.
            // Assume that if the behavior hasn't run yet it is cooled down.
            var behaviorHasNotRunScore = score;

            // If this is a less than comparison, the scorer is checking for if the behavior is NOT cooled down and so should not return a score since we assume that an unused behavior IS cooled down.
            if (comparisonType == MathComparisonType.LessThan || comparisonType == MathComparisonType.LessThanOrEqual)
                behaviorHasNotRunScore = 0;

            return Mathf.Clamp(behaviorHasNotRunScore, scoreMin, scoreMax);
        }
    }
}
