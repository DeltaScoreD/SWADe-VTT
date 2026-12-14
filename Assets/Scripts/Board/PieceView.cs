using TMPro;
using UnityEngine;

namespace Swade
{
    // Временное состояние одного экземпляра. Оно никогда не попадает в сохранение.
    internal sealed class PieceView
    {
        public string Asset { get; }
        private readonly Transform root;
        private readonly TMP_Text label;
        private readonly RectTransform plate;
        private readonly Color labelColor;
        private readonly LineRenderer stroke;
        private readonly Color strokeColor;
        private readonly MapView map;
        private Figure figure;
        private LineRenderer ring;
        private Vector3 destination;
        private bool selected;
        private bool unnamed;

        internal PieceView(GameObject instance, Piece piece, TMP_Text nameLabel)
        {
            Asset = piece.asset;
            root = instance.transform;
            previous = root.position;
            label = nameLabel;
            labelColor = label.color;
            plate = (RectTransform)label.transform.parent;
            if (piece.kind == "map") map = new MapView(instance);
            if (piece.kind == "line")
            {
                stroke = instance.GetComponent<LineRenderer>();
                strokeColor = stroke.startColor;
            }
        }

        internal void BindToken(LineRenderer indicator)
        {
            figure = new Figure(root.gameObject, Asset);
            ring = indicator;
            ring.enabled = false;
        }

        internal void Apply(Piece piece, TextureCache textures)
        {
            destination = BoardView.At(piece);
            root.rotation = Quaternion.Euler(BoardView.Angles(piece));
            if (piece.kind != "token") root.position = destination;
            root.localScale = Vector3.one * piece.size;
            if (map != null) map.Apply(piece, textures.Get(piece.asset));
            if (stroke) UpdateStroke(piece, Vector3.zero);

            figure?.Dress(piece.gear);
            label.text = piece.hidden ? "Скрыто • " : "";
            if (piece.kind == "note") label.text += piece.text;
            unnamed = figure != null && string.IsNullOrEmpty(piece.text);
            if (figure != null && (!unnamed || selected)) label.text += piece.Name.Replace('_', ' ');
        }

        private void UpdateStroke(Piece piece, Vector3 offset)
        {
            stroke.SetPosition(0, destination);
            stroke.SetPosition(1, BoardView.LineEnd(piece) + offset);
        }

        internal void SetPose(Vector3 position, Vector3 angles)
        {
            destination = position;
            root.SetPositionAndRotation(position, Quaternion.Euler(angles));
        }

        internal void Preview(Piece piece, Vector3 offset, bool immediate)
        {
            destination = BoardView.At(piece) + offset;
            if (immediate || piece.kind != "token") root.position = destination;
            if (stroke) UpdateStroke(piece, offset);
        }

        private Vector3 previous;
        internal void Tick(float speed)
        {
            if (figure == null) return;
            root.position = Vector3.MoveTowards(root.position, destination, speed * Time.deltaTime);
            if (root.position != previous) lastMove = Time.time;
            previous = root.position;
            figure.Tick(Time.time - lastMove < .14f);
        }
        private float lastMove = -1;
        internal void Attack() => figure?.Attack();

        internal void SetSelected(bool active, Color textHighlight, Color strokeHighlight)
        {
            if (selected == active) return;
            selected = active;
            if (unnamed) label.text = active ? Asset.Replace('_', ' ') : "";
            if (ring) ring.enabled = active;
            if (stroke) stroke.startColor = stroke.endColor = active ? strokeHighlight : strokeColor;
            label.color = active ? textHighlight : labelColor;
        }

        internal void PositionLabel(BoardView board, float height)
        {
            bool visible = label.text.Length > 0;
            if (visible != plate.gameObject.activeSelf) plate.gameObject.SetActive(visible);
            if (!visible) return;
            float offset = figure == null ? .23f : height * root.localScale.y;
            plate.anchoredPosition = board.Panel(root.position + Vector3.up * offset);
        }

        internal void Remove()
        {
            Object.Destroy(plate.gameObject);
            Object.Destroy(root.gameObject);
        }
    }
}
