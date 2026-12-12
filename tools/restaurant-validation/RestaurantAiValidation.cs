using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEditor;

public class RestaurantAiValidation : MonoBehaviour
{
    public bool validateScene;
    private RestaurantGameManager manager;
    private bool failed;
    private float startedAt;
    private void Awake() { startedAt = Time.realtimeSinceStartup; }
    private void Update()
    {
        if (Time.realtimeSinceStartup - startedAt > 90f)
        {
            Debug.LogError("RESTAURANT_AI_VALIDATION timed out");
            EditorApplication.Exit(1);
        }
    }
    private void Check(bool result, string message)
    {
        if (!result) { failed = true; Debug.LogError("FAIL: " + message); }
        else Debug.Log("PASS: " + message);
    }
    private RestaurantStaffAIController Worker(string id, RestaurantStaffSpecialty role)
    {
        GameObject go = new GameObject(id);
        go.AddComponent<RestaurantCharacterActor>().moveSpeed = 12f;
        var ai = go.AddComponent<RestaurantStaffAIController>();
        ai.wanderRadius = 0f;
        ai.profile.specialty = role;
        ai.profile.actionDuration = 0.1f;
        ai.decisionInterval = 0.05f;
        ai.movementTimeout = 0.3f;
        return ai;
    }
    private RestaurantTaskSourceObject Source(string id, RestaurantInteractionActionType action, float priority = 50f)
    {
        GameObject go = new GameObject(id);
        go.SetActive(false);
        var source = go.AddComponent<RestaurantTaskSourceObject>();
        source.actionType = action;
        source.basePriority = priority;
        source.interactionDuration = 0.1f;
        source.interactionPoint = go.AddComponent<RestaurantInteractionPoint>();
        go.SetActive(true);
        return source;
    }
    private RestaurantTask TaskFor(RestaurantTaskSourceObject source)
    {
        return manager.TaskBoard.Tasks.Last(t => t.targetObjectId == source.objectId);
    }
    private IEnumerator ValidateTwoPlates(RestaurantKitchenObject kitchen, RestaurantCharacterActor courier)
    {
        var neighbor = RestaurantPrototypeFactory.CreateTable("NeighborValidation", Vector2.right);
        var table = RestaurantPrototypeFactory.CreateTable("TwoPlateValidation", Vector2.zero);
        table.kitchen = kitchen;
        var diner = new GameObject("TwoPlateDiner").AddComponent<RestaurantCustomerAgent>();
        diner.enabled = false;
        diner.preferredTable = table;
        diner.saladChance = diner.drinkChance = 0f;

        var counts = new bool[3];
        var dishes = new System.Collections.Generic.HashSet<RestaurantDishType>();
        var previousRandom = UnityEngine.Random.state;
        UnityEngine.Random.InitState(923);
        for (int i = 0; i < 40; i++)
        {
            var sample = RestaurantMenuCatalog.GenerateOrder("sample");
            counts[sample.dishes.Count] = true;
            foreach (var dish in sample.dishes) dishes.Add(dish.dishType);
            if (sample.dishes.Count == 2 && sample.dishes[0].dishType != sample.dishes[1].dishType)
                diner.order = sample;
        }
        UnityEngine.Random.state = previousRandom;
        Check(counts[1] && counts[2] && dishes.Count == 3, "seeded orders cover all three test dishes and both quantities");
        if (diner.order == null) yield break;

        table.SeatCustomer(diner);
        table.CompleteInteraction(courier);
        courier.transform.position = kitchen.SubmitPosition;
        var ticket = kitchen.Submit(table, courier);
        table.deliveryTicket = ticket;
        float deadline = Time.time + 5f;
        while (ticket.state != RestaurantKitchenOrderState.Ready && Time.time < deadline) yield return null;

        courier.transform.position = kitchen.PickupPosition;
        Check(kitchen.Pickup(ticket, courier, 1) && ticket.CarriedDish == diner.order.dishes[1],
              "pickup can select the second requested plate first");
        courier.transform.position = neighbor.interactionPoint.Position;
        Check(!kitchen.ServePlate(ticket, neighbor, courier) && ticket.RemainingDishCount == 2,
              "another table cannot consume this order's plate");
        courier.transform.position = table.interactionPoint.Position;
        var originalOrder = diner.order;
        diner.order = new RestaurantOrder();
        Check(!kitchen.ServePlate(ticket, table, courier) && ticket.RemainingDishCount == 2,
              "the same table cannot accept a plate from a previous order");
        diner.order = originalOrder;
        table.CompleteInteraction(courier);
        table.CompleteInteraction(courier);
        Check(ticket.RemainingDishCount == 1 && !diner.IsSatisfied && !diner.IsUpset &&
              table.tableState == RestaurantTableState.WaitingFood,
              "one correct plate and a repeated interaction leave a two-dish order waiting");

        courier.transform.position = kitchen.PickupPosition;
        kitchen.Pickup(ticket, courier);
        ticket.CarriedDish = diner.order.dishes[1];
        courier.transform.position = table.interactionPoint.Position;
        table.CompleteInteraction(courier);
        Check(diner.IsUpset && !diner.IsSatisfied && ticket.RemainingDishCount == 1,
              "wrong dish upsets the diner and does not fill the missing slot");

        courier.transform.position = kitchen.PickupPosition;
        kitchen.Pickup(ticket, courier);
        courier.transform.position = table.interactionPoint.Position;
        table.CompleteInteraction(courier);
        Check(diner.IsSatisfied && !diner.IsUpset && ticket.state == RestaurantKitchenOrderState.Delivered &&
              diner.BuildScore().penaltyScore == 2,
              "correct plates in reverse order satisfy the diner and retain the wrong-dish penalty");
        Destroy(neighbor.gameObject);
        Destroy(table.gameObject);
        Destroy(diner.gameObject);
        yield return null;
    }

