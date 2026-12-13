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

    // 인스펙터의 컴포넌트 메뉴(⋮)에서 실행하는 에디터용 기능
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
}