using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class RestaurantNamingValidator
{
    private static readonly string[] ScanRoots =
    {
        "Assets/Scripts/Restaurant",
        "Assets/Editor"
    };

    private static readonly Regex PublicTypeRegex = new Regex(
        @"^(public|internal)\s+(class|enum|interface|struct)\s+([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled);

    [UnityEditor.MenuItem("LoveTide/Restaurant/Validate Restaurant Naming")]
    public static void ValidateRestaurantNaming()
    {
        List<string> violations = FindViolations();

        if (violations.Count == 0)
        {
            Debug.Log("Restaurant naming validation passed. Public restaurant types use Restaurant / IRestaurant prefixes.");
            return;
        }

        string message = "Restaurant naming validation failed:\n" + string.Join("\n", violations.ToArray());
        Debug.LogError(message);
        EditorUtility.DisplayDialog("Restaurant Naming Validation", message, "OK");
    }

    private static List<string> FindViolations()
    {
        List<string> violations = new List<string>();

        for (int i = 0; i < ScanRoots.Length; i++)
        {
            string root = ScanRoots[i];
            if (!Directory.Exists(root))
            {
                continue;
            }

            string[] files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories);
            for (int fileIndex = 0; fileIndex < files.Length; fileIndex++)
            {
                string file = files[fileIndex].Replace("\\", "/");
                if (!IsRestaurantFile(file))
                {
                    continue;
                }

                ValidateFile(file, violations);
            }
        }

        return violations;
    }

    private static bool IsRestaurantFile(string file)
    {
        string name = Path.GetFileNameWithoutExtension(file);
        return file.StartsWith("Assets/Scripts/Restaurant") || name.StartsWith("Restaurant");
    }

    private static void ValidateFile(string file, List<string> violations)
    {
        string[] lines = File.ReadAllLines(file);
        for (int i = 0; i < lines.Length; i++)
        {
            Match match = PublicTypeRegex.Match(lines[i].Trim());
            if (!match.Success)
            {
                continue;
            }

            string typeName = match.Groups[3].Value;
            if (typeName.StartsWith("Restaurant") || typeName.StartsWith("IRestaurant"))
            {
                continue;
            }

            violations.Add(file + ":" + (i + 1) + " type `" + typeName + "` must use Restaurant / IRestaurant prefix.");
        }
    }
}
