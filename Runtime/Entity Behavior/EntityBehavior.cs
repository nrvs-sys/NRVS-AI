using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Entity Behavior_ New", menuName = "Entity Behavior/Entity Behavior")]
    public class EntityBehavior : ScriptableObject, IState<EntityBehaviorController>
    {
        [Header("State Events")]
        public BehaviorStateEvent onEnter;
        public BehaviorStateEvent onExecute;
        public BehaviorStateEvent onExit;

        [Serializable]
        public class BehaviorStateEvent : UnityEvent<EntityBehaviorController> { }


        public virtual void Enter(EntityBehaviorController owner) => onEnter?.Invoke(owner);
        public virtual void Execute(EntityBehaviorController owner) => onExecute?.Invoke(owner);
        public virtual void Exit(EntityBehaviorController owner) => onExit?.Invoke(owner);
    }

    public abstract class EntityBehavior<TState> : EntityBehavior
    {
        [Header("Runtime State")]
        public TState initialState;

        public override void Enter(EntityBehaviorController owner)
        {
            base.Enter(owner);
            owner.SetBehaviorState(this, initialState);
        }

        public override void Exit(EntityBehaviorController owner)
        {
            base.Exit(owner);
            owner.RemoveBehaviorState(this);
        }

        protected TState GetState(EntityBehaviorController owner)
        {
            return owner.GetBehaviorState<TState>(this);
        }

        protected bool TryGetState(EntityBehaviorController owner, out TState state)
        {
            return owner.TryGetBehaviorState(this, out state);
        }

        protected void SetState(EntityBehaviorController owner, TState state)
        {
            owner.SetBehaviorState(this, state);
        }
    }
}
