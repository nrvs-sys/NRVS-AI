using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NRVS.AI.EntityBehavior
{

	public abstract class EntityBehaviorScorer : ScriptableObject
	{
		[Header("Score Settings")]
		public float score;
		public float scoreMin = 0f;
		public float scoreMax = 100f;
		public abstract float GetScore(EntityBehaviorController behaviorController);
	}
}
