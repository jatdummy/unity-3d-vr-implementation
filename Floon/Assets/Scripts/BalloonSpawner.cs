using System.Collections.Generic;
using UnityEngine;

// 스테이지 풍선의 생성·배치·색 지정과 정리
public class BalloonSpawner : MonoBehaviour
{
    [Header("생성 구역")]
    // 왼쪽 풍선 생성 구역
    [SerializeField] private Transform _leftArea;

    // 오른쪽 풍선 생성 구역
    [SerializeField] private Transform _rightArea;

    [SerializeField] private Balloon _balloonPrefab;
    [SerializeField] private Material _lift1Material;
    [SerializeField] private Material _lift2Material;
    [SerializeField] private Material _lift3PlusMaterial;

    [Header("풍선 배치 간격")]
    // 바깥쪽 열 간격
    [SerializeField] private float _spacingX = 0.13f;

    // 위로 쌓이는 줄 간격
    [SerializeField] private float _spacingY = 0.13f;

    // 바깥쪽 열을 뒤로 물리는 거리
    [SerializeField] private float _depthOffset = 0.08f;

    private readonly List<Balloon> _balloons = new();

    // 지금 스테이지에 생성된 풍선 목록
    public IReadOnlyList<Balloon> Balloons => _balloons;

    // 좌우 구역에 번갈아 2열로 풍선 생성
    public void Spawn(int[] lifts)
    {
        int leftCount = 0;
        int rightCount = 0;

        for (int i = 0; i < lifts.Length; i++)
        {
            bool isLeft = i % 2 == 0;
            Transform area = isLeft ? _leftArea : _rightArea;
            int order = isLeft ? leftCount++ : rightCount++;
            // 판에서 멀어지는 방향
            float outward = isLeft ? -1f : 1f;

            // 0: 안쪽 열, 1: 바깥쪽 열
            int column = order % 2;
            int row = order / 2;
            var local = new Vector3(outward * column * _spacingX, row * _spacingY, column * _depthOffset);
            Vector3 position = area.TransformPoint(local);

            Balloon balloon = Instantiate(_balloonPrefab, position, area.rotation, area);
            balloon.name = $"Balloon_{lifts[i]}_{i}";
            balloon.SetLift(lifts[i]);
            balloon.SetMaterial(GetLiftMaterial(lifts[i]));
            balloon.GetComponent<BalloonFloat>().SetHome(position, area.rotation);
            _balloons.Add(balloon);
        }
    }

    // 생성한 풍선 모두 제거
    public void Clear()
    {
        foreach (Balloon balloon in _balloons)
        {
            if (balloon == null) continue;
            // 끄는 순간 소켓·손에서 즉시 해제 (Destroy는 프레임 끝에 처리)
            balloon.gameObject.SetActive(false);
            Destroy(balloon.gameObject);
        }

        _balloons.Clear();
    }

    // 꽂히거나 잡힌 풍선 전체 제자리 복귀
    public void ReturnAllHome()
    {
        foreach (Balloon balloon in _balloons)
        {
            if (balloon == null) continue;
            balloon.GetComponent<BalloonFloat>().ReturnHome();
        }
    }

    // 부력 숫자에 맞는 풍선 머티리얼 선택
    private Material GetLiftMaterial(int lift)
    {
        if (lift == 1) return _lift1Material;
        if (lift == 2) return _lift2Material;
        return _lift3PlusMaterial;
    }
}
