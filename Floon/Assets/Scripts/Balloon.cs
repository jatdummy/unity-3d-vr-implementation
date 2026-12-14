using TMPro;
using UnityEngine;

// 풍선 한 개의 부력 숫자를 들고 있고, 그 숫자를 라벨에 표시
public class Balloon : MonoBehaviour
{
    // 풍선 숫자
    [SerializeField] private int lift = 1;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Renderer bodyRenderer;  // 색을 바꿀 대상

    public int Lift => lift;

    private void Awake()
    {
        RefreshLabel();
    }

    private void OnValidate()
    {
        RefreshLabel();
    }

    // 스테이지 데이터로 풍선을 만들 때 숫자를 정해 줌
    public void SetLift(int value)
    {
        lift = value;
        RefreshLabel();
    }

    public void SetMaterial(Material material)
    {
        if (bodyRenderer != null)
        {
            bodyRenderer.sharedMaterial = material;
        }
    }
    private void RefreshLabel()
    {
        if (label != null)
        {
            label.text = lift.ToString();
        }
    }
}