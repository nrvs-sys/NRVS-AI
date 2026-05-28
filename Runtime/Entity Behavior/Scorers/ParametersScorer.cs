using NaughtyAttributes;
using System.Collections;
using System.Collections.Generic;
using UnityAtoms.BaseAtoms;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Parameter Scorer_ New", menuName = "Entity Behavior/Scorers/Parameter Scorer")]
    public class ParametersScorer : EntityBehaviorScorer
    {
        public enum ParameterType
        {
            Int,
            Float,
            Bool,
            String,
            Trigger
        }

        [Header("Parameters Settings")]
        public StringReference key;
        public ParameterType parameterType;

        [ShowIf(nameof(parameterType), ParameterType.Float)]
        public float floatValue;
        [ShowIf(nameof(parameterType), ParameterType.Int)]
        public int intValue;
        [ShowIf(nameof(parameterType), ParameterType.Bool)]
        public bool boolValue;
        [ShowIf(nameof(parameterType), ParameterType.String)]
        public string stringValue;

        bool isNumeric => parameterType == ParameterType.Int || parameterType == ParameterType.Float;

        [Space(10), ShowIf(nameof(isNumeric))]
        public MathComparisonType comparisonType;

        public override float GetScore(EntityBehaviorController behaviorController)
        {
            var parameters = behaviorController.parameters;

            if (parameters == null)
                return 0f;

            var querySuccess = false;

            switch (parameterType)
            {
                case ParameterType.Int:
                    if (parameters.TryGetInt(key, out int intParameter))
                        querySuccess = MathComparison.Compare(comparisonType, intParameter, intValue);
                    break;
                case ParameterType.Float:
                    if (parameters.TryGetFloat(key, out float floatParameter))
                        querySuccess = MathComparison.Compare(comparisonType, floatParameter, floatValue);
                    break;
                case ParameterType.Bool:
                    if (parameters.TryGetBool(key, out bool boolParameter))
                        querySuccess = boolParameter == boolValue;
                    break;
                case ParameterType.String:
                    if (parameters.TryGetString(key, out string stringParameter))
                        querySuccess = stringParameter == stringValue;
                    break;
                case ParameterType.Trigger:
                    if (parameters.HasTrigger(key))
                        querySuccess = parameters.HasTrigger(key);
                    break;
            }

            return querySuccess ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
        }
    }
}
