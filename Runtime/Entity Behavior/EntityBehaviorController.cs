using FishNet.Object;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FishNet;
using Utility;
using FishNet.Component.Animating;




#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NRVS.AI.EntityBehavior
{
    public class EntityBehaviorController : MonoBehaviour
    {
        public struct EntityBehaviorEntry
        {
            public EntityBehavior behavior;
            public float startTime;

            public EntityBehaviorEntry(EntityBehavior behavior, float startTime)
            {
                this.behavior = behavior;
                this.startTime = startTime;
            }
        }

        #region Serialized Fields

        [Header("Settings")]
        public EntityBehaviorPriorities behaviorPriorities;

        #endregion

        #region Behavior Properties

        public EntityBehavior currentBehavior { get; private set; }
        public float currentBehaviorStartTime { get; private set; }

        public Buffer<EntityBehaviorEntry> behaviorHistory { get; private set; } = new(1000);

        private EntityBehaviorSequenceState defaultBehaviorSequenceState = new EntityBehaviorSequenceState();

        public List<EntityBehaviorSequenceState> behaviorSequenceStateStack { get; } = new List<EntityBehaviorSequenceState>();

        public EntityBehaviorSequenceState behaviorSequenceState => behaviorSequenceStateStack.Count > 0 ? behaviorSequenceStateStack[0] : defaultBehaviorSequenceState;

        public EntityBehaviorSequenceState subBehaviorSequenceState => behaviorSequenceStateStack.Count > 1 ? behaviorSequenceStateStack[behaviorSequenceStateStack.Count - 1] : defaultBehaviorSequenceState;

        public class EntityBehaviorSequenceState
        {
            public EntityBehaviorSequence behaviorSequence;
            public int currentBehaviorIndex = 0;
            public float behaviorStartTime = 0f;
        }

        #endregion

        #region Sequence State Methods

        public EntityBehaviorSequenceState PushBehaviorSequenceState(EntityBehaviorSequence behaviorSequence)
        {
            EntityBehaviorSequenceState sequenceState = new EntityBehaviorSequenceState
            {
                behaviorSequence = behaviorSequence,
                currentBehaviorIndex = 0,
                behaviorStartTime = Time.time,
            };

            behaviorSequenceStateStack.Add(sequenceState);

            return sequenceState;
        }

        public EntityBehaviorSequenceState GetActiveBehaviorSequenceState(EntityBehaviorSequence behaviorSequence)
        {
            for (int i = behaviorSequenceStateStack.Count - 1; i >= 0; i--)
            {
                if (behaviorSequenceStateStack[i].behaviorSequence == behaviorSequence)
                    return behaviorSequenceStateStack[i];
            }

            return null;
        }

        public void PopBehaviorSequenceState(EntityBehaviorSequence behaviorSequence)
        {
            if (behaviorSequenceStateStack.Count == 0)
                return;

            int topIndex = behaviorSequenceStateStack.Count - 1;
            if (behaviorSequenceStateStack[topIndex].behaviorSequence == behaviorSequence)
            {
                behaviorSequenceStateStack.RemoveAt(topIndex);
                return;
            }

            // Fallback if an unexpected exit order occurs.
            for (int i = behaviorSequenceStateStack.Count - 1; i >= 0; i--)
            {
                if (behaviorSequenceStateStack[i].behaviorSequence == behaviorSequence)
                {
                    behaviorSequenceStateStack.RemoveAt(i);
                    return;
                }
            }
        }

        public string GetBehaviorSequenceStackPath()
        {
            if (behaviorSequenceStateStack.Count == 0)
                return "[]";

            List<string> stackParts = new List<string>(behaviorSequenceStateStack.Count);
            for (int i = 0; i < behaviorSequenceStateStack.Count; i++)
            {
                EntityBehaviorSequenceState sequenceState = behaviorSequenceStateStack[i];
                string sequenceName = sequenceState.behaviorSequence != null ? sequenceState.behaviorSequence.name : "null";
                float elapsed = Time.time - sequenceState.behaviorStartTime;

                stackParts.Add($"{i}:{sequenceName}[{sequenceState.currentBehaviorIndex}]({elapsed:N1}s)");
            }

            return string.Join(" > ", stackParts);
        }

        [ContextMenu("Log Behavior Sequence Stack")]
        public void LogBehaviorSequenceStack()
        {
            Debug.Log($"[{name}] Behavior Sequence Stack (Depth {behaviorSequenceStateStack.Count}): {GetBehaviorSequenceStackPath()}", this);
        }

        #endregion

        #region Component Reference Properties

        public Entity entity { get; private set; }
        public new Rigidbody rigidbody { get; private set; }
        public Animator animator { get; private set; }
        public NetworkAnimator networkAnimator { get; private set; }
        public Parameters parameters { get; private set; }
        public Colliders colliders { get; private set; }

        #endregion

        public bool isInitialized { get; private set; }

        /// <summary>
        /// All colliders on this entity, including children. Set on Awake.
        /// </summary>
        public Collider[] selfColliders { get; private set; }

        public float startTime { get; private set; }
        public float timeSinceStart => Time.time - startTime;
        public Vector3 startPosition { get; private set; }
        /// <summary>
        /// A random value between 0 and 1, set on Awake for this entity
        /// </summary>
        public float randomValue { get; private set; }

        private readonly Dictionary<BehaviorStateKey, IBehaviorStateSlot> behaviorStates = new Dictionary<BehaviorStateKey, IBehaviorStateSlot>();
        private readonly Dictionary<EntityBehavior, Stack<int>> activeBehaviorInvocations = new Dictionary<EntityBehavior, Stack<int>>();
        private readonly List<BehaviorInvocationContext> behaviorInvocationContextStack = new List<BehaviorInvocationContext>();
        private int nextBehaviorInvocationId = 1;

        private readonly struct BehaviorStateKey : IEquatable<BehaviorStateKey>
        {
            public readonly EntityBehavior behavior;
            public readonly int invocationId;

            public BehaviorStateKey(EntityBehavior behavior, int invocationId)
            {
                this.behavior = behavior;
                this.invocationId = invocationId;
            }

            public bool Equals(BehaviorStateKey other)
            {
                return behavior == other.behavior && invocationId == other.invocationId;
            }

            public override bool Equals(object obj)
            {
                return obj is BehaviorStateKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((behavior != null ? behavior.GetHashCode() : 0) * 397) ^ invocationId;
                }
            }
        }

        private readonly struct BehaviorInvocationContext
        {
            public readonly EntityBehavior behavior;
            public readonly int invocationId;

            public BehaviorInvocationContext(EntityBehavior behavior, int invocationId)
            {
                this.behavior = behavior;
                this.invocationId = invocationId;
            }
        }

        private interface IBehaviorStateSlot { }

        private sealed class BehaviorStateSlot<TState> : IBehaviorStateSlot
        {
            public TState value;
        }

        /// <summary>
        /// Returns true if this entity is a networked object.
        /// </summary>
        private bool networkedObject;

        #region Unity Methods

        private void Awake()
        {
            entity = GetComponent<Entity>();
            rigidbody = GetComponent<Rigidbody>();
            animator = GetComponentInChildren<Animator>();
            networkAnimator = GetComponent<NetworkAnimator>();
            parameters = GetComponent<Parameters>();
            colliders = GetComponent<Colliders>();

            randomValue = UnityEngine.Random.value;

            networkedObject = GetComponentInParent<NetworkObject>() != null;

            selfColliders = GetComponentsInChildren<Collider>(true);

            entity?.onSpawn.AddListener(Entity_OnSpawned);
        }

        private void Start()
        {
            startTime = Time.time;

            startPosition = transform.position;

            // Ensure the component is initialized if the GameObject is not actually an Entity
            if (entity == null)
                Initialize();
        }

        private void FixedUpdate()
        {
            // Only tick the state machine on the server or for non-networked objects
            if (isInitialized)
            {
                TickState();
            }
        }

        private void OnDestroy()
        {
            entity?.onSpawn.RemoveListener(Entity_OnSpawned);
            isInitialized = false;
        }

        #endregion

        #region Behavior Methods

        protected virtual void Initialize()
        {
            if (isInitialized)
                return;

            isInitialized = true;

            // Set initial behavior
            TickState();
        }

        private void TickState()
        {
            var networkManager = InstanceFinder.NetworkManager;

            // The state should updated if:
            //      - There is no network manager found
            //      - Or this is a networked object, and the server has started
            //      - Or this is not a networked object
            if (networkManager == null || networkManager.IsServerStarted || !networkedObject)
            {
                EvaluatePriorities();

                if (currentBehavior != null)
                    InvokeBehaviorExecute(currentBehavior);
            }
        }

        private void EvaluatePriorities()
        {
            EntityBehavior priorityBehavior = behaviorPriorities.GetPriorityBehavior(this);

            if (currentBehavior != priorityBehavior)
                ChangeBehavior(priorityBehavior);
        }

        private void ChangeBehavior(EntityBehavior entityBehavior)
        {
            behaviorSequenceStateStack.Clear();

            if (currentBehavior != null)
                InvokeBehaviorExit(currentBehavior);

            currentBehavior = entityBehavior;
            currentBehaviorStartTime = Time.time;

            if (currentBehavior != null)
                InvokeBehaviorEnter(currentBehavior);

            behaviorHistory.Add(new(currentBehavior, currentBehaviorStartTime));
        }

        private int BeginBehaviorInvocation(EntityBehavior behavior)
        {
            if (behavior == null)
                throw new ArgumentNullException(nameof(behavior));

            if (!activeBehaviorInvocations.TryGetValue(behavior, out Stack<int> invocationStack))
            {
                invocationStack = new Stack<int>();
                activeBehaviorInvocations.Add(behavior, invocationStack);
            }

            int invocationId = nextBehaviorInvocationId++;
            if (nextBehaviorInvocationId == int.MaxValue)
                nextBehaviorInvocationId = 1;

            invocationStack.Push(invocationId);
            return invocationId;
        }

        private bool TryGetActiveBehaviorInvocation(EntityBehavior behavior, out int invocationId)
        {
            if (behavior != null && activeBehaviorInvocations.TryGetValue(behavior, out Stack<int> invocationStack) && invocationStack.Count > 0)
            {
                invocationId = invocationStack.Peek();
                return true;
            }

            invocationId = 0;
            return false;
        }

        private void EndBehaviorInvocation(EntityBehavior behavior, int invocationId)
        {
            if (behavior == null)
                return;

            if (!activeBehaviorInvocations.TryGetValue(behavior, out Stack<int> invocationStack) || invocationStack.Count == 0)
                return;

            if (invocationStack.Peek() != invocationId)
                throw new InvalidOperationException($"Behavior invocation exit order mismatch for '{behavior.name}'.");

            invocationStack.Pop();
            if (invocationStack.Count == 0)
                activeBehaviorInvocations.Remove(behavior);
        }

        private void PushBehaviorInvocationContext(EntityBehavior behavior, int invocationId)
        {
            behaviorInvocationContextStack.Add(new BehaviorInvocationContext(behavior, invocationId));
        }

        private void PopBehaviorInvocationContext(EntityBehavior behavior, int invocationId)
        {
            int topIndex = behaviorInvocationContextStack.Count - 1;
            if (topIndex < 0)
                return;

            BehaviorInvocationContext topContext = behaviorInvocationContextStack[topIndex];
            if (topContext.behavior != behavior || topContext.invocationId != invocationId)
                throw new InvalidOperationException($"Behavior invocation context mismatch for '{behavior?.name ?? "null"}'.");

            behaviorInvocationContextStack.RemoveAt(topIndex);
        }

        private bool TryResolveBehaviorInvocationId(EntityBehavior behavior, out int invocationId)
        {
            for (int i = behaviorInvocationContextStack.Count - 1; i >= 0; i--)
            {
                BehaviorInvocationContext context = behaviorInvocationContextStack[i];
                if (context.behavior == behavior)
                {
                    invocationId = context.invocationId;
                    return true;
                }
            }

            return TryGetActiveBehaviorInvocation(behavior, out invocationId);
        }

        private BehaviorStateKey GetBehaviorStateKey(EntityBehavior behavior)
        {
            if (behavior == null)
                throw new ArgumentNullException(nameof(behavior));

            if (!TryResolveBehaviorInvocationId(behavior, out int invocationId))
                throw new InvalidOperationException($"No active invocation found for behavior '{behavior.name}'.");

            return new BehaviorStateKey(behavior, invocationId);
        }

        public void InvokeBehaviorEnter(EntityBehavior behavior)
        {
            if (behavior == null)
                return;

            int invocationId = BeginBehaviorInvocation(behavior);
            PushBehaviorInvocationContext(behavior, invocationId);
            try
            {
                behavior.Enter(this);
            }
            catch
            {
                PopBehaviorInvocationContext(behavior, invocationId);
                EndBehaviorInvocation(behavior, invocationId);
                throw;
            }

            PopBehaviorInvocationContext(behavior, invocationId);
        }

        public void InvokeBehaviorExecute(EntityBehavior behavior)
        {
            if (behavior == null)
                return;

            if (!TryResolveBehaviorInvocationId(behavior, out int invocationId))
                throw new InvalidOperationException($"Cannot execute behavior '{behavior.name}' without an active invocation.");

            PushBehaviorInvocationContext(behavior, invocationId);
            try
            {
                behavior.Execute(this);
            }
            finally
            {
                PopBehaviorInvocationContext(behavior, invocationId);
            }
        }

        public void InvokeBehaviorExit(EntityBehavior behavior)
        {
            if (behavior == null)
                return;

            if (!TryGetActiveBehaviorInvocation(behavior, out int invocationId))
                throw new InvalidOperationException($"Cannot exit behavior '{behavior.name}' without an active invocation.");

            PushBehaviorInvocationContext(behavior, invocationId);
            try
            {
                behavior.Exit(this);
            }
            finally
            {
                PopBehaviorInvocationContext(behavior, invocationId);
                EndBehaviorInvocation(behavior, invocationId);
            }
        }

        public void SetBehaviorState<TState>(EntityBehavior behavior, TState state)
        {
            BehaviorStateKey behaviorStateKey = GetBehaviorStateKey(behavior);

            if (behaviorStates.TryGetValue(behaviorStateKey, out IBehaviorStateSlot stateSlot))
            {
                if (stateSlot is BehaviorStateSlot<TState> typedStateSlot)
                {
                    typedStateSlot.value = state;
                    return;
                }

                throw new InvalidOperationException($"Behavior '{behavior.name}' already has runtime state of a different type.");
            }

            behaviorStates.Add(behaviorStateKey, new BehaviorStateSlot<TState> { value = state });
        }

        public bool TryGetBehaviorState<TState>(EntityBehavior behavior, out TState state)
        {
            if (behavior == null)
                throw new ArgumentNullException(nameof(behavior));

            if (!TryResolveBehaviorInvocationId(behavior, out int invocationId))
            {
                state = default;
                return false;
            }

            BehaviorStateKey behaviorStateKey = new BehaviorStateKey(behavior, invocationId);

            if (behaviorStates.TryGetValue(behaviorStateKey, out IBehaviorStateSlot stateSlot))
            {
                if (stateSlot is BehaviorStateSlot<TState> typedStateSlot)
                {
                    state = typedStateSlot.value;
                    return true;
                }

                throw new InvalidOperationException($"Behavior '{behavior.name}' runtime state type mismatch.");
            }

            state = default;
            return false;
        }

        public TState GetBehaviorState<TState>(EntityBehavior behavior)
        {
            if (TryGetBehaviorState(behavior, out TState state))
                return state;

            throw new KeyNotFoundException($"No runtime state is registered for behavior '{behavior?.name ?? "null"}'.");
        }

        public void RemoveBehaviorState(EntityBehavior behavior)
        {
            if (behavior == null)
                return;

            if (!TryResolveBehaviorInvocationId(behavior, out int invocationId))
                return;

            behaviorStates.Remove(new BehaviorStateKey(behavior, invocationId));
        }

        public void ClearBehaviorStates()
        {
            behaviorStates.Clear();
        }

        #endregion

        private void Entity_OnSpawned(Entity entity)
        {
            Initialize();
        }

        #region Draw Gizmos Methods

        private void OnDrawGizmosSelected()
        {
#if UNITY_EDITOR
        Color backgroundColor = new Color(0, 0, 0, 0.5f);
        Color textColor = Color.white;
        Color borderColor = Color.grey;
        int fontSize = 12;
        float lineHeight = 15f;
        Vector2 padding = new Vector2(4, 4);
        float subtitleSpacing = 10f;

        string titleText = "Entity Behavior Controller";
        string subtitleText = transform.name;

        // Added new debug line to show sub behavior sequence state.
        string[] debugLines = new string[]
        {
            $"Behavior: {(currentBehavior != null ? currentBehavior : "null")}, ({(Time.time - currentBehaviorStartTime).ToString("N1")})",
            $"Sequence: {behaviorSequenceState.currentBehaviorIndex}, {(Time.time - behaviorSequenceState.behaviorStartTime).ToString("N1")}",
            $"Sub Sequence: {subBehaviorSequenceState.currentBehaviorIndex}, {(Time.time - subBehaviorSequenceState.behaviorStartTime).ToString("N1")}",
            $"Sequence Depth: {behaviorSequenceStateStack.Count}",
            $"Stack Path: {GetBehaviorSequenceStackPath()}",
        };

        var regularStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            normal = { textColor = textColor }
        };

        var boldStyle = new GUIStyle(regularStyle)
        {
            fontSize = fontSize,
            normal = { textColor = textColor },
            fontStyle = FontStyle.Bold
        };

        var italicStyle = new GUIStyle(regularStyle)
        {
            fontSize = fontSize,
            normal = { textColor = textColor },
            fontStyle = FontStyle.Italic
        };

        Handles.BeginGUI();

        // First calculate the max width of the title and debug lines
        Vector2 titleSize = boldStyle.CalcSize(new GUIContent(titleText));
        Vector2 subtitleSize = italicStyle.CalcSize(new GUIContent(subtitleText));

        float maxWidth = Mathf.Max(titleSize.x + padding.x * 2, subtitleSize.x + padding.x * 2);
        for (int i = 0; i < debugLines.Length; i++)
        {
            string[] lineParts = debugLines[i].Split(new[] { ": " }, StringSplitOptions.None);
            GUIContent labelContent = new GUIContent($"{lineParts[0]}: ");
            GUIContent infoContent = new GUIContent(lineParts[1]);
            Vector2 labelSize = boldStyle.CalcSize(labelContent);
            Vector2 infoSize = italicStyle.CalcSize(infoContent);
            maxWidth = Mathf.Max(maxWidth, labelSize.x + infoSize.x + padding.x * 2);
        }

        // Set background size
        Vector2 screenPosition = new Vector2(Screen.width * 0.5f - maxWidth / 2f, 50);
        Rect backgroundRect = new Rect(
            screenPosition.x - padding.x,
            screenPosition.y - padding.y,
            padding.x * 2,
            lineHeight * (debugLines.Length + 2) + padding.y * 2 + subtitleSpacing); // Adjust height according to new debugLines count

        backgroundRect.width = maxWidth;

        // Draw the background and border
        EditorGUI.DrawRect(backgroundRect, backgroundColor);
        EditorGUI.DrawRect(new Rect(backgroundRect.x, backgroundRect.y, backgroundRect.width, 1), borderColor);
        EditorGUI.DrawRect(new Rect(backgroundRect.x, backgroundRect.yMax - 1, backgroundRect.width, 1), borderColor);

        // Draw title
        GUI.Label(new Rect(screenPosition.x, screenPosition.y, titleSize.x, lineHeight), titleText, boldStyle);
        GUI.Label(new Rect(screenPosition.x, screenPosition.y + lineHeight, subtitleSize.x, lineHeight), subtitleText, italicStyle);

        // Draw debug lines
        for (int i = 0; i < debugLines.Length; i++)
        {
            string[] lineParts = debugLines[i].Split(new[] { ": " }, StringSplitOptions.None);
            GUIContent labelContent = new GUIContent($"{lineParts[0]}: ");
            GUIContent infoContent = new GUIContent(lineParts[1]);
            Vector2 labelSize = boldStyle.CalcSize(labelContent);
            Vector2 infoSize = italicStyle.CalcSize(infoContent);

            Vector2 linePosition = new Vector2(screenPosition.x, screenPosition.y + lineHeight * (i + 2) + subtitleSpacing);

            // Draw label
            boldStyle.normal.textColor = textColor;
            GUI.Label(new Rect(linePosition, labelSize), labelContent, regularStyle);

            // Draw info
            italicStyle.normal.textColor = textColor;
            GUI.Label(new Rect(linePosition.x + labelSize.x, linePosition.y, infoSize.x, lineHeight), infoContent, italicStyle);
        }

        Handles.EndGUI();
#endif
        }

        #endregion
    }
}
