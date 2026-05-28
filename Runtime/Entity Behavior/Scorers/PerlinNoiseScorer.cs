using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{
    [CreateAssetMenu(fileName = "Perlin Noise Scorer_ New", menuName = "Entity Behavior/Scorers/Perlin Noise")]
    public class PerlinNoiseScorer : EntityBehaviorScorer
    {
        [Header("Noise Settings")]
        public float stepSpeed = 1f;
        [Range(0f, 1f)]
        public float noiseThreshold = 0.5f;
        public float offset = 0f;


        public override float GetScore(EntityBehaviorController behaviorController)
        {
            bool isNoiseOverThreshold = GetPerlinNoiseBool(behaviorController.randomValue);

            return isNoiseOverThreshold ? Mathf.Clamp(score, scoreMin, scoreMax) : 0;
        }

        private bool GetPerlinNoiseBool(float offset)
        {
            float value = Mathf.PerlinNoise(Time.time * stepSpeed, this.offset + offset);

            value = value >= noiseThreshold ? 1 : 0;

            var perlinNoiseBool = ((int)value).ToBool();

            return perlinNoiseBool;
        }
    }
}
