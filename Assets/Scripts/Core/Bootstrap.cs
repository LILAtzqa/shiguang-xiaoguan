using UnityEngine;

/// <summary>
/// 入口。不需要在场景里摆任何东西，进 Play 自动启动。
/// </summary>
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (Object.FindFirstObjectByType<GameManager>() != null) return;

        var go = new GameObject("食光小馆");
        go.AddComponent<GameManager>();
    }
}
