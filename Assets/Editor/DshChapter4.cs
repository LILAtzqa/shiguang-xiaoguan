#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 开发期验收用：播放模式下直接跳章、把第四章桌数填满、打烊。
/// 只在编辑器里存在，不进包。
/// </summary>
public static class DshChapter4
{
    static GameManager Find()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null) Debug.Log("[DSH] no GameManager (not playing?)");
        return gm;
    }

    static void Call(string method)
    {
        var gm = Find();
        if (gm == null) return;

        var m = typeof(GameManager).GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) { Debug.LogError("[DSH] no method " + method); return; }

        object result = m.Invoke(gm, null);
        if (result is IEnumerator routine)
        {
            gm.StartCoroutine(routine);
            Debug.Log("[DSH] started " + method);
        }
        else
        {
            Debug.Log("[DSH] called " + method);
        }
    }

    static void SetInt(string field, int value)
    {
        var gm = Find();
        if (gm == null) return;

        var f = typeof(GameManager).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
        if (f == null) { Debug.LogError("[DSH] no field " + field); return; }
        f.SetValue(gm, value);
    }

    [MenuItem("Tools/DSH/Jump Chapter 2")]
    static void Chapter2() => Call("DebugJumpChapter2");

    [MenuItem("Tools/DSH/Jump Chapter 3")]
    static void Chapter3() => Call("DebugJumpChapter3");

    [MenuItem("Tools/DSH/Jump Chapter 4")]
    static void Chapter4() => Call("DebugJumpChapter4");

    [MenuItem("Tools/DSH/按通关状态准备")]
    static void SetupPlayedThrough() => Call("DebugSetupPlayedThrough");

    [MenuItem("Tools/DSH/给食材（篮子）")]
    static void GiveIngredients() => Call("DebugGiveIngredients");

    [MenuItem("Tools/DSH/给食材（柜子）")]
    static void GivePantry() => Call("DebugGivePantry");

    [MenuItem("Tools/DSH/给一碗面")]
    static void GiveBowl() => Call("DebugGiveBowl");

    [MenuItem("Tools/DSH/去堂食台")]
    static void GoPass() => Call("DebugGoPass");

    [MenuItem("Tools/DSH/去食材柜")]
    static void GoPantry() => Call("DebugGoPantry");

    [MenuItem("Tools/DSH/去灶台")]
    static void GoStove() => Call("DebugGoStove");

    [MenuItem("Tools/DSH/播放结尾演出")]
    static void PlayFinale() => Call("DebugPlayFinale");

    [MenuItem("Tools/DSH/Chapter 4：填满桌数")]
    static void FillGoal()
    {
        SetInt("tablesDone", 8);
        SetInt("partiesDone", 3);
        Call("RefreshHud");
        Debug.Log("[DSH] chapter 4 goal filled");
    }

    [MenuItem("Tools/DSH/Chapter 4：来一桌合桌")]
    static void SpawnParty() => Call("DebugSpawnParty");

    [MenuItem("Tools/DSH/Chapter 4：招待全场")]
    static void ServeAll() => Call("DebugServeAll");

    [MenuItem("Tools/DSH/Chapter 4：打烊")]
    static void CloseShop() => Call("ClosingFlow");
}
#endif
