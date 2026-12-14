using UnityEngine;

public class BoardTilt : MonoBehaviour
{
    [SerializeField] private BalancePuzzle puzzle;
    [SerializeField] private Transform board;
    [SerializeField] private float degreesPerTorque = 2.5f; // 토크 1당 기울기 (각도)
    [SerializeField] private float maxTilt = 12f; // 최대 기울기
    [SerializeField] private float tiltSpeed = 3f; // 따라가는 빠르기
    private Quaternion targetRotation = Quaternion.identity;

    private void OnEnable()
    {
        puzzle.StateChanged += UpdateTarget;
    }

    private void OnDisable()
    {
        puzzle.StateChanged -= UpdateTarget;
    }

    private void UpdateTarget()
    {
        Vector2Int torque = puzzle.Torque;

        float tiltX = Mathf.Clamp(torque.y * degreesPerTorque, -maxTilt, maxTilt);
        float tiltZ = Mathf.Clamp(torque.x * degreesPerTorque, -maxTilt, maxTilt);
        targetRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-tiltSpeed * Time.deltaTime);
        board.localRotation = Quaternion.Slerp(board.localRotation, targetRotation, t);
    }
}
