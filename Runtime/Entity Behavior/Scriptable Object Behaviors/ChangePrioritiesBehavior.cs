using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Change Priorities_ New", menuName = "Behaviors/Entity Behavior/Change Priorities")]
    public class ChangePrioritiesBehavior : ScriptableObject
    {
        [Header("Settings")]
        public EntityBehaviorPriorities behaviorPriorities;


        public void ChangePriorities(EntityBehaviorController entityBehaviorController)
        {
            if (entityBehaviorController == null)
                return;

            entityBehaviorController.behaviorPriorities = behaviorPriorities;
        }
    }
}
