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
        private LineRenderer path;
        private Vector3 destination;
        private bool running;
        private bool freeToken;
        private bool selected;

        internal PieceView(GameObject instance, Piece piece, TMP_Text nameLabel)
        {
            Asset = piece.asset;
            root = instance.transform;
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

        internal void BindCharacter(LineRenderer indicator, LineRenderer trail)
        {
            figure = new Figure(root.gameObject, Asset);
            ring = indicator;
            path = trail;
            ring.enabled = false;
            path.enabled = false;
        }

        internal void Apply(Piece piece, Character character, TextureCache textures)
        {
            destination = BoardView.At(piece);
            root.rotation = Quaternion.Euler(BoardView.Angles(piece));
            if (piece.kind != "token") root.position = destination;
            root.localScale = Vector3.one * piece.size;
            if (map != null) map.Apply(piece, textures.Get(piece.asset));
            if (stroke) UpdateStroke(piece, Vector3.zero);
            if (path) UpdatePath(character);

            running = character != null && character.running;
            figure?.Dress(character);
            freeToken = figure != null && character == null;
            label.text = piece.hidden ? "Скрыто • " : "";
            if (piece.kind == "note") label.text += piece.text;
            if (character != null) label.text += character.name + " " + character.Status;
            if (freeToken && selected) label.text = Asset.Replace('_', ' ');
        }

        private void UpdatePath(Character character)
        {
            path.positionCount = character == null ? 0 : character.track.Count / 2;
            for (int index = 0; index < path.positionCount; index++)
            {
                int coordinate = 2 * index;
                path.SetPosition(index, new Vector3(character.track[coordinate], .076f, character.track[coordinate + 1]));
            }
            path.enabled = selected && path.positionCount > 1;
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

        internal void Tick(float walkSpeed, float runSpeed)
        {
            bool moving = (root.position - destination).sqrMagnitude > .0001f;
            if (moving)
            {
                float speed = running ? runSpeed : walkSpeed;
                root.position = Vector3.MoveTowards(root.position, destination, speed * Time.deltaTime);
            }
            figure?.Tick(moving, running);
        }

        internal void Play(string clip) => figure?.Play(clip);

        internal void SetSelected(bool active, Color textHighlight, Color strokeHighlight)
        {
            if (selected == active) return;
            selected = active;
            if (ring) ring.enabled = active;
            if (path) path.enabled = active && path.positionCount > 1;
            if (stroke) stroke.startColor = stroke.endColor = active ? strokeHighlight : strokeColor;
            label.color = active ? textHighlight : labelColor;
            if (freeToken) label.text = active ? Asset.Replace('_', ' ') : "";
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
