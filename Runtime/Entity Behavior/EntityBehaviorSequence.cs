using System;
using System.Collections.Generic;
using UnityEngine;
using NRVS.Utilities;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Entity Behavior Sequence_ New", menuName = "Entity Behavior/Entity Behavior Sequence")]
    public class EntityBehaviorSequence : EntityBehavior
    {
        [Header("Sequence Settings")]
        public List<BehaviorDuration> behaviorSequence;

        public bool loop;

        [Serializable]
        public class BehaviorDuration
        {
            public EntityBehavior behavior;
            [Tooltip("The behavior sequence will progress after this duration")]
            public float duration;
            [Tooltip("When any conditions are true, the behavior sequence will progress")]
            public List<ConditionBehavior> continueConditions;
        }

        public override void Enter(EntityBehaviorController owner)
        {
            base.Enter(owner);

            if (behaviorSequence == null || behaviorSequence.Count == 0)
                return;

            var sequenceState = owner.PushBehaviorSequenceState(this);
            sequenceState.currentBehaviorIndex = 0;
            sequenceState.behaviorStartTime = Time.time;

            owner.InvokeBehaviorEnter(behaviorSequence[sequenceState.currentBehaviorIndex].behavior);
        }

        public override void Execute(EntityBehaviorController owner)
        {
            base.Execute(owner);

            var sequenceState = owner.GetActiveBehaviorSequenceState(this);
            if (sequenceState == null)
                return;

            var currentBehaviorIndex = sequenceState.currentBehaviorIndex;
            var behaviorStartTime = sequenceState.behaviorStartTime;

            if (currentBehaviorIndex >= behaviorSequence.Count)
                return;

            float currentTime = Time.time;
            bool durationComplete = currentTime - behaviorStartTime >= behaviorSequence[currentBehaviorIndex].duration;
            bool continueConditionsMet = CheckContinueConditions(owner, currentBehaviorIndex);
            bool isLastBehavior = currentBehaviorIndex >= behaviorSequence.Count - 1;
            bool shouldContinue = (!isLastBehavior || loop) && (durationComplete || continueConditionsMet);

            if (shouldContinue)
            {
                owner.InvokeBehaviorExit(behaviorSequence[currentBehaviorIndex].behavior);

                sequenceState.currentBehaviorIndex++;
                currentBehaviorIndex = sequenceState.currentBehaviorIndex;

                if (currentBehaviorIndex < behaviorSequence.Count)
                {
                    sequenceState.behaviorStartTime = currentTime;

                    owner.InvokeBehaviorEnter(behaviorSequence[currentBehaviorIndex].behavior);
                }
                else if (loop)
                {
                    sequenceState.currentBehaviorIndex = 0;
                    sequenceState.behaviorStartTime = currentTime;

                    currentBehaviorIndex = sequenceState.currentBehaviorIndex;
                    behaviorStartTime = sequenceState.behaviorStartTime;

                        owner.InvokeBehaviorEnter(behaviorSequence[currentBehaviorIndex].behavior);
                }
                else
                    return;
            }

                    owner.InvokeBehaviorExecute(behaviorSequence[currentBehaviorIndex].behavior);
        }

        public override void Exit(EntityBehaviorController owner)
        {
            base.Exit(owner);

            var sequenceState = owner.GetActiveBehaviorSequenceState(this);
            if (sequenceState == null)
                return;

            if (sequenceState.currentBehaviorIndex >= 0 && sequenceState.currentBehaviorIndex < behaviorSequence.Count)
            {
                owner.InvokeBehaviorExit(behaviorSequence[sequenceState.currentBehaviorIndex].behavior);
            }

            owner.PopBehaviorSequenceState(this);
        }

        private bool CheckContinueConditions(EntityBehaviorController owner, int currentBehaviorIndex)
        {
            List<ConditionBehavior> continueConditions = behaviorSequence[currentBehaviorIndex].continueConditions;
            if (continueConditions == null || continueConditions.Count == 0)
                return false;

            foreach (ConditionBehavior conditionBehavior in continueConditions)
            {
                if (conditionBehavior is ConditionBehavior<EntityBehaviorController> entityBehaviorControllerCondition)
                {
                    if (entityBehaviorControllerCondition.If(owner))
                        return true;
                }
                else if (conditionBehavior is ParametersConditionBehavior parametersConditionBehavior)
                {
                    if (parametersConditionBehavior.If(owner.parameters))
                        return true;
                }
                else if (conditionBehavior is ConditionBehavior<GameObject> gameObjectCondition)
                {
                    if (gameObjectCondition.If(owner.gameObject))
                        return true;
                }
                else
                {
                    if (conditionBehavior.If())
                        return true;
                }
            }

            return false;
        }

        public bool IsSubBehaviorSequence(EntityBehaviorController behaviorController)
        {
            return behaviorController.GetActiveBehaviorSequenceState(this) != null;
        }
    }
}
