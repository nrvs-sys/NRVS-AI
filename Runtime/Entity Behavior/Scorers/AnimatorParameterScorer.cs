using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Animator Parameter Scorer_ New", menuName = "Entity Behavior/Scorers/Animator Parameter Scorer")]
    public class AnimatorParameterScorer : EntityBehaviorScorer
    {
        public enum ParameterType
        {
            Bool,
            Int,
            Float,
        }

        [Header("Animator Parameter Settings")]
        public string parameterName;
        public ParameterType parameterType;
        public float floatValue;
        public int intValue;
        public bool boolValue;
        public MathComparisonType comparisonType;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            if (behaviorController.animator == null) return 0;

            Animator animator = behaviorController.animator;
            int paramID = Animator.StringToHash(parameterName);

            bool parameterMatches = false;

            switch (parameterType)
            {
                case ParameterType.Bool:
                    parameterMatches = animator.GetBool(paramID) == boolValue;
                    break;
                case ParameterType.Int:
                    parameterMatches = MathComparison.Compare(comparisonType, animator.GetInteger(paramID), intValue);
                    break;
                case ParameterType.Float:
                    parameterMatches = MathComparison.Compare(comparisonType, animator.GetFloat(paramID), floatValue);
                    break;
            }

            return parameterMatches ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
        }
    }
}
