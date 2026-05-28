using NaughtyAttributes;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Condition Scorer_ New", menuName = "Entity Behavior/Scorers/Condition")]
    public class ConditionScorer : EntityBehaviorScorer
    {
        [SerializeField, Expandable]
        ConditionBehavior conditionBehavior;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            if (conditionBehavior is ConditionBehavior<EntityBehaviorController> entityBehaviorControllerConditionBehavior)
                return entityBehaviorControllerConditionBehavior.If(behaviorController) ? 1 : 0;
            else
                return conditionBehavior.If() ? 1 : 0;
        }
    }
}
