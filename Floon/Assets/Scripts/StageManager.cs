using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables; // XRGrabInteractable, IXRSelectInteractable
using UnityEngine.XR.Interaction.Toolkit.Interactors;   // XRSocketInteractor, IXRSelectInteractor

// 스테이지 목록을 들고 있다가, 스테이지를 불러올 때
// 풍선 정리 → 판 원위치 → 칸 열기/닫기 → 풍선 생성 → 목표 합 설정을 한 번에 처리하고,
// 회수 연출이 끝나면 다음 스테이지로 넘어간다
public class StageManager : MonoBehaviour
{
    [Header("스테이지")]
    [SerializeField] private StageData[] stages;
    [SerializeField] private int startStage = 0;          // 0 = 스테이지 1
    [SerializeField] private float nextStageDelay = 1.5f; // 회수 연출 후 다음 스테이지까지 (초)

    [Header("연결")]
    [SerializeField] private BalancePuzzle puzzle;
    [SerializeField] private BoardGrid boardGrid;         // Board/Cells
    [SerializeField] private ClearSequence clearSequence;
    [SerializeField] private Transform leftArea;
    [SerializeField] private Transform rightArea;
    [SerializeField] private Balloon balloonPrefab;       // Prefabs/Balloon

    [Header("풍선 색")]
    [SerializeField] private Material lift1Material;      // 1: 흰색
    [SerializeField] private Material lift2Material;      // 2: 민트
    [SerializeField] private Material lift3PlusMaterial;  // 3 이상: 라임

    [Header("풍선 배치 간격 (m)")]
    [SerializeField] private float spacingX = 0.13f;      // 구역 안에서 바깥쪽으로
    [SerializeField] private float spacingY = 0.13f;      // 위로
    [SerializeField] private float depthOffset = 0.08f;   // 두 번째 열을 살짝 뒤로

    [Header("UI")]
    [SerializeField] private TMP_Text stageText;          // ControlPanel의 스테이지 표시

    private readonly List<Balloon> spawned = new List<Balloon>();
    private int currentIndex = -1;

    private void OnEnable()
    {
        clearSequence.Completed += OnStageCleared;
    }

    private void OnDisable()
    {
        clearSequence.Completed -= OnStageCleared;
    }

    private void Start()
    {
        LoadStage(startStage);
    }

    public void LoadStage(int index)
    {
        if (stages == null || stages.Length == 0) return;

        StopAllCoroutines();                                // 대기 중인 "다음 스테이지"가 있으면 취소
        currentIndex = Mathf.Clamp(index, 0, stages.Length - 1);
        StageData stage = stages[currentIndex];

        ClearBalloons();                                    // ① 이전 풍선 정리 (소켓에서도 빠짐)
        clearSequence.ResetBoard();                         // ② 판 원위치
        boardGrid.ApplyStage(stage.openCells);              // ③ 칸 열기/닫기
        SpawnBalloons(stage.balloonLifts);                  // ④ 풍선 생성
        puzzle.SetRequiredLift(stage.RequiredLift);         // ⑤ 목표 합

        if (stageText != null)
        {
            stageText.text = $"{stage.stageName} ({currentIndex + 1}/{stages.Length})";
        }
    }

    // ControlPanel 버튼에서 호출
    public void NextStage() => LoadStage(currentIndex + 1);
    public void PreviousStage() => LoadStage(currentIndex - 1);

    // 꽂혀 있거나 잡혀 있는 풍선을 모두 놓게 해서 제자리로 돌려보낸다 (되돌리기 버튼)
    public void ResetBalloons()
    {
        foreach (Balloon balloon in spawned)
        {
            if (balloon == null) continue; // 이미 파괴된 풍선은 건너뜀
            XRGrabInteractable grab = balloon.GetComponent<XRGrabInteractable>();
            if (grab.isSelected)
            {
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            }
        }
    }

    private void OnStageCleared()
    {
        StartCoroutine(GoNextAfterDelay());
    }

    private IEnumerator GoNextAfterDelay()
    {
        yield return new WaitForSeconds(nextStageDelay);

        // 기다리는 동안 풍선을 뽑아 균형이 깨졌으면 넘어가지 않는다
        if (!puzzle.IsSolved) yield break;

        if (currentIndex < stages.Length - 1)
        {
            NextStage();
        }
        else if (stageText != null)
        {
            stageText.text = "모든 화물 회수 완료!";
        }
    }

    private void ClearBalloons()
    {
        foreach (Balloon balloon in spawned)
        {
            if (balloon == null) continue;
            balloon.gameObject.SetActive(false); // 끄는 순간 소켓·손에서 바로 빠진다
            Destroy(balloon.gameObject);
        }

        spawned.Clear();
    }

    private void SpawnBalloons(int[] lifts)
    {
        int leftCount = 0;
        int rightCount = 0;

        for (int i = 0; i < lifts.Length; i++)
        {
            bool toLeft = i % 2 == 0;                  // 왼쪽, 오른쪽 번갈아
            Transform area = toLeft ? leftArea : rightArea;
            int order = toLeft ? leftCount++ : rightCount++;
            float outward = toLeft ? -1f : 1f;         // 판에서 멀어지는 방향

            int column = order % 2;                    // 0: 안쪽 열, 1: 바깥쪽 열
            int row = order / 2;                       // 위로 쌓이는 줄
            Vector3 local = new Vector3(outward * column * spacingX, row * spacingY, column * depthOffset);
            Vector3 position = area.TransformPoint(local);

            Balloon balloon = Instantiate(balloonPrefab, position, area.rotation, area);
            balloon.name = $"Balloon_{lifts[i]}_{i}";
            balloon.SetLift(lifts[i]);
            balloon.SetMaterial(MaterialFor(lifts[i]));
            balloon.GetComponent<BalloonFloat>().SetHome(position, area.rotation);
            spawned.Add(balloon);
        }
    }

    private Material MaterialFor(int lift)
    {
        if (lift == 1) return lift1Material;
        if (lift == 2) return lift2Material;
        return lift3PlusMaterial;
    }

    // 테스트용: 실행 중 인스펙터 ⋮ 메뉴에서 현재 스테이지의 정답을 자동으로 꽂는다
    [ContextMenu("정답 채우기 (테스트용)")]
    private void FillSolution()
    {
        if (!Application.isPlaying || currentIndex < 0) return;

        LoadStage(currentIndex); // 새로 시작해서 모든 소켓을 비운다
        StageData stage = stages[currentIndex];
        List<Balloon> remaining = new List<Balloon>(spawned);

        foreach (StageData.Placement placement in stage.solution)
        {
            Balloon balloon = remaining.Find(b => b.Lift == placement.lift);
            BalanceSlot slot = boardGrid.FindSlot(placement.cell);
            if (balloon == null || slot == null)
            {
                Debug.LogWarning($"정답 채우기 실패: 칸 {placement.cell}, 부력 {placement.lift}");
                continue;
            }

            remaining.Remove(balloon);
            XRGrabInteractable grab = balloon.GetComponent<XRGrabInteractable>();
            XRSocketInteractor socket = slot.GetComponent<XRSocketInteractor>();
            grab.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)grab);
        }
    }
}