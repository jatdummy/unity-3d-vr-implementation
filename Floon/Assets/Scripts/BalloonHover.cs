using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 손이나 레이가 가리킨 풍선의 크기 강조
[RequireComponent(typeof(XRGrabInteractable))]
public class BalloonHover : MonoBehaviour
{
    // 크기를 바꿀 겉모습(Body)
    [SerializeField] private Transform _body;

    // 가리켰을 때 크기 배율
    [SerializeField] private float _hoverScale = 1.12f;

    // 크기 변화 빠르기
    [SerializeField] private float _scaleSpeed = 12f;

    private XRGrabInteractable _grab;
    private Vector3 _baseScale;

    // 지금 이 풍선을 가리키는 손·레이 수
    private int _hoverCount;

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _baseScale = _body.localScale;
    }

    private void OnEnable()
    {
        _grab.hoverEntered.AddListener(HandleHoverEntered);
        _grab.hoverExited.AddListener(HandleHoverExited);
    }

    private void Update()
    {
        // 잡히거나 꽂힌 동안 원래 크기 유지
        bool isHighlighted = _hoverCount > 0 && !_grab.isSelected;
        Vector3 targetScale = isHighlighted ? _baseScale * _hoverScale : _baseScale;

        // 프레임 속도와 무관한 지수 보간
        float blend = 1f - Mathf.Exp(-_scaleSpeed * Time.deltaTime);
        _body.localScale = Vector3.Lerp(_body.localScale, targetScale, blend);
    }

    private void OnDisable()
    {
        _grab.hoverEntered.RemoveListener(HandleHoverEntered);
        _grab.hoverExited.RemoveListener(HandleHoverExited);
        _hoverCount = 0;
        _body.localScale = _baseScale;
    }

    // 손·레이가 가리키기 시작한 수 증가
    private void HandleHoverEntered(HoverEnterEventArgs args)
    {
        // 소켓의 근처 풍선 감지는 제외
        if (args.interactorObject is XRSocketInteractor) return;
        _hoverCount++;
    }

    // 손·레이가 벗어난 수 감소
    private void HandleHoverExited(HoverExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor) return;
        _hoverCount = Mathf.Max(0, _hoverCount - 1);
    }
}
