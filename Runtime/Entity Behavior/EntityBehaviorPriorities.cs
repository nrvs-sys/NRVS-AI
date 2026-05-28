using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
    
namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Entity Behavior Priorities_ New", menuName = "Entity Behavior/Entity Behavior Priorities")]
    public class EntityBehaviorPriorities : ScriptableObject
    {
        public List<BehaviorPriority> priorities;

        [Serializable]
        public class BehaviorPriority
        {
            public EntityBehavior behavior;
            public List<EntityBehaviorScorer> scorers;
            public float baseScore = 0f;

            public float GetScore(EntityBehaviorController behaviorController)
            {
                float score = baseScore;
                for (int i = 0; i < scorers.Count; i++)
                    score += scorers[i].GetScore(behaviorController);

                return score;
            }
        }

        public EntityBehavior GetPriorityBehavior(EntityBehaviorController entityBehaviorController)
        {
            BehaviorPriority priority = null;
            float priorityScore = 0f;

            for (int i = 0; i < priorities.Count; i++)
            {
                float score = priorities[i].GetScore(entityBehaviorController);

                if (score > priorityScore || priority == null)
                {
                    priority = priorities[i];
                    priorityScore = score;
                }
            }

            return priority?.behavior;
        }
    }
}
