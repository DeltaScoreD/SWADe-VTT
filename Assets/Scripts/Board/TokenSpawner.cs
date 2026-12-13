using TMPro;
using UnityEngine;

namespace Swade
{
    // Все ссылки заданы в Game. Префабы содержат только представление, данные приходят из Room.
    public sealed class TokenSpawner : MonoBehaviour
    {
        [Header("Родители экземпляров")]
        [SerializeField] private Transform tokens;
        [SerializeField] private Transform maps;
        [SerializeField] private Transform decorations;
        [SerializeField] private Transform annotations;
        [SerializeField] private RectTransform nameplates;

        [Header("Ресурсы")]
        [SerializeField] private ModelCatalog catalog;
        [SerializeField] private GameObject mapPrefab;
        [SerializeField] private GameObject notePrefab;
        [SerializeField] private GameObject linePrefab;
        [SerializeField] private LineRenderer selectionPrefab;
        [SerializeField] private LineRenderer trailPrefab;
        [SerializeField] private TMP_Text labelPrefab;
        [SerializeField] private TextureCache textures;

        [Header("Отображение")]
        [SerializeField, Min(.1f)] private float walkSpeed = 6;
        [SerializeField, Min(.1f)] private float runSpeed = 10;
        [SerializeField, Min(0)] private float labelHeight = 1.68f;
        [SerializeField] private Color selectedLabel = new Color(1,.81f,.43f);
        [SerializeField] private Color selectedLine = Color.cyan;

        internal ModelCatalog Catalog => catalog;
        internal RectTransform Nameplates => nameplates;
        internal TextureCache Textures => textures;

        internal PieceView Spawn(Piece piece)
        {
            GameObject instance;
            switch (piece.kind)
            {
                case "map":
                    instance = Instantiate(mapPrefab, maps);
                    break;
                case "line":
                    instance = Instantiate(linePrefab, annotations);
                    break;
                case "note":
                    instance = Instantiate(notePrefab, annotations);
                    break;
                default:
                    Model model = catalog.Find(piece.kind, piece.asset);
                    if (model == null || !model.prefab)
                    {
                        Debug.LogWarning("В каталоге нет модели " + piece.asset, this);
                        return null;
                    }
                    Transform parent = piece.kind == "token" ? tokens : decorations;
                    instance = Instantiate(model.prefab, parent);
                    break;
            }

            instance.name = piece.id;
            instance.transform.position = BoardView.At(piece);
            Transform plate = Instantiate(labelPrefab.transform.parent, nameplates, false);
            plate.gameObject.SetActive(false);

            var view = new PieceView(instance, piece, plate.GetComponentInChildren<TMP_Text>(true));
            if (piece.kind == "token")
            {
                LineRenderer ring = Instantiate(selectionPrefab, instance.transform, false);
                LineRenderer path = Instantiate(trailPrefab, instance.transform, false);
                view.BindCharacter(ring, path);
            }
            return view;
        }

        internal void UpdatePiece(PieceView view, bool selected, BoardView board)
        {
            view.Tick(walkSpeed, runSpeed);
            view.SetSelected(selected, selectedLabel, selectedLine);
            if (nameplates.gameObject.activeSelf) view.PositionLabel(board, labelHeight);
        }
    }
}
