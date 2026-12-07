using UnityEngine;

// 앞으로 날아가다가 무언가에 부딪히면 사라지는 총알
[RequireComponent(typeof(Rigidbody))]
public class Bullet : MonoBehaviour
{
    // 아무것도 맞히지 못했을 때 사라지기까지의 시간
    [SerializeField, Min(0.1f)] private float _lifeTime = 2f;

    private Rigidbody _rigidbody;

    private void Awake() => _rigidbody = GetComponent<Rigidbody>();

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out ShootingTarget target))
        {
            target.Hit();
        }

        Destroy(gameObject);
    }

    // 총이 총알을 만든 직후 호출
    public void Launch(Vector3 velocity)
    {
        _rigidbody.linearVelocity = velocity;
        Destroy(gameObject, _lifeTime);
    }
}