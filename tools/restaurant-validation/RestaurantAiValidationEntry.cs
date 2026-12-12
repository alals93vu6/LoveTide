using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class RestaurantAiValidationEntry
{
    public static void RunScene()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/RestaurantGameScene.unity");
        new GameObject("Scene validation").AddComponent<RestaurantAiValidation>().validateScene = true;
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/Validation.unity");
        EditorApplication.EnterPlaymode();
    }

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Validation").AddComponent<RestaurantAiValidation>();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/Validation.unity");
        EditorApplication.EnterPlaymode();
    }
}
