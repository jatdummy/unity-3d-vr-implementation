using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 잡은 손의 트리거를 당기면 총알을 쏘는 총
[RequireComponent(typeof(XRGrabInteractable))]
public class Gun : MonoBehaviour
{
    [Header("발사")]
    [SerializeField] private Bullet _bulletPrefab;
    // 총알이 나오는 위치와 방향
    [SerializeField] private Transform _muzzle;
    // 총알 속도(초당 거리)
    [SerializeField, Min(0f)] private float _bulletSpeed = 20f;
    // 다음 발사까지의 최소 간격(초)
    [SerializeField, Min(0f)] private float _fireInterval = 0.2f;

    [Header("진동")]
    [SerializeField, Range(0f, 1f)] private float _hapticStrength = 0.5f;
    [SerializeField, Min(0f)] private float _hapticDuration = 0.1f;

    private XRGrabInteractable _grabInteractable;
    private float _nextFireTime;

    private void Awake() => _grabInteractable = GetComponent<XRGrabInteractable>();

    private void OnEnable() => _grabInteractable.activated.AddListener(HandleActivated);

    private void OnDisable() => _grabInteractable.activated.RemoveListener(HandleActivated);

    private void HandleActivated(ActivateEventArgs args)
    {
        if (Time.time < _nextFireTime) return;

        _nextFireTime = Time.time + _fireInterval;
        Fire();
        PlayHaptic(args);
    }

    private void Fire()
    {
        Bullet bullet = Instantiate(_bulletPrefab, _muzzle.position, _muzzle.rotation);

        // 총알이 나오자마자 총에 부딪혀 사라지지 않게 충돌을 무시
        if (bullet.TryGetComponent(out Collider bulletCollider))
        {
            foreach (Collider gunCollider in _grabInteractable.colliders)
            {
                Physics.IgnoreCollision(bulletCollider, gunCollider);
            }
        }
        bullet.Launch(_muzzle.forward * _bulletSpeed);
    }

    // 총을 잡고 있는 쪽 컨트롤러만 진동
    private void PlayHaptic(ActivateEventArgs args)
    {
        if (args.interactorObject is XRBaseInputInteractor interactor)
        {
            interactor.SendHapticImpulse(_hapticStrength, _hapticDuration);
        }
    }
}