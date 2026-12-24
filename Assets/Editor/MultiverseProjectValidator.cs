#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Unity.Netcode;

/// <summary>
/// Runs a quick scene audit from Tools > Multiverse > Validate Current Scene.
/// This does not modify the scene.
/// </summary>
public static class MultiverseProjectValidator
{
    [MenuItem("Tools/Multiverse/Validate Current Scene")]
    public static void ValidateCurrentScene()
    {
        int errors = 0;
        int warnings = 0;

        MultiverseAllInOneGame[] controllers =
            Object.FindObjectsByType<MultiverseAllInOneGame>(FindObjectsSortMode.None);

        if (controllers.Length == 0)
        {
            Debug.LogError("[Multiverse] No MultiverseAllInOneGame component was found in the open scene.");
            errors++;
        }
        else
        {
            if (controllers.Length > 1)
            {
                Debug.LogWarning("[Multiverse] The scene contains " + controllers.Length +
                    " gameplay controllers. Runtime duplicate protection keeps one scene controller active.");
                warnings++;
            }

            foreach (MultiverseAllInOneGame controller in controllers)
            {
                if (controller.GetComponent<CharacterController>() == null)
                {
                    Debug.LogError("[Multiverse] Missing CharacterController on " + controller.name + ".");
                    errors++;
                }

                if (controller.snakeLocation == null)
                {
                    Debug.LogWarning("[Multiverse] " + controller.name +
                        " has no assigned snakeLocation. A temporary snake is generated at runtime.");
                    warnings++;
                }

                if (controller.boyModel == null || controller.girlModel == null)
                {
                    Debug.LogWarning("[Multiverse] Character models are not fully assigned on " +
                        controller.name + ". Temporary capsule stand-ins are generated at runtime.");
                    warnings++;
                }
            }
        }

        NetworkManager[] managers = Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None);
        if (managers.Length == 0)
        {
            Debug.LogWarning("[Multiverse] No NetworkManager exists in this scene. Offline play can run, " +
                "but Host/Join multiplayer is not configured.");
            warnings++;
        }
        else if (managers.Length > 1)
        {
            Debug.LogError("[Multiverse] More than one NetworkManager exists in the scene.");
            errors++;
        }
        else if (managers[0].NetworkConfig == null ||
                 managers[0].NetworkConfig.NetworkTransport == null)
        {
            Debug.LogError("[Multiverse] NetworkManager has no configured Network Transport.");
            errors++;
        }

        string[] requiredTags = { "Enemy", "Alien", "Boss" };
        foreach (string requiredTag in requiredTags)
        {
            if (!System.Array.Exists(UnityEditorInternal.InternalEditorUtility.tags,
                tag => tag == requiredTag))
            {
                Debug.LogError("[Multiverse] Required tag is missing: " + requiredTag);
                errors++;
            }
        }

        if (errors == 0)
            Debug.Log("[Multiverse] Scene validation finished with " + warnings + " warning(s) and no errors.");
        else
            Debug.LogError("[Multiverse] Scene validation found " + errors + " error(s) and " +
                warnings + " warning(s). Review the Console messages above.");
    }
}
#endif
