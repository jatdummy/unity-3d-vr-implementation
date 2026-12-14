using System.Diagnostics;

// 개발 중 확인용 로그. [Conditional("UNITY_EDITOR")] 덕분에
// 빌드(Floon.exe)에서는 호출 자체가 지워져서 매 프레임 로그로 인한 끊김이 없다
public static class GameLog
{
    [Conditional("UNITY_EDITOR")]
    public static void Info(string message)
    {
        UnityEngine.Debug.Log(message);
    }
}
