using System.Collections.Generic;
using UnityEngine;

public class RestaurantGameManager : MonoBehaviour
{
    public static RestaurantGameManager Instance { get; private set; }

    [Header("Systems")]
    public RestaurantTaskBoard taskBoard;

    [Header("Runtime Debug")]
    [SerializeField] private RestaurantGamePhase currentPhase = RestaurantGamePhase.Setup;
    [SerializeField] private RestaurantScoreResult scoreResult = new RestaurantScoreResult();

    private readonly RestaurantEventBus eventBus = new RestaurantEventBus();
    private readonly RestaurantStateSnapshot snapshot = new RestaurantStateSnapshot();

    public RestaurantGamePhase CurrentPhase { get { return currentPhase; } }
    public RestaurantTaskBoard TaskBoard { get { return taskBoard; } }
    public RestaurantEventBus EventBus { get { return eventBus; } }
    public RestaurantScoreResult ScoreResult { get { return scoreResult; } }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (taskBoard == null)
        {
            taskBoard = GetComponent<RestaurantTaskBoard>();
        }

        if (taskBoard == null)
        {
            taskBoard = gameObject.AddComponent<RestaurantTaskBoard>();
        }

        taskBoard.Initialize(eventBus);
        SetPhase(currentPhase);
    }

    public void SetPhase(RestaurantGamePhase phase)
    {
        currentPhase = phase;
        snapshot.phase = phase;

        eventBus.Publish(new RestaurantEventData
        {
            eventType = RestaurantEventType.GamePhaseChanged,
            sourceId = "RestaurantGameManager"
        });
    }

    public RestaurantTask ReportTaskNeed(
        RestaurantTaskType taskType,
        string targetObjectId,
        RestaurantInteractionPoint interactionPoint,
        float basePriority,
        float urgency)
    {
        if (taskType == RestaurantTaskType.None || string.IsNullOrEmpty(targetObjectId))
        {
            return null;
        }

        return taskBoard.CreateOrUpdateTask(
            taskType,
            targetObjectId,
            interactionPoint,
            basePriority,
            urgency);
    }

    public void CompleteTask(RestaurantTask task, string actorId)
    {
        taskBoard.CompleteTask(task, actorId);
    }

    public RestaurantCustomerScore RecordCustomerServed(RestaurantCustomerAgent customer)
    {
        if (customer == null)
        {
            return null;
        }

        RestaurantCustomerScore score = customer.BuildScore();
        scoreResult.customerScores.Add(score);
        scoreResult.totalCustomersServed++;
        scoreResult.baseScore += score.TotalScore;
        scoreResult.finalScore = Mathf.RoundToInt(scoreResult.baseScore * scoreResult.multiplier);
        eventBus.Publish(new RestaurantEventData
        {
            eventType = RestaurantEventType.ScoreUpdated,
            sourceId = "RestaurantGameManager"
        });
        return score;
    }

    public void RecordCustomerLeft()
    {
        scoreResult.totalCustomersLeft++;
        eventBus.Publish(new RestaurantEventData
        {
            eventType = RestaurantEventType.ScoreUpdated,
            sourceId = "RestaurantGameManager"
        });
    }

    public RestaurantScoreResult StartSettlement()
    {
        SetPhase(RestaurantGamePhase.Settlement);
        scoreResult.finalScore = Mathf.RoundToInt(scoreResult.baseScore * scoreResult.multiplier);
        eventBus.Publish(new RestaurantEventData
        {
            eventType = RestaurantEventType.SettlementStarted,
            sourceId = "RestaurantGameManager"
        });
        return scoreResult;
    }

    public RestaurantStateSnapshot BuildSnapshot()
    {
        snapshot.openTasks.Clear();
        snapshot.reservedTasks.Clear();
        snapshot.completedTasks.Clear();

        IReadOnlyList<RestaurantTask> tasks = taskBoard.Tasks;
        for (int i = 0; i < tasks.Count; i++)
        {
            RestaurantTask task = tasks[i];
            if (task.status == RestaurantTaskStatus.Open)
            {
                snapshot.openTasks.Add(task);
            }
            else if (task.status == RestaurantTaskStatus.Reserved ||
                     task.status == RestaurantTaskStatus.InProgress)
            {
                snapshot.reservedTasks.Add(task);
            }
            else if (task.status == RestaurantTaskStatus.Completed)
            {
                snapshot.completedTasks.Add(task);
            }
        }

        return snapshot;
    }
}
