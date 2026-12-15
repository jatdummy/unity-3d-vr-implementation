using UnityEngine;

// 토크에 따른 판 기울기 연출
public class BoardTilt : MonoBehaviour
{
    // 상태를 읽을 균형 판정
    [SerializeField] private BalancePuzzle _puzzle;

    // 기울일 판
    [SerializeField] private Transform _board;

    // 토크 1당 기울기(도)
    [SerializeField] private float _degreesPerTorque = 2.5f;

    // 최대 기울기(도)
    [SerializeField] private float _maxTilt = 12f;

    // 목표 각도를 따라가는 빠르기
    [SerializeField] private float _tiltSpeed = 3f;

    private Quaternion _targetRotation = Quaternion.identity;

    private void OnEnable()
    {
        _puzzle.OnStateChanged += HandleStateChanged;
    }

    private void Update()
    {
        // 프레임 속도와 무관한 지수 보간
        float blend = 1f - Mathf.Exp(-_tiltSpeed * Time.deltaTime);
        _board.localRotation = Quaternion.Slerp(_board.localRotation, _targetRotation, blend);
    }

    private void OnDisable()
    {
        _puzzle.OnStateChanged -= HandleStateChanged;
    }

    // 토크를 목표 기울기로 변환 (토크 y는 X축, 토크 x는 Z축 회전)
    private void HandleStateChanged()
    {
        Vector2Int torque = _puzzle.Torque;

        float tiltX = Mathf.Clamp(torque.y * _degreesPerTorque, -_maxTilt, _maxTilt);
        float tiltZ = Mathf.Clamp(torque.x * _degreesPerTorque, -_maxTilt, _maxTilt);
        _targetRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
    }
}
