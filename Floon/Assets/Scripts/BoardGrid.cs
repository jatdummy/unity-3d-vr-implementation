using UnityEngine;

// 5x5 판의 칸 모양 배치
public class BoardGrid : MonoBehaviour
{
    public const int Size = 5;
    public const float CellSize = 0.15f;  // 칸 간격
    public const float CellHeight = 0.015f; // 칸이 놓이는 높이

    [SerializeField] private GameObject cellPrefab;
    [SerializeField] private Material openMaterial;    // 풍선을 꽂을 수 있는 칸
    [SerializeField] private Material closedMaterial;  // 꽂을 수 없는 칸
    [SerializeField] private Transform slotsRoot;       // Board/Slots
    [SerializeField] private GameObject slotPrefab;     // Prefabs/Slot
    [SerializeField] private float slotHeight = 0.12f;  // 풍선이 꽂히는 높이 (5단계에서 정한 값)
    
    [SerializeField]
    private Vector2Int[] openCells =  // 테스트용: 스테이지 1의 가운데 줄
    {
        new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2),
        new Vector2Int(3, 2), new Vector2Int(4, 2)
    };

    // 격자 좌표(0~4, 0~4)를 Board 기준 로컬 위치로 바꾼다
    // x: 왼쪽 -> 오른쪽, y: 먼 쪽(0) -> 가까운 쪽(4)
    public static Vector3 GridToLocal(Vector2Int grid, float height = 0f)
    {
        return new Vector3((grid.x - 2) * CellSize, height, (2 - grid.y) * CellSize);
    }

    [ContextMenu("Build Cells")]
    private void BuildCells()
    {
        // 이 오브젝트(Cells) 아래의 기존 칸을 지우고 새로 만든다
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2Int grid = new Vector2Int(x, y);
                GameObject cell = Instantiate(cellPrefab, transform);
                cell.name = $"Cell_{x}_{y}";
                cell.transform.localPosition = GridToLocal(grid, CellHeight);

                bool isOpen = System.Array.IndexOf(openCells, grid) >= 0;
                cell.GetComponent<Renderer>().sharedMaterial = isOpen ? openMaterial : closedMaterial;
            }
        }
    }
    [ContextMenu("Build Slots")]
    private void BuildSlots()
    {
#if UNITY_EDITOR
        for (int i = slotsRoot.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(slotsRoot.GetChild(i).gameObject);
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2Int grid = new Vector2Int(x, y);

                // 프리팹 연결을 유지한 채 생성 (Slot 프리팹을 고치면 25개에 모두 반영)
                GameObject slot = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(slotPrefab, slotsRoot);
                slot.name = $"Slot_{x}_{y}";
                slot.transform.localPosition = GridToLocal(grid, slotHeight);

                BalanceSlot balanceSlot = slot.GetComponent<BalanceSlot>();
                balanceSlot.SetGridPos(grid);
                // 스크립트로 바꾼 값을 프리팹 인스턴스의 변경으로 기록해야 씬을 저장한 뒤에도 유지된다
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(balanceSlot);
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // 8단계: 스테이지에 맞게 칸 색을 바꾸고, 열린 칸의 소켓만 켠다 (게임 실행 중 호출)
    public void ApplyStage(Vector2Int[] stageOpenCells)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Vector2Int grid = new Vector2Int(x, y);
                bool isOpen = System.Array.IndexOf(stageOpenCells, grid) >= 0;

                Transform cell = transform.Find($"Cell_{x}_{y}");
                if (cell != null)
                {
                    cell.GetComponent<Renderer>().sharedMaterial = isOpen ? openMaterial : closedMaterial;
                }

                BalanceSlot slot = FindSlot(grid);
                if (slot != null)
                {
                    slot.gameObject.SetActive(isOpen);
                }
            }
        }
    }

    // 격자 좌표로 소켓을 찾는다 (없으면 null)
    public BalanceSlot FindSlot(Vector2Int grid)
    {
        if (slotsRoot == null) return null;

        Transform slot = slotsRoot.Find($"Slot_{grid.x}_{grid.y}");
        return slot != null ? slot.GetComponent<BalanceSlot>() : null;
    }
}