    private IEnumerator ValidateActualScene()
    {
        manager = RestaurantGameManager.Instance;
        var diner = FindFirstObjectByType<RestaurantCustomerAgent>();
        var kitchen = FindFirstObjectByType<RestaurantKitchenObject>();
        var service = FindObjectsByType<RestaurantStaffAIController>(FindObjectsSortMode.None)
            .SingleOrDefault(staff => staff.profile.specialty == RestaurantStaffSpecialty.Service);
        Check(manager != null && diner != null && diner.counter != null && diner.preferredTable != null &&
              kitchen != null && service != null, "actual scene has linked customer, counter, kitchen and service");
        if (failed) yield break;

        var table = diner.preferredTable;
        service.profile.taskWeights.Add(new RestaurantStaffTaskWeight { taskType = RestaurantTaskType.PickupFood, weight = 0f });
        float deadline = Time.time + 35f;
        while (table.deliveryTicket == null && Time.time < deadline) yield return null;
        Check(manager.TaskBoard.Tasks.Any(task => task.taskType == RestaurantTaskType.TakeOrder &&
              task.status == RestaurantTaskStatus.Completed && task.reservedByActorId == "Staff_Counter"),
              "actual scene counter takes the order");
        var ticket = table.deliveryTicket;
        if (ticket == null)
        {
            Debug.Log("Scene diagnostic: customer " + diner.state + ", table " + table.tableState +
                      ", staff " + string.Join(", ", FindObjectsByType<RestaurantStaffAIController>(FindObjectsSortMode.None)
                          .Select(staff => staff.name + " " + staff.Activity + " " + staff.transform.position)) +
                      ", tasks " + string.Join(", ", manager.TaskBoard.Tasks.Select(task =>
                          task.targetObjectId + "/" + task.taskType + "/" + task.status)));
        }
        Check(ticket != null && ticket.table == table && ticket.order == diner.order &&
              service.profile.GetTaskWeight(RestaurantTaskType.SubmitOrder) == 0f,
              "actual scene kitchen receives the original order through the counter");
        if (failed) yield break;

        deadline = Time.time + 10f;
        while (ticket.state != RestaurantKitchenOrderState.Ready && Time.time < deadline) yield return null;
        Check(ticket.state == RestaurantKitchenOrderState.Ready && TaskFor(table).status == RestaurantTaskStatus.Open &&
              !table.interactionPoint.isOccupied, "actual scene releases the table and zero-weight service skips pickup");
        if (failed) yield break;

        const string busyActor = "SceneValidation";
        if (!table.interactionPoint.TryOccupy(busyActor))
        {
            Check(false, "actual scene can simulate a temporarily busy table");
            yield break;
        }

        var alternate = Source("SceneValidationClean", RestaurantInteractionActionType.CleanTable, 1f);
        alternate.transform.position = service.transform.position;
        service.profile.taskWeights.RemoveAll(weight => weight.taskType == RestaurantTaskType.PickupFood);
        deadline = Time.time + 5f;
        while (TaskFor(alternate).status != RestaurantTaskStatus.Completed && Time.time < deadline)
            yield return null;
        Check(TaskFor(alternate).status == RestaurantTaskStatus.Completed &&
              TaskFor(table).status == RestaurantTaskStatus.Open,
              "actual scene service chooses another duty while the delivery table is busy");
        table.interactionPoint.Release(busyActor);
        deadline = Time.time + 25f;
        while (!diner.wasServed && Time.time < deadline) yield return null;
        Debug.Log("Actual scene dish count: " + diner.order.dishes.Count);
        Check(diner.wasServed && diner.IsSatisfied && !diner.IsUpset &&
              ticket.state == RestaurantKitchenOrderState.Delivered && ticket.RemainingDishCount == 0 &&
              TaskFor(table).reservedByActorId == "Staff_Service",
              "actual scene eligible service collects and serves the original table");
    }

