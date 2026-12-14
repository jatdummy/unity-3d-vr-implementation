using System;
using System.Collections;
using UnityEngine;

// 균형이 완성되면 잠깐 뒤 판(화물)을 위로 띄워 올리는 회수 연출을 하고,
// 연출이 끝나면 Completed 이벤트로 알린다 (8단계에서 다음 스테이지로 넘어갈 때 사용)
public class ClearSequence : MonoBehaviour
{
    [SerializeField] private BalancePuzzle puzzle;
    [SerializeField] private Transform board;             // 떠오를 대상 (PuzzleRoot/Board)
    [SerializeField] private float startDelay = 0.6f;     // 균형이 맞은 뒤 잠깐 보여 주는 시간 (초)
    [SerializeField] private float riseHeight = 0.35f;    // 떠오르는 높이 (m)
    [SerializeField] private float riseDuration = 1.6f;   // 떠오르는 시간 (초)
    [SerializeField] private AudioSource clearSound;      // 없으면 비워 둠
    [SerializeField] private ParticleSystem clearEffect;  // 없으면 비워 둠
    [SerializeField] private GameObject clearLabel;       // "회수 성공!" 텍스트

    public event Action Completed;

    private Vector3 boardStartPosition;
    private Coroutine routine;
    private bool hasRisen;                                // 다 떠오른 상태인지

    private void Awake()
    {
        boardStartPosition = board.localPosition;
        if (clearLabel != null) clearLabel.SetActive(false);
    }

    private void OnEnable()
    {
        puzzle.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        puzzle.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged()
    {
        if (puzzle.IsSolved)
        {
            if (routine == null && !hasRisen) routine = StartCoroutine(PlayClear());
        }
        else if (routine == null && hasRisen)
        {
            ResetBoard(); // 회수가 끝난 뒤 풍선을 빼면 판을 내린다
        }
    }

    private IEnumerator PlayClear()
    {
        yield return new WaitForSeconds(startDelay);

        if (!puzzle.IsSolved) // 기다리는 사이 풍선을 빼면 취소
        {
            routine = null;
            yield break;
        }

        if (clearSound != null) clearSound.Play();
        if (clearEffect != null) clearEffect.Play();
        if (clearLabel != null) clearLabel.SetActive(true);

        Vector3 from = boardStartPosition;
        Vector3 to = boardStartPosition + Vector3.up * riseHeight;
        float elapsed = 0f;

        while (elapsed < riseDuration)
        {
            if (!puzzle.IsSolved) // 떠오르는 도중에 풍선을 빼면 취소하고 원위치
            {
                routine = null;
                ResetBoard();
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / riseDuration); // 천천히 출발, 천천히 멈춤
            board.localPosition = Vector3.Lerp(from, to, t);
            yield return null;
        }

        routine = null;
        hasRisen = true;
        Completed?.Invoke();
    }

    // 8단계에서 새 스테이지를 시작할 때 판을 제자리로 돌려놓는다
    public void ResetBoard()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        board.localPosition = boardStartPosition;
        hasRisen = false;
        if (clearLabel != null) clearLabel.SetActive(false);
    }
}