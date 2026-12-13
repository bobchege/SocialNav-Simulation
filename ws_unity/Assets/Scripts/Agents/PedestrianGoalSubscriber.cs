using UnityEngine;
using UnityEngine.AI;
using Unity.Robotics.ROSTCPConnector;
using Unity.Robotics.ROSTCPConnector.ROSGeometry;
using RosMessageTypes.Geometry;
using RosMessageTypes.Std;

public class PedestrianGoalSubscriber : MonoBehaviour
{
    [Header("ROS Settings")]
    [Tooltip("Leave empty to auto-use /pedestrian/id_<pedestrianId>/Ped, e.g. /pedestrian/id_0/Ped.")]
    public string goalTopic = "";

    [Tooltip("If true, also subscribes to <goalTopic>/speed (Float32 in m/s) when goalTopic is auto-generated or set.")]
    public bool enableSpeedTopic = true;

    [Tooltip("Optional explicit speed topic. Leave empty to use <resolvedGoalTopic>/speed.")]
    public string speedTopic = "";

    [Header("Target Agent")]
    public PedestrianAgent pedestrian;

    [Header("Goal Mode")]
    [Tooltip("If true, incoming ROS coordinates are offsets relative to Ped's current position.")]
    public bool relativeToCurrentPosition = true;

    [Header("Speed Override")]
    [Tooltip("If > 0, enforces this speed (m/s) on the NavMeshAgent.")]
    public float overrideSpeed = -1f;

    private ROSConnection ros;
    private NavMeshAgent navAgent;
    private readonly object queueLock = new object();
    private Vector3? pendingRosOffsetOrPoint;
    private float? pendingSpeed;
    private string resolvedGoalTopic;
    private string resolvedSpeedTopic;

    void Awake()
    {
        if (pedestrian == null)
        {
            pedestrian = GetComponent<PedestrianAgent>();
        }

        navAgent = GetComponent<NavMeshAgent>();

        if (pedestrian != null)
        {
            pedestrian.hasExternalTarget = true;
            if (navAgent == null)
            {
                navAgent = pedestrian.GetComponent<NavMeshAgent>();
            }
        }

        if (!string.IsNullOrWhiteSpace(goalTopic))
        {
            resolvedGoalTopic = goalTopic.Trim();
        }
        else if (pedestrian != null)
        {
            resolvedGoalTopic = $"/pedestrian/id_{pedestrian.pedestrianId}/Ped";
        }
        else
        {
            resolvedGoalTopic = "/pedestrian/id_0/Ped";
        }

        resolvedSpeedTopic = !string.IsNullOrWhiteSpace(speedTopic)
            ? speedTopic.Trim()
            : $"{resolvedGoalTopic}/speed";
    }

    void Start()
    {
        if (pedestrian != null)
        {
            pedestrian.hasExternalTarget = true;
        }

        ros = ROSConnection.GetOrCreateInstance();
        ros.Subscribe<PointMsg>(resolvedGoalTopic, OnGoalReceived);

        if (enableSpeedTopic)
        {
            ros.Subscribe<Float32Msg>(resolvedSpeedTopic, OnSpeedReceived);
        }
    }

    void OnGoalReceived(PointMsg msg)
    {
        Vector3 unityVec = msg.From<FLU>();

        lock (queueLock)
        {
            pendingRosOffsetOrPoint = unityVec;
        }
    }

    void OnSpeedReceived(Float32Msg msg)
    {
        lock (queueLock)
        {
            pendingSpeed = Mathf.Max(0f, msg.data);
        }
    }

    void Update()
    {
        Vector3? incomingGoal = null;
        float? incomingSpeed = null;

        lock (queueLock)
        {
            if (pendingRosOffsetOrPoint.HasValue)
            {
                incomingGoal = pendingRosOffsetOrPoint.Value;
                pendingRosOffsetOrPoint = null;
            }

            if (pendingSpeed.HasValue)
            {
                incomingSpeed = pendingSpeed.Value;
                pendingSpeed = null;
            }
        }

        if (incomingSpeed.HasValue)
        {
            overrideSpeed = incomingSpeed.Value;
        }

        if (incomingGoal.HasValue && pedestrian != null)
        {
            Vector3 finalTarget = relativeToCurrentPosition
                ? pedestrian.transform.position + incomingGoal.Value
                : incomingGoal.Value;

            bool accepted = pedestrian.SetTargetPosition(finalTarget);
            if (!accepted)
            {
                Debug.LogWarning($"[{pedestrian.name} GoalSubscriber:{resolvedGoalTopic}] Target {finalTarget} was outside NavMesh sample range.");
            }
            else
            {
                Debug.Log($"[{pedestrian.name} GoalSubscriber:{resolvedGoalTopic}] Set target {finalTarget} (from ROS {incomingGoal.Value}).");
            }
        }

        if (overrideSpeed >= 0f && navAgent != null && navAgent.enabled)
        {
            navAgent.speed = overrideSpeed;
        }
    }
}
