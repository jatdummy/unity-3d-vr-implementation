using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 풍선을 꽂는 칸 하나. 자기 격자 좌표와 지금 꽂힌 풍선을 기억하고,
// 풍선이 꽂히거나 빠질 때 Changed 이벤트로 알린다
[RequireComponent(typeof(XRSocketInteractor))]
public class BalanceSlot : MonoBehaviour
{
    [SerializeField] private Vector2Int gridPos;     // 이 칸의 격자 좌표
    [SerializeField] private AudioSource insertSound;  // 꽂힐 때 소리 

    public Vector2Int GridPos => gridPos;
    public void SetGridPos(Vector2Int value)
    {
        gridPos = value;
    }
    public Balloon Current { get; private set; }     // 꽂힌 풍선 (없으면 null)

    //  BalancePuzzle이 구독해서 다시 계산하는 데 사용
    public event Action<BalanceSlot> Changed;

    private XRSocketInteractor socket;

    private void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
    }

    private void OnEnable()
    {
        socket.selectEntered.AddListener(OnBalloonInserted);
        socket.selectExited.AddListener(OnBalloonRemoved);
    }

    private void OnDisable()
    {
        socket.selectEntered.RemoveListener(OnBalloonInserted);
        socket.selectExited.RemoveListener(OnBalloonRemoved);
    }

    private void OnBalloonInserted(SelectEnterEventArgs args)
    {
        Current = args.interactableObject.transform.GetComponent<Balloon>();
        int lift = Current != null ? Current.Lift : 0;
        GameLog.Info($"[BalanceSlot] {gridPos} 칸에 부력 {lift} 풍선이 꽂힘");
        if (insertSound != null) insertSound.Play();
        Changed?.Invoke(this);
    }

    private void OnBalloonRemoved(SelectExitEventArgs args)
    {
        GameLog.Info($"[BalanceSlot] {gridPos} 칸에서 풍선이 빠짐");
        Current = null;
        Changed?.Invoke(this);
    }
}