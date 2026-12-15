using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 스테이지 불러오기와 클리어 후 다음 스테이지 진행
public class StageManager : MonoBehaviour
{
    [Header("스테이지")]
    // 진행 순서대로의 스테이지 목록
    [SerializeField] private StageData[] _stages;

    // 시작 스테이지 번호 (0부터)
    [SerializeField] private int _startStage = 0;

    // 회수 연출 후 다음 스테이지까지 대기 시간(초)
    [SerializeField] private float _nextStageDelay = 1.5f;

    [Header("연결")]
    // 균형 판정
    [SerializeField] private BalancePuzzle _puzzle;

    // 칸 배치(Board/Cells)
    [SerializeField] private BoardGrid _boardGrid;

    // 회수 연출
    [SerializeField] private ClearSequence _clearSequence;

    // 풍선 생성·정리
    [SerializeField] private BalloonSpawner _balloonSpawner;

    [Header("UI")]
    // 스테이지 이름 표시 텍스트(ControlPanel)
    [SerializeField] private TMP_Text _stageText;

    [Header("마지막 연출")]
    // 모든 스테이지 완료 효과 (없으면 비워 둠)
    [SerializeField] private ParticleSystem _finalEffect;

    // 모든 스테이지 완료 소리 (없으면 비워 둠)
    [SerializeField] private AudioSource _finalSound;

    private int _currentIndex = -1;

    private void OnEnable()
    {
        _clearSequence.OnCompleted += HandleCompleted;
    }

    private void Start() => LoadStage(_startStage);

    private void OnDisable()
    {
        _clearSequence.OnCompleted -= HandleCompleted;
    }

    // 스테이지 불러오기 (풍선 정리 → 판 원위치 → 칸 열기·닫기 → 풍선 생성 → 목표 합)
    public void LoadStage(int index)
    {
        if (_stages == null || _stages.Length == 0) return;

        // 대기 중인 다음 스테이지 진행 취소
        StopAllCoroutines();
        _currentIndex = Mathf.Clamp(index, 0, _stages.Length - 1);
        StageData stage = _stages[_currentIndex];

        _balloonSpawner.Clear();
        _clearSequence.ResetBoard();
        _boardGrid.ApplyStage(stage.OpenCells);
        _balloonSpawner.Spawn(stage.BalloonLifts);
        _puzzle.SetRequiredLift(stage.RequiredLift);

        if (_stageText != null)
        {
            _stageText.text = $"{stage.StageName} ({_currentIndex + 1}/{_stages.Length})";
        }
    }

    // 다음 스테이지 불러오기
    public void NextStage() => LoadStage(_currentIndex + 1);

    // 이전 스테이지 불러오기
    public void PreviousStage() => LoadStage(_currentIndex - 1);

    // 꽂히거나 잡힌 풍선 전체 제자리 복귀
    public void ResetBalloons() => _balloonSpawner.ReturnAllHome();

    // 회수 연출 완료 시 다음 스테이지 진행 예약
    private void HandleCompleted() => StartCoroutine(GoNextAfterDelay());

    // 대기 후 다음 스테이지 진행 또는 마지막 연출
    private IEnumerator GoNextAfterDelay()
    {
        yield return new WaitForSeconds(_nextStageDelay);

        // 대기 중 풍선을 빼서 균형이 깨지면 진행 취소
        if (!_puzzle.IsSolved) yield break;

        if (_currentIndex < _stages.Length - 1)
        {
            NextStage();
        }
        else
        {
            if (_stageText != null) _stageText.text = "모든 화물 회수 완료!";
            if (_finalEffect != null) _finalEffect.Play();
            if (_finalSound != null) _finalSound.Play();
        }
    }

    // 현재 스테이지 정답 자동 배치 (테스트용, 실행 중 Inspector 메뉴)
    [ContextMenu("정답 채우기 (테스트용)")]
    private void FillSolution()
    {
        if (!Application.isPlaying || _currentIndex < 0) return;

        // 모든 소켓을 비운 상태에서 시작
        LoadStage(_currentIndex);
        StageData stage = _stages[_currentIndex];
        var remaining = new List<Balloon>(_balloonSpawner.Balloons);

        foreach (StageData.Placement placement in stage.Solution)
        {
            Balloon balloon = remaining.Find(b => b.Lift == placement.Lift);
            BalanceSlot slot = _boardGrid.FindSlot(placement.Cell);
            if (balloon == null || slot == null)
            {
                Debug.LogWarning($"정답 채우기 실패: 칸 {placement.Cell}, 부력 {placement.Lift}");
                continue;
            }

            remaining.Remove(balloon);
            // 가장 가까운 칸만 받는 소켓 필터를 통과하도록 목표 칸 위치로 먼저 이동
            balloon.transform.position = slot.transform.position;
            XRGrabInteractable grab = balloon.GetComponent<XRGrabInteractable>();
            XRSocketInteractor socket = slot.GetComponent<XRSocketInteractor>();
            grab.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)grab);
        }
    }
}
