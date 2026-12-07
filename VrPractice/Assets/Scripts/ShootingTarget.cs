using System.Collections;
using UnityEngine;

// 총알에 맞으면 사라졌다가 잠시 뒤 다시 나타나는 과녁
public class ShootingTarget : MonoBehaviour
{
    // 다시 나타나기까지의 시간(초)
    [SerializeField, Min(0f)] private float _respawnDelay = 2f;

    private Renderer _renderer;
    private Collider _collider;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();
    }

    public void Hit()
    {
        // 이미 맞아서 사라진 상태면 무시
        if (!_collider.enabled) return;

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        SetVisible(false);
        yield return new WaitForSeconds(_respawnDelay);
        SetVisible(true);
    }

    private void SetVisible(bool isVisible)
    {
        _renderer.enabled = isVisible;
        _collider.enabled = isVisible;
    }
}