    private IEnumerator Start()
    {
        if (validateScene)
        {
            yield return ValidateActualScene();
            EditorApplication.Exit(failed ? 1 : 0);
            yield break;
        }

        Time.timeScale = 4f;
        manager = new GameObject("Manager").AddComponent<RestaurantGameManager>();
        manager.SetPhase(RestaurantGamePhase.Playing);
        var supply = Worker("Supply", RestaurantStaffSpecialty.Restock);
        supply.profile.taskWeights.Add(new RestaurantStaffTaskWeight { taskType = RestaurantTaskType.TakeOrder, weight = 100f });
        supply.profile.taskWeights.Add(new RestaurantStaffTaskWeight { taskType = RestaurantTaskType.RestockDrink, weight = 0f });
        supply.profile.taskWeights.Add(new RestaurantStaffTaskWeight { taskType = RestaurantTaskType.RestockSalad, weight = 4f });
        var excluded = Source("ZeroWeight", RestaurantInteractionActionType.RestockDrink, 1000f);
        var weighted = Source("Weighted", RestaurantInteractionActionType.RestockSalad, 40f);
        weighted.interactionDuration = 2f;
        var lower = Source("LowerScore", RestaurantInteractionActionType.RestockCutlery, 60f);
        yield return new WaitForSeconds(0.4f);
        Check(TaskFor(weighted).status == RestaurantTaskStatus.InProgress && TaskFor(lower).status == RestaurantTaskStatus.Open &&
              TaskFor(excluded).status == RestaurantTaskStatus.Open, "positive weights rank eligible jobs and zero excludes demand");
        weighted.gameObject.SetActive(false);
        lower.gameObject.SetActive(false);
        excluded.gameObject.SetActive(false);
        supply.profile.taskWeights.RemoveAll(w => w.taskType != RestaurantTaskType.TakeOrder);
        var blocked = Source("Blocked", RestaurantInteractionActionType.RestockDrink, 1000f);
        blocked.interactionPoint.TryOccupy("Other");
        var available = Source("Available", RestaurantInteractionActionType.RestockCutlery);
        var wrongRole = Source("WrongRole", RestaurantInteractionActionType.Order, 2000f);
        yield return new WaitForSeconds(0.7f);
        Check(TaskFor(available).status == RestaurantTaskStatus.Completed, "occupied best task does not starve available work");
        Check(TaskFor(wrongRole).status == RestaurantTaskStatus.Open, "staff respects role");
        blocked.interactionPoint.Release("Other");
        yield return new WaitForSeconds(0.5f);
        Check(TaskFor(blocked).status == RestaurantTaskStatus.Completed, "worker accepts next task");
        available.ReportTaskNeed();
        yield return new WaitForSeconds(0.5f);
        Check(TaskFor(available).status == RestaurantTaskStatus.Completed, "same object can create a new demand");

        var longTask = Source("Long", RestaurantInteractionActionType.RestockSalad);
        longTask.interactionDuration = 2f;
        yield return new WaitForSeconds(0.4f);
        supply.enabled = false;
        var interrupted = TaskFor(longTask);
        Check(interrupted.status == RestaurantTaskStatus.Open && !longTask.interactionPoint.isOccupied, "disable releases reservation");
        float progress = interrupted.progress01;
        yield return new WaitForSeconds(0.4f);
        Check(interrupted.progress01 == progress, "disabled worker stops execution coroutine");
        supply.enabled = true;
        yield return new WaitForSeconds(2.2f);
        Check(interrupted.status == RestaurantTaskStatus.Completed, "re-enabled worker resumes demand");

        var unreachable = Source("Unreachable", RestaurantInteractionActionType.RestockDrink, 1000f);
        unreachable.transform.position = new Vector3(100, 0, 0);
        supply.GetComponent<RestaurantCharacterActor>().moveSpeed = 0f;
        var nearby = Source("Nearby", RestaurantInteractionActionType.RestockCutlery);
        yield return new WaitForSeconds(1f);
        Check(TaskFor(nearby).status == RestaurantTaskStatus.Completed, "unreachable task times out and other work continues");
        unreachable.gameObject.SetActive(false);
        Check(TaskFor(unreachable).status == RestaurantTaskStatus.Cancelled, "disabled source cancels stale demand");
        supply.GetComponent<RestaurantCharacterActor>().moveSpeed = 12f;

        var depth = Source("Depth", RestaurantInteractionActionType.RestockDrink);
        depth.transform.position = new Vector3(0, 0, 9);
        yield return new WaitForSeconds(0.5f);
        Check(TaskFor(depth).status == RestaurantTaskStatus.Completed, "XY movement ignores visual Z depth");
        // Regression: completing the last counter customer must complete its task before dequeueing.
        var counter = RestaurantPrototypeFactory.CreateCounter("CounterRegression", Vector2.zero, null);
        var queuedObject = new GameObject("QueuedCustomer");
        queuedObject.SetActive(false);
        var queued = queuedObject.AddComponent<RestaurantCustomerAgent>();
        queued.enabled = false;
        counter.EnqueueCustomer(queued);
        var counterWorker = Worker("CounterRegressionWorker", RestaurantStaffSpecialty.Counter);
        float counterDeadline = Time.time + 5f;
        while (TaskFor(counter).status != RestaurantTaskStatus.Completed && Time.time < counterDeadline) yield return null;
        Debug.Log("Counter regression status: " + TaskFor(counter).status + ", worker: " + counterWorker.Activity);
        Check(TaskFor(counter).status == RestaurantTaskStatus.Completed, "last counter customer completes task and releases point");
        Destroy(counterWorker.gameObject);
        Destroy(counter.gameObject);
        Destroy(queuedObject);

        // A departing seated customer must not leave an unserviceable table/task behind.
        var timeoutTable = RestaurantPrototypeFactory.CreateTable("TimeoutTable", Vector2.zero);
        var timeoutObject = new GameObject("TimeoutCustomer");
        timeoutObject.SetActive(false);
        var timeoutCustomer = timeoutObject.AddComponent<RestaurantCustomerAgent>();
        timeoutCustomer.preferredTable = timeoutTable;
        timeoutCustomer.patienceDuration = 0.1f;
        timeoutCustomer.patienceDecayMultiplier = 1f;
        timeoutObject.transform.position = new Vector3(0f, -0.7f, 0f);
        timeoutObject.SetActive(true);
        yield return new WaitForSeconds(0.5f);
        Check(timeoutCustomer.IsUpset && timeoutTable.CanSeatCustomer() && TaskFor(timeoutTable).status == RestaurantTaskStatus.Cancelled,
            "patience timeout releases table and cancels old order");
        Destroy(timeoutObject);
        Destroy(timeoutTable.gameObject);

        var wanderer = Worker("Wanderer", RestaurantStaffSpecialty.Cleaning);
        wanderer.wanderRadius = 1f;
        Vector3 idleStart = wanderer.transform.position;
        bool moved = false;
        float roamEnd = Time.time + 2f;
        while (Time.time < roamEnd)
        {
            moved |= Vector3.Distance(wanderer.transform.position, idleStart) > 0.1f;
            yield return null;
        }
        Check(moved, "idle staff wander nearby");
        Check(Vector3.Distance(wanderer.transform.position, idleStart) <= 1.3f, "idle wandering remains bounded");
        var roamTask = Source("InterruptWander", RestaurantInteractionActionType.CleanTable);
        float roamDeadline = Time.time + 5f;
        while (TaskFor(roamTask).status != RestaurantTaskStatus.Completed && Time.time < roamDeadline) yield return null;
        Check(TaskFor(roamTask).status == RestaurantTaskStatus.Completed, "new work interrupts wandering");
        Destroy(wanderer.gameObject);

        var kitchen = new GameObject("KitchenValidation").AddComponent<RestaurantKitchenObject>();
        kitchen.transform.position = new Vector3(0f, 3f, 0f);
        kitchen.pickupPoint = new GameObject("PickupValidation").transform;
        kitchen.pickupPoint.position = new Vector3(3f, 3f, 0f);
        kitchen.cookSecondsPerDish = 0.3f;
        var deliveryTable = RestaurantPrototypeFactory.CreateTable("DeliveryValidation", Vector2.zero);
        deliveryTable.kitchen = kitchen;
        var diner = new GameObject("DinerValidation").AddComponent<RestaurantCustomerAgent>();
        diner.enabled = false;
        diner.saladChance = diner.drinkChance = 0f;
        diner.preferredTable = deliveryTable;
        var courier = new GameObject("CourierValidation").AddComponent<RestaurantCharacterActor>();
        diner.order = new RestaurantOrder();
        diner.order.dishes.Add(new RestaurantDishDefinition(RestaurantDishType.MainCourse, "Test Main", 15));
        deliveryTable.SeatCustomer(diner);
        deliveryTable.CompleteInteraction(courier);
        deliveryTable.CompleteInteraction(courier);
        Check(deliveryTable.tableState == RestaurantTableState.WaitingFood, "empty-handed table interaction cannot serve food");
        Check(kitchen.Submit(deliveryTable, courier) == null, "order cannot be submitted remotely");
        courier.transform.position = kitchen.SubmitPosition;
        var ticket = kitchen.Submit(deliveryTable, courier);
        deliveryTable.deliveryTicket = ticket;
        Check(ticket != null && kitchen.Submit(deliveryTable, courier) == ticket && kitchen.orders.Count == 1, "submission is bound to the current order and cannot duplicate");
        Check(!kitchen.Pickup(ticket, courier), "uncooked food cannot be picked up");
        yield return new WaitForSeconds(1f);
        Check(ticket.state == RestaurantKitchenOrderState.Ready, "kitchen cooks before releasing food");
        Check(!kitchen.Pickup(ticket, courier), "ready food cannot be picked up remotely");
        courier.transform.position = kitchen.PickupPosition;
        Check(kitchen.Pickup(ticket, courier), "food is acquired at pickup point");
        Check(!kitchen.CanServe(ticket, timeoutTable, courier), "food is restricted to its destination table");
        kitchen.Return(ticket, courier);
        Check(!courier.HasCarryItem && ticket.state == RestaurantKitchenOrderState.Queued, "interrupted delivery returns food without leaving a carrier");
        yield return new WaitForSeconds(0.3f);
        kitchen.Pickup(ticket, courier);
        deliveryTable.CompleteInteraction(courier);
        Check(deliveryTable.tableState == RestaurantTableState.WaitingFood, "carried food cannot be served remotely");
        courier.transform.position = deliveryTable.interactionPoint.Position;
        deliveryTable.CompleteInteraction(courier);
        Check(deliveryTable.tableState == RestaurantTableState.Eating && !courier.HasCarryItem && ticket.state == RestaurantKitchenOrderState.Delivered, "correct food is consumed on delivery at table");
        Check(diner.IsSatisfied && !diner.IsUpset, "one correct plate satisfies a one-dish order");
        yield return ValidateTwoPlates(kitchen, courier);
        kitchen.cookSecondsPerDish = 100f;
        var asyncTable = RestaurantPrototypeFactory.CreateTable("AsyncDelivery", new Vector2(-2f, 0f));
        asyncTable.kitchen = kitchen;
        var asyncDiner = new GameObject("AsyncDiner").AddComponent<RestaurantCustomerAgent>();
        asyncDiner.enabled = false;
        asyncDiner.saladChance = asyncDiner.drinkChance = 0f;
        asyncDiner.preferredTable = asyncTable;
        asyncTable.SeatCustomer(asyncDiner);
        asyncTable.CompleteInteraction(courier);
        var submitWorker = Worker("SubmitWorker", RestaurantStaffSpecialty.Counter);
        float submissionDeadline = Time.time + 5f;
        while (asyncTable.deliveryTicket == null && Time.time < submissionDeadline) yield return null;
        yield return new WaitForSeconds(0.3f);
        Check(asyncTable.deliveryTicket != null && TaskFor(asyncTable).status == RestaurantTaskStatus.Open &&
            !asyncTable.interactionPoint.isOccupied, "submission releases worker and reservation during cooking");
        var otherWork = Source("WhileCooking", RestaurantInteractionActionType.Order, 1f);
        float otherDeadline = Time.time + 4f;
        while (TaskFor(otherWork).status != RestaurantTaskStatus.Completed && Time.time < otherDeadline) yield return null;
        Check(TaskFor(otherWork).status == RestaurantTaskStatus.Completed && asyncTable.tableState == RestaurantTableState.WaitingFood,
            "worker completes other work while food cooks");
        submitWorker.enabled = false;
        var pickupWorker = Worker("PickupWorker", RestaurantStaffSpecialty.Service);
        kitchen.cookSecondsPerDish = 0.1f;
        float servingDeadline = Time.time + 8f;
        while (!asyncDiner.wasServed && Time.time < servingDeadline) yield return null;
        Check(asyncDiner.wasServed && TaskFor(asyncTable).reservedByActorId == "PickupWorker",
            "ready food is dispatched to a different available worker");
        Destroy(submitWorker.gameObject);
        Destroy(pickupWorker.gameObject);
        Destroy(asyncTable.gameObject);
        Destroy(asyncDiner.gameObject);

        var bar = new GameObject("SelfServiceValidation").AddComponent<RestaurantSelfServiceStationObject>();
        bar.useDuration = 0.1f;
        for (int choice = 0; choice < 4; choice++)
        {
            var choiceTable = RestaurantPrototypeFactory.CreateTable("ChoiceTable" + choice, Vector2.zero);
            var choiceDiner = new GameObject("ChoiceDiner" + choice).AddComponent<RestaurantCustomerAgent>();
            choiceDiner.enabled = false;
            choiceDiner.moveSpeed = 10f;
            choiceDiner.preferredTable = choiceTable;
            choiceDiner.selfServiceStation = bar;
            choiceDiner.saladChance = (choice & 1) != 0 ? 1f : 0f;
            choiceDiner.drinkChance = (choice & 2) != 0 ? 1f : 0f;
            choiceTable.SeatCustomer(choiceDiner);
            choiceTable.CompleteInteraction(courier);
            float choiceDeadline = Time.time + 3f;
            while (choiceDiner.state != RestaurantCustomerState.WaitingFood && Time.time < choiceDeadline) yield return null;
            Check(choiceDiner.SelectedSelfService == (RestaurantSelfServiceChoice)choice &&
                choiceDiner.CollectedSelfService == (RestaurantSelfServiceChoice)choice &&
                choiceDiner.state == RestaurantCustomerState.WaitingFood, "self service performs selection " + choice);
            Destroy(choiceTable.gameObject);
            Destroy(choiceDiner.gameObject);
            yield return null;
        }
        Destroy(bar.gameObject);

        var patientTable = RestaurantPrototypeFactory.CreateTable("PatientTable", Vector2.zero);
        var patient = new GameObject("Patient").AddComponent<RestaurantCustomerAgent>();
        patient.preferredTable = patientTable;
        patient.transform.position = new Vector3(0f, -0.7f, 0f);
        yield return new WaitForSeconds(0.3f);
        float patienceBefore = patient.Progress01;
        float patienceStart = Time.time;
        yield return new WaitForSeconds(2f);
        float expectedLoss = (Time.time - patienceStart) * 0.1f / patient.patienceDuration;
        Check(patient.state == RestaurantCustomerState.WaitingOrder &&
            Mathf.Abs((patienceBefore - patient.Progress01) - expectedLoss) < 0.003f,
            "default patience drains at ten percent of original rate");
        Destroy(patientTable.gameObject);
        Destroy(patient.gameObject);

        Destroy(deliveryTable.gameObject);
        Destroy(diner.gameObject);
        Destroy(courier.gameObject);
        Destroy(kitchen.pickupPoint.gameObject);
        Destroy(kitchen.gameObject);

        manager.StartSettlement();
        var afterSettlement = Source("AfterSettlement", RestaurantInteractionActionType.RestockDrink);
        yield return new WaitForSeconds(0.5f);
        Check(TaskFor(afterSettlement).status == RestaurantTaskStatus.Open, "settlement stops staff taking work");

        // Isolate the real factory/prototype loop and exercise repeated full customer cycles.
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go != gameObject) Destroy(go);
        yield return null;
        RestaurantPrototypeFactory.CreatePrototypeWorld();
        foreach (var player in FindObjectsByType<RestaurantPlayerController>(FindObjectsSortMode.None)) player.enabled = false;
        foreach (var hud in FindObjectsByType<RestaurantDebugTaskHud>(FindObjectsSortMode.None)) hud.enabled = false;
        yield return new WaitForSeconds(100f);
        manager = RestaurantGameManager.Instance;
        Check(manager.ScoreResult.totalCustomersServed >= 3, "prototype serves at least three customers across repeated cycles");
        Check(manager.TaskBoard.Tasks.Count(t => t.taskType == RestaurantTaskType.CleanTable && t.status == RestaurantTaskStatus.Completed) >= 3, "service staff repeatedly clean tables");
        Check(manager.TaskBoard.Tasks.Count(t => t.taskType == RestaurantTaskType.RestockDrink && t.status == RestaurantTaskStatus.Completed) >= 3, "supply staff repeatedly restock new demand");
        Check(manager.TaskBoard.Tasks.Where(t => t.status == RestaurantTaskStatus.Completed && t.taskType == RestaurantTaskType.TakeOrder).All(t => t.reservedByActorId == "Staff_Counter"), "counter staff owns ordering");
        var liveKitchen = FindFirstObjectByType<RestaurantKitchenObject>();
        Check(liveKitchen.orders.Count(o => o.state == RestaurantKitchenOrderState.Delivered) >= 3, "each customer cycle goes through kitchen and pickup" );
        Debug.Log("RESTAURANT_AI_VALIDATION " + (failed ? "FAILED" : "PASSED"));
        EditorApplication.Exit(failed ? 1 : 0);
    }
}
