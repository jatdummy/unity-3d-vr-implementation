using TMPro;
using UnityEngine;

// 풍선 하나의 부력 숫자와 라벨 표시
public class Balloon : MonoBehaviour
{
    // 부력 숫자
    [SerializeField] private int _lift = 1;

    // 부력 숫자 라벨
    [SerializeField] private TMP_Text _label;

    // 색을 바꿀 풍선 몸체 렌더러
    [SerializeField] private Renderer _bodyRenderer;

    public int Lift => _lift;

    private void Awake() => RefreshLabel();

    private void OnValidate() => RefreshLabel();

    // 부력 숫자 설정과 라벨 갱신
    public void SetLift(int value)
    {
        _lift = value;
        RefreshLabel();
    }

    // 풍선 몸체 머티리얼 교체
    public void SetMaterial(Material material)
    {
        if (_bodyRenderer != null)
        {
            _bodyRenderer.sharedMaterial = material;
        }
    }

    // 라벨에 부력 숫자 표시
    private void RefreshLabel()
    {
        if (_label != null)
        {
            _label.text = _lift.ToString();
        }
    }
}
