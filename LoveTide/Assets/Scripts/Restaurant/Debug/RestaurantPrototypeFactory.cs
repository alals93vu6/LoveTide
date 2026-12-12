using UnityEngine;

public static class RestaurantPrototypeFactory
{
    public static void CreatePrototypeWorld()
    {
        if (Camera.main == null)
        {
            CreateCamera();
        }

        if (RestaurantGameManager.Instance == null)
        {
            CreateRestaurantManager();
        }

        CreateKitchen();
        CreatePlayer(new Vector2(0f, -2f));
        CreateStaff("Staff_Service", new Vector2(-3f, 1.5f), RestaurantStaffSpecialty.Service);
        CreateStaff("Staff_Restock", new Vector2(3f, 1.5f), RestaurantStaffSpecialty.Restock);

        RestaurantEntranceExitObject entranceExit = CreateEntranceExit("Restaurant_EntranceExit", new Vector2(0f, -4.2f));
        RestaurantTableObject table = CreateTable("DiningTable_StateFlow", new Vector2(0f, -0.3f));
        RestaurantSelfServiceStationObject selfService =
            CreateSelfServiceStation("SelfServiceBar_StateFlow", new Vector2(2.2f, 0.9f));
        RestaurantCounterObject counter = CreateCounter("Counter_StateFlow", new Vector2(0f, 2.7f), table);
        CreateCustomer("Customer_01", entranceExit.GetUsePosition(), counter, table, selfService, entranceExit);

        CreateTaskSource(
            "DirtyTable_Task",
            new Vector2(-3f, -0.5f),
            RestaurantInteractionActionType.CleanTable,
            65f,
            20f,
            RestaurantInteractableState.Dirty,
            Color.red);

        CreateTaskSource(
            "RestockDrink_Task",
            new Vector2(3f, -0.5f),
            RestaurantInteractionActionType.RestockDrink,
            55f,
            10f,
            RestaurantInteractableState.Empty,
            Color.cyan);
    }

    public static RestaurantKitchenObject CreateKitchen()
    {
        var existing = Object.FindFirstObjectByType<RestaurantKitchenObject>();
        if (existing != null) return existing;
        var backend = CreateMarker("Kitchen_Submit", new Vector2(-1.5f, 3.3f), Color.yellow, new Vector2(1.2f, 0.6f));
        var kitchen = backend.AddComponent<RestaurantKitchenObject>();
        kitchen.submitPoint = backend.transform;
        var pickup = CreateMarker("Kitchen_Pickup", new Vector2(1.5f, 3.3f), Color.cyan, new Vector2(1.2f, 0.6f));
        kitchen.pickupPoint = pickup.transform;
        CreateLabel(backend.transform, "後臺：送單 / 製作", new Vector2(0f, 0.8f), true);
        CreateLabel(pickup.transform, "取餐口：完成後取餐", new Vector2(0f, 0.8f));
        return kitchen;
    }
    public static GameObject CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.backgroundColor = new Color(0.08f, 0.09f, 0.1f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        return cameraObject;
    }

    public static GameObject CreateRestaurantManager()
    {
        GameObject managerObject = new GameObject("RestaurantGameManager");
        managerObject.AddComponent<RestaurantTaskBoard>();
        managerObject.AddComponent<RestaurantGameManager>();
        managerObject.AddComponent<RestaurantPrototypeLoop>();
        managerObject.AddComponent<RestaurantDebugTaskHud>();
        return managerObject;
    }

    public static GameObject CreatePlayer(Vector2 position)
    {
        GameObject player = CreateMarker("Player", position, Color.green, new Vector2(0.6f, 0.6f));
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        CircleCollider2D trigger = player.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;

        RestaurantCharacterActor actor = player.AddComponent<RestaurantCharacterActor>();
        actor.actorId = "Player";
        actor.moveSpeed = 5f;

        player.AddComponent<RestaurantInteractionDetector>();
        player.AddComponent<RestaurantPlayerController>();
        CreateLabel(player.transform, "玩家\nE 互動 / 完成", new Vector2(0f, 0.75f));
        return player;
    }

    public static GameObject CreateStaff(string name, Vector2 position, RestaurantStaffSpecialty specialty)
    {
        GameObject staff = CreateMarker(name, position, new Color(0.75f, 0.55f, 1f), new Vector2(0.5f, 0.5f));
        RestaurantCharacterActor actor = staff.AddComponent<RestaurantCharacterActor>();
        actor.actorId = name;
        actor.moveSpeed = 3.5f;

        RestaurantStaffAIController ai = staff.AddComponent<RestaurantStaffAIController>();
        ai.profile.displayName = name;
        ai.profile.specialty = specialty;
        ai.profile.actionDuration = 1.2f;
        ai.decisionInterval = 0.35f;

        CreateLabel(staff.transform, GetObjectLabel(name) + "\n專長：" + GetSpecialtyLabel(specialty), new Vector2(0f, 0.65f));
        return staff;
    }

