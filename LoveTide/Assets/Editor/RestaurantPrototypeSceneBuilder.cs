using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RestaurantPrototypeSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/RestaurantPrototype.unity";

    [UnityEditor.MenuItem("LoveTide/Restaurant/Create Prototype Scene")]
    public static void CreatePrototypeScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "RestaurantPrototype";

        RestaurantPrototypeFactory.CreatePrototypeWorld();

        if (!Directory.Exists("Assets/Scenes"))
        {
            Directory.CreateDirectory("Assets/Scenes");
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "Restaurant Prototype",
                "Created prototype scene:\n" + ScenePath,
                "OK");
        }
    }
}
