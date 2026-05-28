using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Sequence State Scorer_ New", menuName = "Entity Behavior/Scorers/Sequence State Scorer")]
    public class SequenceStateScorer : EntityBehaviorScorer
    {
        [Header("Sequence Settings")]
        public EntityBehaviorSequence behaviorSequence;

        public int sequenceState;

        public MathComparisonType comparisonType;


        public override float GetScore(EntityBehaviorController behaviorController)
        {
            var activeSequenceState = behaviorController.GetActiveBehaviorSequenceState(behaviorSequence);
            if (activeSequenceState == null)
                return 0;

            int currentIndex = activeSequenceState.currentBehaviorIndex;

            bool comparison = MathComparison.Compare(comparisonType, currentIndex, sequenceState);

            return comparison ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
        }
    }
}
