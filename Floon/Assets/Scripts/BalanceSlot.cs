using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 풍선을 꽂는 칸 하나의 격자 좌표와 꽂힌 풍선 기록
[RequireComponent(typeof(XRSocketInteractor))]
public class BalanceSlot : MonoBehaviour
{
    // 켜져 있는 소켓 목록 (가장 가까운 소켓 판별용)
    private static readonly List<BalanceSlot> ActiveSlots = new();

    // 이 칸의 격자 좌표
    [SerializeField] private Vector2Int _gridPos;

    // 꽂힐 때 재생할 소리
    [SerializeField] private AudioSource _insertSound;

    private XRSocketInteractor _socket;

    public Vector2Int GridPos => _gridPos;

    // 꽂힌 풍선 (없으면 null)
    public Balloon Current { get; private set; }

    // 풍선이 꽂히거나 빠질 때 알림
    public event Action<BalanceSlot> OnBalloonChanged;

    private void Awake()
    {
        _socket = GetComponent<XRSocketInteractor>();

        // 두 칸 사이에서도 가장 가까운 칸 하나만 반응
        _socket.hoverFilters.Add(new XRHoverFilterDelegate(CanHoverBalloon));
        _socket.selectFilters.Add(new XRSelectFilterDelegate(CanSelectBalloon));
    }

    private void OnEnable()
    {
        _socket.selectEntered.AddListener(HandleSelectEntered);
        _socket.selectExited.AddListener(HandleSelectExited);
        ActiveSlots.Add(this);
    }

    private void OnDisable()
    {
        _socket.selectEntered.RemoveListener(HandleSelectEntered);
        _socket.selectExited.RemoveListener(HandleSelectExited);
        ActiveSlots.Remove(this);
    }

    // 소켓 생성 시 격자 좌표 지정 (에디터용)
    public void SetGridPos(Vector2Int value)
    {
        _gridPos = value;
    }

    // 꽂힌 풍선 기록과 알림
    private void HandleSelectEntered(SelectEnterEventArgs args)
    {
        Current = args.interactableObject.transform.GetComponent<Balloon>();
        int lift = Current != null ? Current.Lift : 0;
        GameLog.Info($"[BalanceSlot] {_gridPos} 칸에 부력 {lift} 풍선이 꽂힘");
        if (_insertSound != null) _insertSound.Play();
        OnBalloonChanged?.Invoke(this);
    }

    // 빠진 풍선 기록 해제와 알림
    private void HandleSelectExited(SelectExitEventArgs args)
    {
        GameLog.Info($"[BalanceSlot] {_gridPos} 칸에서 풍선이 빠짐");
        Current = null;
        OnBalloonChanged?.Invoke(this);
    }

    // 가장 가까운 칸일 때만 미리보기 허용
    private bool CanHoverBalloon(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => IsNearestFor(interactable.transform);

    // 가장 가까운 칸일 때만 꽂기 허용
    private bool CanSelectBalloon(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => IsNearestFor(interactable.transform);

    // 풍선에서 가장 가까운 빈 소켓 여부 판별
    private bool IsNearestFor(Transform balloon)
    {
        Vector3 balloonPosition = balloon.position;
        float myDistance = (transform.position - balloonPosition).sqrMagnitude;

        foreach (BalanceSlot other in ActiveSlots)
        {
            if (other == this) continue;
            // 다른 풍선이 꽂힌 칸은 후보 제외
            if (other.Current != null && other.Current.transform != balloon) continue;

            float otherDistance = (other.transform.position - balloonPosition).sqrMagnitude;
            // 같은 거리일 때 한쪽만 선택되도록 인스턴스 ID 비교
            if (otherDistance < myDistance || (Mathf.Approximately(otherDistance, myDistance) && other.GetInstanceID() < GetInstanceID())) return false;
        }

        return true;
    }
}
