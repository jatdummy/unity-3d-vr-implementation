using UnityEngine;

// 스테이지 하나의 열린 칸, 주어지는 풍선, 정답 데이터
[CreateAssetMenu(fileName = "Stage", menuName = "Floon/Stage Data")]
public class StageData : ScriptableObject
{
    // 정답 배치 한 칸
    [System.Serializable]
    public struct Placement
    {
        // 칸 좌표
        [SerializeField] private Vector2Int _cell;

        // 그 칸에 꽂을 풍선 숫자
        [SerializeField] private int _lift;

        public Vector2Int Cell => _cell;
        public int Lift => _lift;
    }

    // 스테이지 이름
    [SerializeField] private string _stageName = "스테이지";

    // 풍선을 꽂을 수 있는 칸
    [SerializeField] private Vector2Int[] _openCells;

    // 주어지는 풍선 숫자
    [SerializeField] private int[] _balloonLifts;

    // 정답 배치
    [SerializeField] private Placement[] _solution;

    public string StageName => _stageName;
    public Vector2Int[] OpenCells => _openCells;
    public int[] BalloonLifts => _balloonLifts;
    public Placement[] Solution => _solution;

    // 목표 합 (주어진 풍선 숫자의 합)
    public int RequiredLift
    {
        get
        {
            int sum = 0;
            foreach (int lift in _balloonLifts) sum += lift;
            return sum;
        }
    }

    // 정답 배치의 열린 칸 포함 여부와 균형 검사 (에디터 메뉴)
    [ContextMenu("정답 검사")]
    private void CheckSolution()
    {
        int sum = 0;
        Vector2Int torque = Vector2Int.zero;

        foreach (Placement placement in _solution)
        {
            if (System.Array.IndexOf(_openCells, placement.Cell) < 0)
            {
                Debug.LogWarning($"{name}: 정답 칸 {placement.Cell}이 열린 칸 목록에 없어요");
            }

            sum += placement.Lift;
            torque += (placement.Cell - BoardGrid.Center) * placement.Lift;
        }

        bool isValid = sum == RequiredLift && torque == Vector2Int.zero;
        Debug.Log($"{name}: 정답 합 {sum}/{RequiredLift}, 토크 {torque} → {(isValid ? "정상" : "확인 필요")}");
    }
}
