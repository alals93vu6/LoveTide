using System.Collections.Generic;
using UnityEngine;

public class RestaurantDebugTaskHud : MonoBehaviour
{
    public bool showHud = true;
    public KeyCode toggleKey = KeyCode.F1;
    public KeyCode settlementKey = KeyCode.F2;
    public Vector2 position = new Vector2(12f, 12f);
    public Vector2 size = new Vector2(420f, 360f);

    private Vector2 scroll;

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            showHud = !showHud;
        }

        if (Input.GetKeyDown(settlementKey) && RestaurantGameManager.Instance != null)
        {
            RestaurantGameManager.Instance.StartSettlement();
        }
    }

    private void OnGUI()
    {
        if (!showHud)
        {
            return;
        }

        RestaurantGameManager manager = RestaurantGameManager.Instance;
        GUILayout.BeginArea(new Rect(position.x, position.y, size.x, size.y), GUI.skin.box);

        GUILayout.Label("Restaurant Debug HUD");

        if (manager == null || manager.TaskBoard == null)
        {
            GUILayout.Label("RestaurantGameManager not found.");
            GUILayout.EndArea();
            return;
        }

        GUILayout.Label("Phase: " + manager.CurrentPhase);
        RestaurantScoreResult score = manager.ScoreResult;
        GUILayout.Label(string.Format(
            "Score: {0} final | served={1} left={2}",
            score.finalScore,
            score.totalCustomersServed,
            score.totalCustomersLeft));
        foreach (RestaurantStaffAIController staff in FindObjectsByType<RestaurantStaffAIController>(FindObjectsSortMode.None))
            GUILayout.Label(staff.name + ": " + staff.Activity);
        GUILayout.Label("Tasks:");

        scroll = GUILayout.BeginScrollView(scroll);
        IReadOnlyList<RestaurantTask> tasks = manager.TaskBoard.Tasks;
        for (int i = 0; i < tasks.Count; i++)
        {
            RestaurantTask task = tasks[i];
            string reservedBy = string.IsNullOrEmpty(task.reservedByActorId)
                ? "-"
                : task.reservedByActorId;

            GUILayout.Label(string.Format(
                "{0}. {1} | {2} | target={3} | score={4:0.0} | by={5} | {6:0}%",
                i + 1,
                task.taskType,
                task.status,
                task.targetObjectId,
                task.PriorityScore,
                reservedBy,
                task.progress01 * 100f));
        }
        GUILayout.EndScrollView();

        GUILayout.Label("F1: Toggle HUD | F2: Settlement");
        GUILayout.EndArea();
    }
}
