using UnityEngine;

// Where Codex's roadside art is read from (30 November). The art is private: the folder
// Assets/KehaiRoadsideArt is never in git. In the editor it's read from the folder by path. A
// player has it only when it was built with -kehai-art roadside: KehaiBuild then moves the art's
// prefabs into a Resources folder of the build's scratch copy (kehai-run's clone, never the main
// folder), and the player reads them from there. Any other build has no art, and Has is false.
public static class RoadsideArt
{
    public const string Root = "Assets/KehaiRoadsideArt";
    public const string Prefabs = Root + "/Prefabs";
    // In a flagged build's clone only. Not the old package's Resources/KehaiRoadside, which
    // RoadsideArtImport moves back out when the editor loads.
    public const string BuildResources = Root + "/Resources/" + ResourceFolder;
    public const string ResourceFolder = "RoadsideArtBuild";
    public const string BuildFlag = "-kehai-art";
    public const string BuildFlagValue = "roadside";

    public static GameObject Load(string relative)
    {
#if UNITY_EDITOR
        GameObject inFolder = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + relative + ".prefab");
        if (inFolder != null) return inFolder;
#endif
        return Resources.Load<GameObject>(ResourceFolder + "/" + relative);
    }

    public static bool Has => Load("Art") != null;
}
