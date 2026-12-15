using TMPro;
using UnityEngine;

// 부력 합계, 안내 문구, 가로·세로 균형 게이지 표시
public class BalanceHud : MonoBehaviour
{
    // 상태를 읽을 균형 판정
    [SerializeField] private BalancePuzzle _puzzle;

    [Header("글자")]
    // 부력 합계 텍스트
    [SerializeField] private TMP_Text _liftText;

    // 현재 상태 안내 텍스트
    [SerializeField] private TMP_Text _statusText;

    // 합계 기본 색
    [SerializeField] private Color _normalColor = Color.white;

    // 목표 합 도달 시 색
    [SerializeField] private Color _okColor = new(0.79f, 0.93f, 0.24f);

    [Header("균형 게이지")]
    // 가로 균형 표시점
    [SerializeField] private Transform _markerX;

    // 세로 균형 표시점
    [SerializeField] private Transform _markerY;

    // 게이지 막대 절반 길이
    [SerializeField] private float _gaugeHalfLength = 0.3f;

    // 표시점이 게이지 끝에 닿는 토크
    [SerializeField] private int _gaugeMaxTorque = 4;

    // 기울어짐 표시 머티리얼
    [SerializeField] private Material _markerWarn;

    // 균형 표시 머티리얼
    [SerializeField] private Material _markerOk;

    private Renderer _markerXRenderer;
    private Renderer _markerYRenderer;

    private void Awake()
    {
        _markerXRenderer = _markerX.GetComponent<Renderer>();
        _markerYRenderer = _markerY.GetComponent<Renderer>();
    }

    private void OnEnable()
    {
        _puzzle.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _puzzle.OnStateChanged -= HandleStateChanged;
    }

    // 합계, 게이지, 안내 문구 갱신
    private void HandleStateChanged()
    {
        int total = _puzzle.TotalLift;
        int required = _puzzle.RequiredLift;
        Vector2Int torque = _puzzle.Torque;
        bool hasBalloon = total > 0;

        _liftText.text = $"{total} / {required}";
        _liftText.color = total == required ? _okColor : _normalColor;

        _markerX.localPosition = new Vector3(GetGaugePosition(torque.x), 0f, 0f);
        // 세로 토크 +는 가까운 쪽(-Z)
        _markerY.localPosition = new Vector3(0f, 0f, -GetGaugePosition(torque.y));
        // 풍선이 하나도 없을 때의 균형 표시 방지
        _markerXRenderer.sharedMaterial = hasBalloon && torque.x == 0 ? _markerOk : _markerWarn;
        _markerYRenderer.sharedMaterial = hasBalloon && torque.y == 0 ? _markerOk : _markerWarn;

        _statusText.text = BuildStatus(total, required, torque);
    }

    // 토크를 게이지 위 위치(m)로 변환, 범위 밖은 끝에 고정
    private float GetGaugePosition(int torque)
    {
        int clamped = Mathf.Clamp(torque, -_gaugeMaxTorque, _gaugeMaxTorque);
        return (float)clamped / _gaugeMaxTorque * _gaugeHalfLength;
    }

    // 현재 상태 안내 문구 생성
    private string BuildStatus(int total, int required, Vector2Int torque)
    {
        if (_puzzle.IsSolved) return "균형 완성! 화물을 회수합니다";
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
