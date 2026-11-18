using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 비활성 오브젝트(숨겨진 Panel_Bottom_Nav 자식 등)도 씬에서 찾을 수 있게 한다.
/// GameObject.Find는 활성 오브젝트만 검색한다.
/// </summary>
public static class SceneObjectFinder
{
    public static GameObject Find(string objectName)
    {
        if (string.IsNullOrEmpty(objectName))
            return null;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded)
            return null;

        GameObject[] roots = scene.GetRootGameObjects();
        if (roots == null)
            return null;

        for (int i = 0; i < roots.Length; i++)
        {
            GameObject found = FindRecursive(roots[i].transform, objectName);
            if (found != null)
                return found;
        }

        return null;
    }

    private static GameObject FindRecursive(Transform current, string targetName)
    {
        if (current == null)
            return null;

        if (current.name == targetName)
            return current.gameObject;

        int childCount = current.childCount;
        for (int i = 0; i < childCount; i++)
        {
            GameObject found = FindRecursive(current.GetChild(i), targetName);
            if (found != null)
                return found;
        }

        return null;
    }

    public static T FindComponent<T>(string objectName) where T : Component
    {
        GameObject obj = Find(objectName);
        return obj != null ? obj.GetComponent<T>() : null;
    }
}