using System.Collections.Generic;
using UnityEngine;

namespace Swade
{
    // Изменения из Room затрагивают только перечисленные в них экземпляры.
    public sealed class BoardView : MonoBehaviour
    {
        [Header("Поле")]
        [SerializeField] private BoardAppearance appearance;
        [SerializeField] private GridController grid;
        [SerializeField] private TokenSpawner spawner;
        [SerializeField] private TokenSelection selection;
        [SerializeField] private BoardPicker picker;
        [Header("Проекция и эффекты")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Dice3D dice;
        [SerializeField] private Shader diceShader;

        private readonly Dictionary<string,PieceView> views = new();
        private World state;

        public bool ShowDice { get; set; } = true;
        public bool ShowNames
        {
            get => spawner.Nameplates.gameObject.activeSelf;
            set => spawner.Nameplates.Show(value);
        }

        internal void Initialize() => dice.Init(mainCamera, diceShader);
        internal Texture2D Texture(string key) => spawner.Textures.Get(key);
        internal string Pick(Vector2 screen, bool edit) => picker.Pick(screen, edit);
        internal string LineAt(Vector2 screen) => picker.LineAt(screen);

        public static float Base(Piece piece) => piece.kind == "map" ? .027f + piece.layer * .001f : .06f;
        public static Vector3 At(Piece piece) => new Vector3(piece.x, Base(piece) + piece.elevation, piece.z);
        public static Vector3 Angles(Piece piece) => new Vector3(piece.pitch, piece.yaw, piece.roll);
        internal static Vector3 LineEnd(Piece piece) => new Vector3(piece.endX, .06f, piece.endZ);

        internal void Apply(World gameState, Changes changes)
        {
            state = gameState;
            if (changes.reset)
            {
                foreach (PieceView view in views.Values) view.Remove();
                views.Clear();
                selection.Clear();
            }
            if (changes.reset || !string.IsNullOrEmpty(changes.board))
            {
                appearance.Apply(state.board);
                grid.Apply(state.board);
            }

            foreach (string id in changes.removed)
            {
                if (views.Remove(id, out PieceView removed)) removed.Remove();
                selection.Remove(id);
            }
            foreach (Piece piece in changes.pieces) Sync(piece);
            foreach (Character character in changes.characters)
            {
                Piece piece = state.Token(character.id);
                if (piece != null) Sync(piece);
            }

            Effects effects = changes.fx;
            if (effects == null) return;
            if (ShowDice && effects.dice.Count > 0) dice.Roll(effects.dice);
            if (!string.IsNullOrEmpty(effects.actor)) Animate(effects.actor, effects.clip);
            if (effects.hit && state.Hero(effects.target) is { down: false, dead: false })
                Animate(effects.target, "Hit_A");
        }

        private void Animate(string sheetId, string clip)
        {
            Piece piece = state.Token(sheetId);
            if (piece != null && views.TryGetValue(piece.id, out PieceView view)) view.Play(clip);
        }

        private void Sync(Piece piece)
        {
            if (views.TryGetValue(piece.id, out PieceView view) && view.Asset != piece.asset)
            {
                view.Remove();
                views.Remove(piece.id);
                view = null;
            }
            if (view == null)
            {
                view = spawner.Spawn(piece);
                if (view == null) return;
                views.Add(piece.id, view);
            }
            view.Apply(piece, state.Hero(piece.sheet), spawner.Textures);
        }

        internal void Pose(string id, Vector3 position, Vector3 angles)
        {
            if (views.TryGetValue(id, out PieceView view)) view.SetPose(position, angles);
        }

        internal void Preview(string id, Vector3 offset, bool immediate = true)
        {
            Piece piece = state.Piece(id);
            if (piece != null && views.TryGetValue(id, out PieceView view)) view.Preview(piece, offset, immediate);
        }

        internal Vector2 Panel(Vector3 position)
        {
            Vector3 point = mainCamera.WorldToViewportPoint(position);
            if (point.z < 0) return new Vector2(-1000,-1000);
            Vector2 size = spawner.Nameplates.rect.size;
            return new Vector2((point.x - .5f) * size.x, (point.y - .5f) * size.y);
        }

        internal void Tick()
        {
            foreach (var pair in views)
                spawner.UpdatePiece(pair.Value, selection.Contains(pair.Key), this);
        }
    }
}
