using UnityEngine;

// 스테이지 하나의 정보: 꽂을 수 있는 칸, 주어지는 풍선, 정답(확인과 테스트용)
[CreateAssetMenu(fileName = "Stage", menuName = "Floon/Stage Data")]
public class StageData : ScriptableObject
{
    [System.Serializable]
    public struct Placement
    {
        public Vector2Int cell;   // 칸 좌표
        public int lift;          // 그 칸에 꽂을 풍선 숫자
    }

    public string stageName = "스테이지";
    public Vector2Int[] openCells;   // 풍선을 꽂을 수 있는 칸
    public int[] balloonLifts;       // 주어지는 풍선 숫자들
    public Placement[] solution;     // 정답 배치

    // 목표 합 = 주어진 풍선 숫자의 합
    public int RequiredLift
    {
        get
        {
            int sum = 0;
            foreach (int lift in balloonLifts) sum += lift;
            return sum;
        }
    }

    // 입력한 정답이 정말 균형이 맞는지 검사
    [ContextMenu("정답 검사")]
    private void CheckSolution()
    {
        int sum = 0;
        Vector2Int torque = Vector2Int.zero;

        foreach (Placement placement in solution)
        {
            if (System.Array.IndexOf(openCells, placement.cell) < 0)
            {
                Debug.LogWarning($"{name}: 정답 칸 {placement.cell}이 열린 칸 목록에 없어요");
            }

            sum += placement.lift;
            torque += (placement.cell - new Vector2Int(2, 2)) * placement.lift;
        }

        bool ok = sum == RequiredLift && torque == Vector2Int.zero;
        Debug.Log($"{name}: 정답 합 {sum}/{RequiredLift}, 토크 {torque} → {(ok ? "정상" : "확인 필요")}");
    }
}