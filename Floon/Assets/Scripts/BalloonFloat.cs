using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 아무도 잡지 않은 풍선은 제자리에서 둥실거리고,
// 칸이 아닌 곳에 놓이면 처음 자리(home)로 천천히 돌아간다

[RequireComponent(typeof(XRGrabInteractable))]
public class BalloonFloat : MonoBehaviour
{
    [Header("부력 효과")]
    [SerializeField] private Transform body;            // 흔들 겉모습 (Body)
    [SerializeField] private float bobHeight = 0.01f;   // 위아래로 흔들리는 폭 (m)
    [SerializeField] private float bobSpeed = 1.3f;     // 흔들리는 빠르기

    [Header("제자리로 돌아가기")]
    [SerializeField] private float returnDelay = 0.2f;  // 놓은 뒤 소켓에 꽂혔는지 기다리는 시간 (초)
    [SerializeField] private float returnSpeed = 1.5f;  // 돌아가는 속도 (m/s)

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float phase;
    private Coroutine returnRoutine;
    private InteractionLayerMask originalLayers;   // 프리팹에 설정된 레이어 (Default + Balloon)
    private InteractionLayerMask returningLayers;  // 돌아가는 동안 쓸 레이어 (Default만)

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
        phase = Random.Range(0f, Mathf.PI * 2f);        // 풍선마다 흔들리는 타이밍을 다르게
        originalLayers = grab.interactionLayers;
        returningLayers = InteractionLayerMask.GetMask("Default"); // 손으로는 잡히지만 소켓(Balloon 전용)은 무시
    }

    private void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    private void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);

        if (returnRoutine != null)
        {
            returnRoutine = null;
            grab.interactionLayers = originalLayers;
        }
    }

    private void Update()
    {
        if (body == null) return;

        // 손이나 소켓에 잡혀 있거나 돌아가는 중에는 흔들지 않음
        bool isIdle = !grab.isSelected && returnRoutine == null;
        float y = isIdle ? Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight : 0f;
        body.localPosition = new Vector3(0f, y, 0f);
    }

    // 8단계에서 풍선을 생성한 위치를 새 home으로 정할 때 사용
    public void SetHome(Vector3 position, Quaternion rotation)
    {
        homePosition = position;
        homeRotation = rotation;
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        // 돌아가는 도중에 다시 잡으면 돌아가기를 멈춤
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
            grab.interactionLayers = originalLayers;   // 돌아가다 다시 잡히면 소켓에 꽂을 수 있게 복구
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        // 풍선을 끄는 중(SetActive(false))에도 놓기 이벤트가 오는데, 이때 isActiveAndEnabled는 아직 true라서
        // 게임 오브젝트가 실제로 켜져 있는지도 함께 확인한다
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;

        returnRoutine = StartCoroutine(ReturnHomeIfLoose());
    }

    private IEnumerator ReturnHomeIfLoose()
    {
        // 손을 놓은 바로 다음에 소켓이 풍선을 잡을 수 있으므로 잠깐 기다림
        yield return new WaitForSeconds(returnDelay);

        if (grab.isSelected)    // 그 사이 소켓(또는 다른 손)에 잡혔으면 돌아가지 않음
        {
            returnRoutine = null;
            yield break;
        }

        rb.linearVelocity = Vector3.zero;
        grab.interactionLayers = returningLayers;      // 돌아가는 길에 소켓에 걸리지 않게
        rb.angularVelocity = Vector3.zero;

        while (Vector3.Distance(rb.position, homePosition) > 0.002f)
        {
            Vector3 next = Vector3.MoveTowards(rb.position, homePosition, returnSpeed * Time.fixedDeltaTime);
            rb.MovePosition(next);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, homeRotation, 360f * Time.fixedDeltaTime));
            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(homePosition);
        rb.MoveRotation(homeRotation);
        grab.interactionLayers = originalLayers; // 집에 도착하면 다시 소켓에 꽂을 수 있게 복구
        returnRoutine = null;
    }
}