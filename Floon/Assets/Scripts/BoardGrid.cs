using UnityEngine;

// 5×5 판의 칸 배치와 스테이지별 칸·소켓 상태 관리
public class BoardGrid : MonoBehaviour
{
    public const int Size = 5;

    // 칸 간격(m)
    public const float CellSize = 0.15f;

    // 칸이 놓이는 높이(m)
    public const float CellHeight = 0.015f;

    // 가운데 칸 격자 좌표
    public static readonly Vector2Int Center = new(Size / 2, Size / 2);

    // 칸 프리팹
    [SerializeField] private GameObject _cellPrefab;

    // 풍선을 꽂을 수 있는 칸 머티리얼
    [SerializeField] private Material _openMaterial;

    // 풍선을 꽂을 수 없는 칸 머티리얼
    [SerializeField] private Material _closedMaterial;

    // 소켓 부모(Board/Slots)
    [SerializeField] private Transform _slotsRoot;

    // 소켓 프리팹
    [SerializeField] private GameObject _slotPrefab;

    // 풍선이 꽂히는 높이(m)
    [SerializeField] private float _slotHeight = 0.12f;

    // Build Cells에서 미리 열어 둘 칸
    [SerializeField] private Vector2Int[] _openCells =
    {
        new(0, 2), new(1, 2), new(2, 2),
        new(3, 2), new(4, 2),
    };

    // 격자 좌표를 Board 기준 로컬 위치로 변환 (x: 왼쪽→오른쪽, y: 먼 쪽→가까운 쪽)
    public static Vector3 GetLocalPosition(Vector2Int grid, float height = 0f)
    {
        return new Vector3((grid.x - Center.x) * CellSize, height, (Center.y - grid.y) * CellSize);
    }

    // 스테이지 열린 칸에 맞춘 칸 색 변경과 소켓 켜기·끄기
    public void ApplyStage(Vector2Int[] stageOpenCells)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var grid = new Vector2Int(x, y);
                bool isOpen = System.Array.IndexOf(stageOpenCells, grid) >= 0;

                // 오브젝트 이름(Cell_x_y) 기준 검색
                Transform cell = transform.Find($"Cell_{x}_{y}");
                if (cell != null)
                {
                    cell.GetComponent<Renderer>().sharedMaterial = isOpen ? _openMaterial : _closedMaterial;
                }

                BalanceSlot slot = FindSlot(grid);
                if (slot != null)
                {
                    slot.gameObject.SetActive(isOpen);
                }
            }
        }
    }

    // 격자 좌표로 소켓 검색 (오브젝트 이름 Slot_x_y 기준, 없으면 null)
    public BalanceSlot FindSlot(Vector2Int grid)
    {
        if (_slotsRoot == null) return null;

        Transform slot = _slotsRoot.Find($"Slot_{grid.x}_{grid.y}");
        return slot != null ? slot.GetComponent<BalanceSlot>() : null;
    }

    // 기존 칸 삭제 후 25칸 재생성 (에디터 메뉴)
    [ContextMenu("Build Cells")]
    private void BuildCells()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var grid = new Vector2Int(x, y);
                GameObject cell = Instantiate(_cellPrefab, transform);
                cell.name = $"Cell_{x}_{y}";
                cell.transform.localPosition = GetLocalPosition(grid, CellHeight);

                bool isOpen = System.Array.IndexOf(_openCells, grid) >= 0;
                cell.GetComponent<Renderer>().sharedMaterial = isOpen ? _openMaterial : _closedMaterial;
            }
        }
    }

    // 기존 소켓 삭제 후 25칸 소켓 재생성 (에디터 메뉴)
    [ContextMenu("Build Slots")]
    private void BuildSlots()
    {
#if UNITY_EDITOR
        for (int i = _slotsRoot.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(_slotsRoot.GetChild(i).gameObject);
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var grid = new Vector2Int(x, y);

                // 프리팹 연결을 유지한 생성 (Slot 프리팹 수정이 25개에 모두 반영)
                GameObject slot = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(_slotPrefab, _slotsRoot);
                slot.name = $"Slot_{x}_{y}";
                slot.transform.localPosition = GetLocalPosition(grid, _slotHeight);

                BalanceSlot balanceSlot = slot.GetComponent<BalanceSlot>();
                balanceSlot.SetGridPos(grid);
                // 스크립트로 바꾼 값을 프리팹 인스턴스 변경으로 기록 (씬 저장 후 유지)
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(balanceSlot);
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
}
