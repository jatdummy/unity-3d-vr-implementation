using System.Diagnostics;

// 에디터 전용 개발 로그
public static class GameLog
{
    // 빌드에서 호출 자체가 제거되는 로그 출력
    [Conditional("UNITY_EDITOR")]
    public static void Info(string message)
    {
        UnityEngine.Debug.Log(message);
    }
}
