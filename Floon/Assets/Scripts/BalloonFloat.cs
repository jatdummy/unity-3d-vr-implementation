using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 풍선의 둥실거림과 놓였을 때의 제자리 복귀
[RequireComponent(typeof(XRGrabInteractable))]
public class BalloonFloat : MonoBehaviour
{
    // 제자리 도착 판정 거리(m)
    private const float ArriveDistance = 0.002f;

    // 복귀 중 회전 속도(초당 각도)
    private const float ReturnTurnSpeed = 360f;

    [Header("부력 효과")]
    // 흔들 겉모습(Body)
    [SerializeField] private Transform _body;

    // 위아래 흔들림 폭(m)
    [SerializeField] private float _bobHeight = 0.01f;

    // 흔들림 빠르기
    [SerializeField] private float _bobSpeed = 1.3f;

    [Header("제자리로 돌아가기")]
    // 놓은 뒤 소켓에 꽂혔는지 기다리는 시간(초)
    [SerializeField] private float _returnDelay = 0.2f;

    // 돌아가는 속도(m/s)
    [SerializeField] private float _returnSpeed = 1.5f;

    private XRGrabInteractable _grab;
    private Rigidbody _rigidbody;
    private Vector3 _homePosition;
    private Quaternion _homeRotation;
    private float _phase;
    private Coroutine _returnRoutine;

    // 프리팹에 설정된 레이어(Default + Balloon)
    private InteractionLayerMask _originalLayers;

    // 복귀 중 레이어(Default만, 소켓 무시)
    private InteractionLayerMask _returningLayers;

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _rigidbody = GetComponent<Rigidbody>();
        _homePosition = transform.position;
        _homeRotation = transform.rotation;
        // 풍선마다 다른 흔들림 타이밍
        _phase = Random.Range(0f, Mathf.PI * 2f);
        _originalLayers = _grab.interactionLayers;
        _returningLayers = InteractionLayerMask.GetMask("Default");
    }

    private void OnEnable()
    {
        _grab.selectEntered.AddListener(HandleSelectEntered);
        _grab.selectExited.AddListener(HandleSelectExited);
    }

    private void Update()
    {
        if (_body == null) return;

        // 잡혀 있거나 복귀 중에는 흔들림 정지
        bool isIdle = !_grab.isSelected && _returnRoutine == null;
        float y = isIdle ? Mathf.Sin(Time.time * _bobSpeed + _phase) * _bobHeight : 0f;
        _body.localPosition = new Vector3(0f, y, 0f);
    }

    private void OnDisable()
    {
        _grab.selectEntered.RemoveListener(HandleSelectEntered);
        _grab.selectExited.RemoveListener(HandleSelectExited);

        // 복귀 도중 꺼질 때 레이어 복구
        if (_returnRoutine != null)
        {
            _returnRoutine = null;
            _grab.interactionLayers = _originalLayers;
        }
    }

    // 생성 위치를 제자리로 지정
    public void SetHome(Vector3 position, Quaternion rotation)
    {
        _homePosition = position;
        _homeRotation = rotation;
    }

    // 꽂히거나 잡힌 풍선을 빼서 제자리로 복귀 (되돌리기 버튼용)
    public void ReturnHome()
    {
        if (!_grab.isSelected) return;

        // 소켓은 재사용 대기를 hover에만 적용하므로, 소켓 레이어를 먼저 빼서 같은 소켓의 즉시 재선택 방지
        _grab.interactionLayers = _returningLayers;
        _grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)_grab);
    }

    // 복귀 도중 다시 잡히면 복귀 중단과 레이어 복구
    private void HandleSelectEntered(SelectEnterEventArgs args)
    {
        if (_returnRoutine != null)
        {
            StopCoroutine(_returnRoutine);
            _returnRoutine = null;
            _grab.interactionLayers = _originalLayers;
        }
    }

    // 놓였을 때 제자리 복귀 시작
    private void HandleSelectExited(SelectExitEventArgs args)
    {
        // 비활성화 도중에도 놓기 이벤트가 오고 이때 isActiveAndEnabled가 아직 true라서 실제 활성 상태까지 확인
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;

        _returnRoutine = StartCoroutine(ReturnHomeIfLoose());
    }

    // 잠시 기다린 뒤 아무도 잡지 않았으면 제자리로 이동
    private IEnumerator ReturnHomeIfLoose()
    {
        // 놓은 직후 소켓이 잡을 시간 확보
        yield return new WaitForSeconds(_returnDelay);

        if (_grab.isSelected)
        {
            _returnRoutine = null;
            yield break;
        }

        _rigidbody.linearVelocity = Vector3.zero;
        // 복귀 중 다른 소켓에 걸리지 않도록 레이어 변경
        _grab.interactionLayers = _returningLayers;
        _rigidbody.angularVelocity = Vector3.zero;

        while (Vector3.Distance(_rigidbody.position, _homePosition) > ArriveDistance)
        {
            Vector3 next = Vector3.MoveTowards(_rigidbody.position, _homePosition, _returnSpeed * Time.fixedDeltaTime);
            _rigidbody.MovePosition(next);
            _rigidbody.MoveRotation(Quaternion.RotateTowards(_rigidbody.rotation, _homeRotation, ReturnTurnSpeed * Time.fixedDeltaTime));
            yield return new WaitForFixedUpdate();
        }

        _rigidbody.MovePosition(_homePosition);
        _rigidbody.MoveRotation(_homeRotation);
        // 도착 후 다시 소켓에 꽂을 수 있도록 레이어 복구
        _grab.interactionLayers = _originalLayers;
        _returnRoutine = null;
    }
}
