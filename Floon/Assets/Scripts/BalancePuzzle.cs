using System;
using UnityEngine;
using UnityEngine.Events;

// 칸에 꽂힌 풍선의 부력 합계·토크 계산과 균형 판정
public class BalancePuzzle : MonoBehaviour
{
    // 목표 부력 합
    [SerializeField] private int _requiredLift = 3;

    // 균형 완성 순간 알림(Inspector 연결용)
    [SerializeField] private UnityEvent _onSolved;

    private BalanceSlot[] _slots;

    // 지금 꽂힌 풍선의 부력 합
    public int TotalLift { get; private set; }

    public int RequiredLift => _requiredLift;

    // 가로·세로 토크 (x +: 오른쪽이 들림, y +: 가까운 쪽이 들림)
    public Vector2Int Torque { get; private set; }

    public bool IsSolved { get; private set; }

    // 합계·토크·균형 상태 변경 알림
    public event Action OnStateChanged;

    private void Awake()
    {
        // 꺼진 칸까지 포함한 PuzzleRoot 아래 모든 칸 수집
        _slots = GetComponentsInChildren<BalanceSlot>(true);
    }

    private void OnEnable()
    {
        foreach (BalanceSlot slot in _slots)
        {
            slot.OnBalloonChanged += HandleBalloonChanged;
        }
    }

    private void Start() => Recalculate();

    private void OnDisable()
    {
        foreach (BalanceSlot slot in _slots)
        {
            slot.OnBalloonChanged -= HandleBalloonChanged;
        }
    }

    // 스테이지 변경 시 목표 합 교체와 판정 초기화
    public void SetRequiredLift(int value)
    {
        _requiredLift = value;
        // 이전 스테이지의 클리어 상태가 남으면 새 성공을 감지하지 못하는 문제 방지
        IsSolved = false;
        Recalculate();
    }

    // 부력 합계와 토크 재계산, 균형 상태 갱신
    public void Recalculate()
    {
        int total = 0;
        Vector2Int torque = Vector2Int.zero;

        foreach (BalanceSlot slot in _slots)
        {
            if (slot.Current == null) continue;

            int lift = slot.Current.Lift;
            // 가운데 칸 기준 거리(-2 ~ +2)
            Vector2Int offset = slot.GridPos - BoardGrid.Center;

            total += lift;
            // 힘 × 거리
            torque += offset * lift;
        }

        TotalLift = total;
        Torque = torque;

        bool isBalanced = total == _requiredLift && torque == Vector2Int.zero;
        GameLog.Info($"[BalancePuzzle] 부력 합 {total}/{_requiredLift}, 가로 토크 {torque.x}, 세로 토크 {torque.y}");

        // 상태가 바뀌는 순간에만 알림
        if (isBalanced && !IsSolved)
        {
            IsSolved = true;
            GameLog.Info("[BalancePuzzle] 균형 완성! 회수 성공");
            _onSolved?.Invoke();
        }
        else if (!isBalanced && IsSolved)
        {
            IsSolved = false;
            GameLog.Info("[BalancePuzzle] 균형이 깨짐");
        }

        OnStateChanged?.Invoke();
    }

    // 칸의 풍선 변화 시 재계산
    private void HandleBalloonChanged(BalanceSlot slot) => Recalculate();
}
