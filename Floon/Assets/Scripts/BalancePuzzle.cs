using System;
using UnityEngine;
using UnityEngine.Events;

// 판의 모든 칸(BalanceSlot)을 지켜보다가, 풍선이 꽂히거나 빠질 때마다
// 부력 합계와 가로·세로 토크를 다시 계산해서 균형(클리어)을 판정한다
public class BalancePuzzle : MonoBehaviour
{
    [SerializeField] private int requiredLift = 3;   // 목표 합 (스테이지 1: 풍선 1 + 2)
    [SerializeField] private UnityEvent onSolved;     // 균형이 맞은 순간 (효과음, 연출 연결용)

    private static readonly Vector2Int Center = new Vector2Int(2, 2); // 5x5 판의 가운데 칸
    private BalanceSlot[] slots;

    public int TotalLift { get; private set; }        // 지금 꽂힌 풍선 숫자의 합
    public int RequiredLift => requiredLift;
    public Vector2Int Torque { get; private set; }    // x: +면 오른쪽이 더 들림 / y: +면 가까운 쪽이 더 들림
    public bool IsSolved { get; private set; }

    // 합계 UI와 기울기 연출이 구독해서 화면을 갱신하는 데 사용
    public event Action StateChanged;

    private void Awake()
    {
        // PuzzleRoot 아래의 모든 칸을 자동으로 찾는다 (칸마다 연결할 필요 없음)
        slots = GetComponentsInChildren<BalanceSlot>(true);
    }

    private void OnEnable()
    {
        foreach (BalanceSlot slot in slots)
        {
            slot.Changed += OnSlotChanged;
        }
    }

    private void OnDisable()
    {
        foreach (BalanceSlot slot in slots)
        {
            slot.Changed -= OnSlotChanged;
        }
    }

    private void Start()
    {
        Recalculate(); // 시작 상태(아무것도 안 꽂힘)를 한 번 계산해 둔다
    }

    private void OnSlotChanged(BalanceSlot slot)
    {
        Recalculate();
    }
    public void SetRequiredLift(int value)
    {
        requiredLift = value;
        IsSolved = false;
        Recalculate();
    }

    public void Recalculate()
    {
        int total = 0;
        Vector2Int torque = Vector2Int.zero;

        foreach (BalanceSlot slot in slots)
        {
            if (slot.Current == null) continue;

            int lift = slot.Current.Lift;
            Vector2Int offset = slot.GridPos - Center; // 가운데에서의 거리 (-2 ~ +2)

            total += lift;
            torque += offset * lift;                   // 힘 × 거리
        }

        TotalLift = total;
        Torque = torque;

        bool solved = total == requiredLift && torque == Vector2Int.zero;
        GameLog.Info($"[BalancePuzzle] 부력 합 {total}/{requiredLift}, 가로 토크 {torque.x}, 세로 토크 {torque.y}");

        // 상태가 바뀌는 순간에만 알림
        if (solved && !IsSolved)
        {
            IsSolved = true;
            GameLog.Info("[BalancePuzzle] 균형 완성! 회수 성공");
            onSolved?.Invoke();
        }
        else if (!solved && IsSolved)
        {
            IsSolved = false;
            GameLog.Info("[BalancePuzzle] 균형이 깨짐");
        }

        StateChanged?.Invoke();
    }
}