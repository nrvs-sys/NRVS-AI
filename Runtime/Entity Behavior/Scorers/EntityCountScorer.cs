using Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Entity Count Scorer_ New", menuName = "Entity Behavior/Scorers/Entity Count Scorer")]
    public class EntityCountScorer : EntityBehaviorScorer
    {
        [Header("Entity Count Settings")]
        public EntityType entityType;

        public MathComparisonType comparisonType;
        [Min(0), Tooltip("The count of the entity compared to this value")]
        public int count = 1;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            if (Ref.TryGet<EntityManager>(out var entityManager))
            {
                int entityCount = entityManager.GetEntityTypeCount(entityType);
                bool comparison = MathComparison.Compare(comparisonType, entityCount, count);

                return comparison ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
            }

            return 0;
        }
    }
}