    public static RestaurantCounterObject CreateCounter(string name, Vector2 position, RestaurantTableObject defaultTable)
    {
        GameObject counterObject = CreateMarker(name, position, new Color(0.35f, 0.65f, 1f), new Vector2(1.1f, 0.6f));

        BoxCollider2D collider = counterObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.4f, 1f);

        RestaurantCounterObject counter = counterObject.AddComponent<RestaurantCounterObject>();
        counter.objectId = name;
        counter.displayName = name;
        counter.defaultTable = defaultTable;
        counter.createsTaskOnEnable = false;

        GameObject pointObject = new GameObject("InteractionPoint");
        pointObject.transform.SetParent(counterObject.transform);
        pointObject.transform.localPosition = Vector3.zero;
        RestaurantInteractionPoint point = pointObject.AddComponent<RestaurantInteractionPoint>();
        point.pointId = name + "_Point";
        point.ownerObjectId = name;
        point.taskType = RestaurantTaskType.TakeOrder;
        counter.interactionPoint = point;

        CreateLabel(counterObject.transform, GetObjectLabel(name) + "\n客人排隊 / 點餐", new Vector2(0f, 0.75f), true);
        return counter;
    }

    public static RestaurantTableObject CreateTable(string name, Vector2 position)
    {
        GameObject tableObject = CreateMarker(name, position, new Color(0.7f, 0.45f, 0.25f), new Vector2(1f, 0.7f));

        BoxCollider2D collider = tableObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.3f, 1.1f);

        RestaurantTableObject table = tableObject.AddComponent<RestaurantTableObject>();
        table.objectId = name;
        table.displayName = name;
        table.createsTaskOnEnable = false;

        GameObject pointObject = new GameObject("InteractionPoint");
        pointObject.transform.SetParent(tableObject.transform);
        pointObject.transform.localPosition = Vector3.zero;
        RestaurantInteractionPoint point = pointObject.AddComponent<RestaurantInteractionPoint>();
        point.pointId = name + "_Point";
        point.ownerObjectId = name;
        table.interactionPoint = point;

        CreateLabel(tableObject.transform, GetObjectLabel(name) + "\n點餐 / 送餐 / 清潔", new Vector2(0f, 0.75f), true);
        return table;
    }

    public static RestaurantSelfServiceStationObject CreateSelfServiceStation(string name, Vector2 position)
    {
        GameObject stationObject = CreateMarker(name, position, new Color(0.35f, 0.9f, 0.55f), new Vector2(0.9f, 0.55f));
        RestaurantSelfServiceStationObject station = stationObject.AddComponent<RestaurantSelfServiceStationObject>();
        station.stationId = name;
        station.useDuration = 1.2f;
        CreateLabel(stationObject.transform, GetObjectLabel(name) + "\n沙拉 / 飲料各自隨機", new Vector2(0f, 0.7f), true);
        return station;
    }

    public static RestaurantEntranceExitObject CreateEntranceExit(string name, Vector2 position)
    {
        GameObject entranceExitObject = CreateMarker(name, position, new Color(0.95f, 0.95f, 0.95f), new Vector2(1.4f, 0.35f));
        RestaurantEntranceExitObject entranceExit = entranceExitObject.AddComponent<RestaurantEntranceExitObject>();
        entranceExit.entranceExitId = name;
        CreateLabel(entranceExitObject.transform, GetObjectLabel(name) + "\n客人進場 / 離場", new Vector2(0f, 0.45f));
        return entranceExit;
    }

    public static RestaurantCustomerAgent CreateCustomer(
        string name,
        Vector2 position,
        RestaurantCounterObject counter,
        RestaurantTableObject table,
        RestaurantSelfServiceStationObject selfServiceStation)
    {
        return CreateCustomer(name, position, counter, table, selfServiceStation, null);
    }

    public static RestaurantCustomerAgent CreateCustomer(
        string name,
        Vector2 position,
        RestaurantCounterObject counter,
        RestaurantTableObject table,
        RestaurantSelfServiceStationObject selfServiceStation,
        RestaurantEntranceExitObject entranceExit)
    {
        GameObject customerObject = CreateMarker(name, position, new Color(1f, 0.65f, 0.35f), new Vector2(0.45f, 0.45f));
        RestaurantCustomerAgent customer = customerObject.AddComponent<RestaurantCustomerAgent>();
        customer.customerId = name;
        customer.counter = counter;
        customer.preferredTable = table;
        customer.selfServiceStation = selfServiceStation;
        customer.entranceExit = entranceExit;
        CreateLabel(customerObject.transform, GetObjectLabel(name) + "\n入口 > 入座 > 用餐 > 出口", new Vector2(0f, 0.6f), true);
        return customer;
    }

    public static GameObject CreateTaskSource(
        string name,
        Vector2 position,
        RestaurantInteractionActionType actionType,
        float basePriority,
        float urgency,
        RestaurantInteractableState state,
        Color color)
    {
        GameObject source = CreateMarker(name, position, color, new Vector2(0.8f, 0.8f));

        BoxCollider2D collider = source.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.2f, 1.2f);

        RestaurantTaskSourceObject taskSource = source.AddComponent<RestaurantTaskSourceObject>();
        taskSource.objectId = name;
        taskSource.displayName = name;
        taskSource.actionType = actionType;
        taskSource.objectState = state;
        taskSource.basePriority = basePriority;
        taskSource.urgency = urgency;
        taskSource.createsTaskOnEnable = true;

        GameObject pointObject = new GameObject("InteractionPoint");
        pointObject.transform.SetParent(source.transform);
        pointObject.transform.localPosition = Vector3.zero;
        RestaurantInteractionPoint point = pointObject.AddComponent<RestaurantInteractionPoint>();
        point.pointId = name + "_Point";
        point.ownerObjectId = name;
        point.taskType = RestaurantTaskUtility.FromActionType(actionType);
        taskSource.interactionPoint = point;

        CreateLabel(source.transform, GetObjectLabel(name) + "\n" + GetActionLabel(actionType), new Vector2(0f, 0.85f), true);
        return source;
    }

    private static GameObject CreateMarker(string name, Vector2 position, Color color, Vector2 scale)
    {
        // Visual-only quad: Destroy(Collider) is deferred in Play Mode and would
        // prevent adding Rigidbody2D to the player during this same frame.
        GameObject marker = new GameObject(name);
        Mesh mesh = new Mesh();
        mesh.name = "RestaurantPrototypeQuad";
        mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
        mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals();
        marker.AddComponent<MeshFilter>().sharedMesh = mesh;
        marker.AddComponent<MeshRenderer>();
        marker.name = name;
        marker.transform.position = new Vector3(position.x, position.y, 0f);
        marker.transform.localScale = new Vector3(scale.x, scale.y, 1f);

        MeshRenderer renderer = marker.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = CreateMaterial(color);
        }

        Collider collider = marker.GetComponent<Collider>();
        if (collider != null)
        {
            DestroyObject(collider);
        }

        return marker;
    }

    private static Material CreateMaterial(Color color)
    {
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.color = color;
        return material;
    }

    private static void CreateLabel(Transform parent, string text, Vector2 localPosition)
    {
        CreateLabel(parent, text, localPosition, false);
    }

    private static void CreateLabel(Transform parent, string text, Vector2 localPosition, bool showProgress)
    {
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(parent);
        labelObject.transform.localPosition = new Vector3(localPosition.x, localPosition.y, -0.1f);

        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.text = text;
        label.characterSize = 0.12f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;

        if (showProgress)
        {
            RestaurantPrototypeProgressLabel progressLabel = labelObject.AddComponent<RestaurantPrototypeProgressLabel>();
            progressLabel.sourceRoot = parent;
            progressLabel.baseText = text;
        }
    }

    private static string GetObjectLabel(string objectName)
    {
        switch (objectName)
        {
            case "Staff_Counter":
                return "工讀生：點餐";
            case "Staff_Service":
                return "工讀生：送餐優先";
            case "Staff_Restock":
                return "工讀生：補貨優先";
            case "DiningTable_StateFlow":
                return "餐桌：流程測試";
            case "SelfServiceBar_StateFlow":
                return "自助吧：流程測試";
            case "Counter_StateFlow":
                return "櫃台：流程測試";
            case "Restaurant_EntranceExit":
                return "出入口";
            case "Customer_01":
                return "客人 01";
            case "DirtyTable_Task":
                return "髒桌任務";
            case "PickupDish_Task":
                return "取餐任務";
            case "RestockDrink_Task":
                return "補飲料任務";
            default:
                return objectName;
        }
    }

    private static string GetSpecialtyLabel(RestaurantStaffSpecialty specialty)
    {
        switch (specialty)
        {
            case RestaurantStaffSpecialty.Service:
                return "送餐";
            case RestaurantStaffSpecialty.Restock:
                return "補貨";
            case RestaurantStaffSpecialty.Cleaning:
                return "清潔";
            case RestaurantStaffSpecialty.Counter:
                return "櫃台";
            default:
                return "通用";
        }
    }

    private static string GetActionLabel(RestaurantInteractionActionType actionType)
    {
        switch (actionType)
        {
            case RestaurantInteractionActionType.Order:
                return "點餐";
            case RestaurantInteractionActionType.SubmitOrder:
                return "送單";
            case RestaurantInteractionActionType.PickupDish:
                return "取餐";
            case RestaurantInteractionActionType.ServeDish:
                return "送餐";
            case RestaurantInteractionActionType.CleanTable:
                return "清潔桌面";
            case RestaurantInteractionActionType.WashDirtyDish:
                return "洗髒盤";
            case RestaurantInteractionActionType.RestockCutlery:
                return "補餐具";
            case RestaurantInteractionActionType.RestockDrink:
                return "補飲料";
            case RestaurantInteractionActionType.RestockSalad:
                return "補沙拉";
            case RestaurantInteractionActionType.Reception:
                return "接待";
            default:
                return "無動作";
        }
    }

    private static void DestroyObject(Object target)
    {
        if (Application.isPlaying)
        {
            Object.Destroy(target);
        }
        else
        {
            Object.DestroyImmediate(target);
        }
    }
}
