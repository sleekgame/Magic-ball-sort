using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridLayoutGroup))]
public class AutoGridSpacingFixedCell : MonoBehaviour
{
    [SerializeField] private int columns = 3;
    [SerializeField] private Vector2 cellSize = new Vector2(170, 216);

    private GridLayoutGroup grid;

    void Start()
    {
        grid = GetComponent<GridLayoutGroup>();
        UpdateGrid();
    }

    void UpdateGrid()
    {
        RectTransform rt = GetComponent<RectTransform>();
        float width = rt.rect.width;

        // total occupied width by cells
        float totalCellWidth = cellSize.x * columns;

        // remaining space for spacing
        float space = (width - totalCellWidth) / (columns + 1);

        grid.cellSize = cellSize;
        grid.spacing = new Vector2(space, space);
        grid.padding.left = Mathf.RoundToInt(space);
        grid.padding.right = Mathf.RoundToInt(space);
    }

    void OnRectTransformDimensionsChange()
    {
        if (grid != null) UpdateGrid();
    }
}
