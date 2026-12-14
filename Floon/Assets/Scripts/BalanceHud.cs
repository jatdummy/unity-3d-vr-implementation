using TMPro;
using UnityEngine;

// 판 위에 부력 합계(예: 3 / 3)와 안내 문구, 가로 / 세로 균형 게이지 표시
public class BalanceHud : MonoBehaviour
{
    [SerializeField] private BalancePuzzle puzzle;

    [Header("글자")]
    [SerializeField] private TMP_Text liftText;
    [SerializeField] private TMP_Text statusText;          // 지금 상태 안내
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color okColor = new Color(0.79f, 0.93f, 0.24f); // 라임

    [Header("균형 게이지")]
    [SerializeField] private Transform markerX;
    [SerializeField] private Transform markerY;
    [SerializeField] private float gaugeHalfLength = 0.3f; // 게이지 막대 절반 길이 (m)
    [SerializeField] private int gaugeMaxTorque = 4;       // 표시점이 게이지 끝에 닿는 토크
    [SerializeField] private Material markerWarn;          // 기울어짐 (주황)
    [SerializeField] private Material markerOk;            // 균형 (초록)

    private Renderer markerXRenderer;
    private Renderer markerYRenderer;

    private void Awake()
    {
        markerXRenderer = markerX.GetComponent<Renderer>();
        markerYRenderer = markerY.GetComponent<Renderer>();
    }

    private void OnEnable()
    {
        puzzle.StateChanged += Refresh;
    }

    private void OnDisable()
    {
        puzzle.StateChanged -= Refresh;
    }

    private void Refresh()
    {
        int total = puzzle.TotalLift;
        int required = puzzle.RequiredLift;
        Vector2Int torque = puzzle.Torque;
        bool hasBalloon = total > 0;

        // 합계: 목표에 도달하면 라임색
        liftText.text = $"{total} / {required}";
        liftText.color = total == required ? okColor : normalColor;

        // 게이지: 더 들린 쪽으로 표시점이 움직인다
        markerX.localPosition = new Vector3(ToGauge(torque.x), 0f, 0f);
        markerY.localPosition = new Vector3(0f, 0f, -ToGauge(torque.y)); // +면 가까운 쪽(-Z)
        markerXRenderer.sharedMaterial = hasBalloon && torque.x == 0 ? markerOk : markerWarn;
        markerYRenderer.sharedMaterial = hasBalloon && torque.y == 0 ? markerOk : markerWarn;

        statusText.text = BuildStatus(total, required, torque);
    }

    // 토크 값을 게이지 위의 위치(m)로 바꾼다. 범위를 넘으면 끝에 붙는다
    private float ToGauge(int torque)
    {
        int clamped = Mathf.Clamp(torque, -gaugeMaxTorque, gaugeMaxTorque);
        return (float)clamped / gaugeMaxTorque * gaugeHalfLength;
    }

    private string BuildStatus(int total, int required, Vector2Int torque)
    {
        if (puzzle.IsSolved) return "균형 완성! 화물을 회수합니다";
        if (total == 0) return "풍선을 잡아 빛나는 칸에 꽂으세요";

        if (torque != Vector2Int.zero)
        {
            string side = "";
            if (torque.x != 0) side += torque.x > 0 ? "오른쪽" : "왼쪽";
            if (torque.y != 0) side += (side.Length > 0 ? "·" : "") + (torque.y > 0 ? "가까운 쪽" : "먼 쪽");
            return $"{side}이 더 들렸어요";
        }

        return $"균형은 맞았어요. 남은 풍선도 꽂으세요 ({required - total} 남음)";
    }
}