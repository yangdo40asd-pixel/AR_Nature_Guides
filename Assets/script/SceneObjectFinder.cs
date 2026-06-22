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

        GameObject active = GameObject.Find(objectName);
        if (active != null)
            return active;

        foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (obj == null || obj.name != objectName)
                continue;

            if (!obj.scene.IsValid() || obj.scene != SceneManager.GetActiveScene())
                continue;

            if ((obj.hideFlags & HideFlags.HideInHierarchy) != 0)
                continue;

            return obj;
        }

        return null;
    }

    public static T FindComponent<T>(string objectName) where T : Component
    {
        GameObject obj = Find(objectName);
        return obj != null ? obj.GetComponent<T>() : null;
    }
}