using System;
using System.Collections;
using UnityEngine;

// 균형 완성 시 판이 떠오르는 회수 연출과 완료 알림
public class ClearSequence : MonoBehaviour
{
    // 상태를 읽을 균형 판정
    [SerializeField] private BalancePuzzle _puzzle;

    // 떠오를 판
    [SerializeField] private Transform _board;

    // 균형 완성 후 잠시 보여 주는 시간
    [SerializeField] private float _startDelay = 0.6f;

    // 떠오르는 높이(m)
    [SerializeField] private float _riseHeight = 0.35f;

    // 떠오르는 시간(초)
    [SerializeField] private float _riseDuration = 1.6f;

    // 균형이 깨졌을 때 내려오는 시간
    [SerializeField] private float _lowerDuration = 0.8f;

    // 회수 효과음
    [SerializeField] private AudioSource _clearSound;

    // 회수 파티클
    [SerializeField] private ParticleSystem _clearEffect;

    // 텍스트
    [SerializeField] private GameObject _clearLabel;

    private Vector3 _boardStartPosition;
    private Coroutine _routine;

    // 다 떠오른 상태 여부
    private bool _hasRisen;

    // 회수 연출 완료 알림
    public event Action OnCompleted;

    private void Awake()
    {
        _boardStartPosition = _board.localPosition;
        if (_clearLabel != null) _clearLabel.SetActive(false);
    }

    private void OnEnable()
    {
        _puzzle.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _puzzle.OnStateChanged -= HandleStateChanged;

        // 꺼지면 코루틴도 멈추므로 다시 켰을 때 연출이 시작되도록 핸들 정리
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    // 판 즉시 원위치 (새 스테이지 시작용)
    public void ResetBoard()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        _board.localPosition = _boardStartPosition;
        _hasRisen = false;
        if (_clearLabel != null) _clearLabel.SetActive(false);
    }

    // 균형 완성 시 회수 시작, 회수 후 균형이 깨지면 하강
    private void HandleStateChanged()
    {
        if (_puzzle.IsSolved)
        {
            if (_routine == null && !_hasRisen) _routine = StartCoroutine(PlayClear());
        }
        else if (_routine == null && _hasRisen)
        {
            _routine = StartCoroutine(LowerBoard());
        }
    }

    // 잠시 기다린 뒤 효과 재생과 판 상승, 완료 알림
    private IEnumerator PlayClear()
    {
        yield return new WaitForSeconds(_startDelay);

        // 기다리는 사이 균형이 깨지면 취소
        if (!_puzzle.IsSolved)
        {
            _routine = null;
            yield break;
        }

        if (_clearSound != null) _clearSound.Play();
        if (_clearEffect != null) _clearEffect.Play();
        if (_clearLabel != null) _clearLabel.SetActive(true);

        Vector3 from = _boardStartPosition;
        Vector3 to = _boardStartPosition + Vector3.up * _riseHeight;
        float elapsed = 0f;

        while (elapsed < _riseDuration)
        {
            // 떠오르는 도중 균형이 깨지면 현재 높이에서 하강
            if (!_puzzle.IsSolved)
            {
                _routine = StartCoroutine(LowerBoard());
                yield break;
            }

            elapsed += Time.deltaTime;
            // 천천히 출발, 천천히 멈춤
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / _riseDuration);
            _board.localPosition = Vector3.Lerp(from, to, progress);
            yield return null;
        }

        _routine = null;
        _hasRisen = true;
        OnCompleted?.Invoke();
    }

    // 판을 현재 높이에서 제자리까지 하강
    private IEnumerator LowerBoard()
    {
        if (_clearLabel != null) _clearLabel.SetActive(false);

        Vector3 from = _board.localPosition;
        float elapsed = 0f;

        while (elapsed < _lowerDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / _lowerDuration);
            _board.localPosition = Vector3.Lerp(from, _boardStartPosition, progress);
            yield return null;
        }

        _board.localPosition = _boardStartPosition;
        _hasRisen = false;
        _routine = null;

        // 내려오는 사이 다시 균형이 맞으면 회수 재시작
        if (_puzzle.IsSolved) _routine = StartCoroutine(PlayClear());
    }
}
