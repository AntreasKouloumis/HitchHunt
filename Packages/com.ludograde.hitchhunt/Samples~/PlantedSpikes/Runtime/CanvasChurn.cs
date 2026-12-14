using UnityEngine;
using UnityEngine.UI;

namespace LudoGrade.HitchHunt.Lab
{
    /// <summary>A canvas full of images in a grid. Changing the grid's cell size makes the whole canvas rebuild.</summary>
    public sealed class CanvasChurn : PlantedSpike
    {
        [SerializeField] private int _images = 3000;

        private GridLayoutGroup _grid;
        private bool _wide;

        public override string CauseId => "ui-rebuild";

        protected override void Awake()
        {
            base.Awake();

            GameObject canvasObject = new("ChurnCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject gridObject = new("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridObject.transform.SetParent(canvasObject.transform, false);
            RectTransform gridRect = (RectTransform)gridObject.transform;
            gridRect.anchorMin = Vector2.zero;
            gridRect.anchorMax = Vector2.one;
            gridRect.offsetMin = Vector2.zero;
            gridRect.offsetMax = Vector2.zero;

            _grid = gridObject.GetComponent<GridLayoutGroup>();
            _grid.cellSize = new Vector2(8f, 8f);

            for (int i = 0; i < _images; i++)
            {
                GameObject image = new("Cell", typeof(RectTransform), typeof(Image));
                image.transform.SetParent(gridObject.transform, false);
                image.GetComponent<Image>().color = new Color(0.2f, 0.8f, 0.75f, 0.05f);
            }
        }

        protected override void Plant()
        {
            _wide = !_wide;
            _grid.cellSize = _wide ? new Vector2(9f, 9f) : new Vector2(8f, 8f);
        }
    }
}
