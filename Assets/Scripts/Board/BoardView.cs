using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using TMPro;
using Object = UnityEngine.Object;

namespace Swade
{
    public sealed class BoardView : IDisposable
    {
        class View
        {
            public GameObject obj;
            public string asset;
            public TMP_Text label;
            public Figure figure;
            public Vector3 goal;
            public bool running;
            public Renderer image;
            public LineRenderer ring, trail;
            public bool free, showing, marked;
        }
        readonly Dictionary<string, View> views = new();
        readonly Dictionary<string, Texture2D> textures = new();
        readonly Room room;
        readonly SessionDataCheck setup;
        readonly RectTransform names;
        readonly Material boardMaterial;
        readonly Color boardColor;
        readonly LineRenderer ruler;
        readonly Mesh grid;
        readonly GameObject overlay;
        readonly Vector2[] frameSigns;
        readonly float brightness;
        readonly Dice3D dice;
        public bool ShowDice = true;
        public bool ShowNames
        {
            get => names.gameObject.activeSelf; set => names.Show(value);
        }
        public readonly List<string> selected = new();
        Camera Camera => setup.view;
        World State => room.State;
        public BoardView(SessionDataCheck setup, Room room, RectTransform names)
        {
            this.setup = setup;
            this.room = room;
            this.names = names;
            brightness = setup.sun.intensity;
            frameSigns = setup.frame.Select(t => new Vector2(t.localPosition.x, t.localPosition.z).normalized).ToArray();
            dice = setup.dice;
            dice.Init(Camera, setup.lit);
            boardMaterial = setup.board.material;
            boardColor = boardMaterial.color;
            overlay = setup.grid.gameObject;
            grid = setup.grid.mesh;
            ruler = setup.ruler;
            ruler.enabled = false;
        }
        public Texture2D Texture(string key)
        {
            if (textures.TryGetValue(key, out var cached))
                return cached;
            string path = room.files.Image(key);
            if (!File.Exists(path))
                return null;
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(File.ReadAllBytes(path), true))
            {
                Object.Destroy(t);
                return null;
            }
            textures[key] = t;
            return t;
        }
        void Field()
        {
            var b = State.board;
            int w = b.width, h = b.height;
            setup.board.transform.localScale = new Vector3(w * .1f, 1, h * .1f);
            boardMaterial.color = b.surface == 0 ? boardColor : b.surface == 1 ? new Color(.52f, .74f, .61f) : new Color(.54f, .65f, .84f);
            setup.sun.intensity = brightness * b.light;
            setup.navigation.Bounds(Math.Max(w, h));
            for (int i = 0; i < frameSigns.Length; i++)
            {
                var v = frameSigns[i];
                var t = setup.frame[i];
                t.localPosition = new Vector3(v.x * (w * .5f + .35f), .12f, v.y * (h * .5f + .35f));
                t.localScale = v.x == 0 ? new Vector3(w + 1.4f, .3f, .7f) : new Vector3(.7f, .3f, h);
            }
            overlay.SetActive(b.grid);
            if (!b.grid || grid.bounds.size.x > 0 && Mathf.Abs(grid.bounds.size.x - w) < .05f && Mathf.Abs(grid.bounds.size.z - h) < .05f)
                return;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            void Strip(float x, float z, float dx, float dz)
            {
                int i = vertices.Count;
                vertices.Add(new Vector3(x, .055f, z));
                vertices.Add(new Vector3(x, .055f, z + dz));
                vertices.Add(new Vector3(x + dx, .055f, z + dz));
                vertices.Add(new Vector3(x + dx, .055f, z));
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            for (int x = 0; x <= w; x++)
                Strip(x - w * .5f - .016f, -h * .5f, .032f, h);
            for (int z = 0; z <= h; z++)
                Strip(-w * .5f, z - h * .5f - .016f, w, .032f);
            grid.Clear();
            grid.SetVertices(vertices);
            grid.SetTriangles(indices, 0);
            grid.colors = Enumerable.Repeat(new Color(.08f, .06f, .05f, .48f), vertices.Count).ToArray();
        }
        public void Measure(Vector3 from, Vector3 to)
        {
            ruler.enabled = true;
            ruler.SetPosition(0, from + Vector3.up * .09f);
            ruler.SetPosition(1, to + Vector3.up * .09f);
        }
        public void ClearRuler() => ruler.enabled = false;
        public void Apply(Changes d)
        {
            if (d.reset)
            {
                foreach (var id in views.Keys.ToArray())
                    Remove(id);
                selected.Clear();
            }
            if (!string.IsNullOrEmpty(d.board))
                Field();
            foreach (var id in d.removed)
                Remove(id);
            foreach (var p in d.pieces)
                Sync(p);
            foreach (var c in d.characters)
            {
                var p = State.Token(c.id);
                if (p != null)
                    Sync(p);
            }
            if (d.fx != null)
            {
                if (ShowDice && d.fx.dice.Count > 0)
                    dice.Roll(d.fx.dice);
                if (!string.IsNullOrEmpty(d.fx.actor))
                    Animate(d.fx.actor, d.fx.clip);
                if (d.fx.hit && State.Hero(d.fx.target) is { down: false, dead: false })
                    Animate(d.fx.target, "Hit_A");
            }
        }
        void Animate(string id, string clip)
        {
            var piece = State.Token(id);
            if (piece != null && views.TryGetValue(piece.id, out var v))
                v.figure?.Play(clip);
        }
        void Remove(string id)
        {
            if (!views.Remove(id, out var v))
                return;
            Object.Destroy(v.label.transform.parent.gameObject);
            Object.Destroy(v.obj);
            selected.Remove(id);
        }
        public static float Base(Piece p) => p.kind == "map" ? .027f + p.layer * .001f : .06f;
        public static Vector3 At(Piece p) => new Vector3(p.x, Base(p) + p.elevation, p.z);
        public static Vector3 Angles(Piece p) => new Vector3(p.pitch, p.yaw, p.roll);
        public void Pose(string id, Vector3 position, Vector3 angles)
        {
            if (!views.TryGetValue(id, out var v))
                return;
            v.goal = position;
            v.obj.transform.SetPositionAndRotation(position, Quaternion.Euler(angles));
        }
        // Быстрый жест может пересечь весь штрих между соседними кадрами.
        public void CrossedLines(Vector2 from, Vector2 to, List<string> hits)
        {
            hits.Clear();
            foreach (var p in State.pieces)
            {
                if (p.kind != "line" || p.locked)
                    continue;
                var a = Camera.WorldToScreenPoint(At(p));
                var b = Camera.WorldToScreenPoint(new Vector3(p.endX, .06f, p.endZ));
                if (a.z <= 0 || b.z <= 0)
                    continue;
                Vector2 u = a, v = b;
                float Cross(Vector2 x, Vector2 y) => x.x * y.y - x.y * y.x;
                float det = Cross(to - from, v - u);
                bool intersects = Mathf.Abs(det) > .0001f &&
                    Cross(to - from, u - from) * Cross(to - from, v - from) <= 0 &&
                    Cross(v - u, from - u) * Cross(v - u, to - u) <= 0;
                if (intersects || TransformHandles.Distance(to, u, v) < 12 ||
                    TransformHandles.Distance(u, from, to) < 12 || TransformHandles.Distance(v, from, to) < 12)
                    hits.Add(p.id);
            }
        }
        public string LineAt(Vector2 point)
        {
            string id = null;
            float nearest = 12;
            foreach (var p in State.pieces)
            {
                if (p.kind != "line")
                    continue;
                var a = Camera.WorldToScreenPoint(At(p));
                var b = Camera.WorldToScreenPoint(new Vector3(p.endX, .06f, p.endZ));
                if (a.z <= 0 || b.z <= 0)
                    continue;
                float distance = TransformHandles.Distance(point, a, b);
                if (distance < nearest)
                {
                    nearest = distance;
                    id = p.id;
                }
            }
            return id;
        }
        void Sync(Piece p)
        {
            var c = State.Hero(p.sheet);
            if (views.TryGetValue(p.id, out var v) && v.asset != p.asset)
            {
                Remove(p.id);
                v = null;
            }
            if (v == null)
            {
                var data = setup.catalog.Find(p.kind, p.asset);
                var source = data != null ? data.prefab : p.kind == "map" ? setup.mapPrefab : p.kind == "line" ? setup.linePrefab : setup.notePrefab;
                var obj = Object.Instantiate(source, setup.pieces);
                obj.name = p.id;
                var plate = Object.Instantiate(setup.labelPrefab.transform.parent, names, false);
                v = new View { obj = obj, asset = p.asset, label = plate.GetComponentInChildren<TMP_Text>() };
                plate.Show(false);
                if (p.kind == "token")
                {
                    v.figure = new Figure(obj, p.asset);
                    v.ring = Object.Instantiate(setup.selectionPrefab, obj.transform, false);
                    v.trail = Object.Instantiate(setup.trailPrefab, obj.transform, false);
                }
                if (p.kind == "map")
                    v.image = obj.GetComponentInChildren<MeshRenderer>();
                views.Add(p.id, v);
                obj.transform.position = At(p);
            }
            v.goal = At(p);
            v.running = c?.running == true;
            v.obj.transform.rotation = Quaternion.Euler(Angles(p));
            if (p.kind != "token")
                v.obj.transform.position = v.goal;
            v.obj.transform.localScale = Vector3.one * p.size;
            if (p.kind == "map")
            {
                var tex = Texture(p.asset);
                v.image.enabled = tex != null;
                if (tex)
                {
                    var props = new MaterialPropertyBlock();
                    props.SetTexture("_MainTex", tex);
                    props.SetColor("_Color", new Color(1, 1, 1, p.alpha));
                    v.image.SetPropertyBlock(props);
                    v.image.sortingOrder = p.layer;
                    v.obj.transform.localScale = new Vector3(p.size, 1, p.size * tex.height / tex.width);
                }
            }
            if (p.kind == "line")
            {
                var line = v.obj.GetComponent<LineRenderer>();
                line.SetPosition(0, v.goal);
                line.SetPosition(1, new Vector3(p.endX, .06f, p.endZ));
            }
            if (v.trail)
            {
                v.trail.positionCount = (c?.track.Count ?? 0) / 2;
                for (int i = 0; i < v.trail.positionCount; i++)
                    v.trail.SetPosition(i, new Vector3(c.track[i * 2], .076f, c.track[i * 2 + 1]));
                v.trail.enabled = v.marked && v.trail.positionCount > 1;
            }
            v.figure?.Dress(c);
            v.free = p.kind == "token" && c == null;
            v.label.text = (p.hidden ? "Скрыто • " : "") + (p.kind == "note" ? p.text : c != null ? c.name + " " + c.Status : "");
        }
        public string Pick(Vector2 screen, bool edit)
        {
            var drawing = LineAt(screen);
            if (drawing != null && !edit)
                return drawing;
            var hits = Physics.RaycastAll(Camera.ScreenPointToRay(screen));
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var id = h.collider.gameObject.name;
                if (!views.ContainsKey(id))
                    continue;
                var p = State.Piece(id);
                if (p.kind == "line")
                    continue;
                if (p.kind != "map" || edit)
                    return id;
            }
            return null;
        }
        public Vector2 Panel(Vector3 pos)
        {
            var screen = Camera.WorldToScreenPoint(pos);
            if (screen.z < 0)
                return new Vector2(-1000, -1000);
            var size = names.rect.size;
            return new Vector2((screen.x / Camera.pixelWidth - .5f) * size.x, (screen.y / Camera.pixelHeight - .5f) * size.y);
        }
        public void Preview(string id, Vector3 offset)
        {
            if (views.TryGetValue(id, out var v))
            {
                var piece = State.Piece(id);
                v.goal = At(piece) + offset;
                if (piece.kind != "token" || offset.sqrMagnitude > 0)
                    v.obj.transform.position = v.goal;
                if (piece.kind == "line")
                {
                    var line = v.obj.GetComponent<LineRenderer>();
                    line.SetPosition(0, v.goal);
                    line.SetPosition(1, new Vector3(piece.endX, .06f, piece.endZ) + offset);
                }
            }
        }
        public void Tick()
        {
            foreach (var pair in views)
            {
                var v = pair.Value;
                var t = v.obj.transform;
                bool moving = (t.position - v.goal).sqrMagnitude > .0001f;
                if (moving)
                    t.position = Vector3.MoveTowards(t.position, v.goal, Time.deltaTime * (v.running ? 10 : 6));
                v.figure?.Tick(moving, v.running);
                bool marked = selected.Contains(pair.Key);
                if (marked != v.marked)
                {
                    v.marked = marked;
                    if (v.ring)
                    {
                        v.ring.enabled = marked;
                        v.trail.enabled = marked && v.trail.positionCount > 1;
                    }
                    if (v.obj.TryGetComponent<LineRenderer>(out var segment))
                        segment.startColor = segment.endColor = marked ? Color.cyan : new Color(1, .72f, .23f);
                    v.label.color = marked ? new Color(1, .81f, .43f) : Color.white;
                }
                if (!ShowNames)
                    continue;
                if (v.free && (marked != (v.label.text.Length != 0)))
                    v.label.text = marked ? v.asset.Replace('_', ' ') : "";
                bool show = v.label.text.Length > 0;
                if (show != v.showing)
                {
                    v.showing = show;
                    v.label.transform.parent.Show(show);
                }
                if (!show)
                    continue;
                var pt = Panel(t.position + Vector3.up * (v.figure != null ? 1.68f * t.localScale.y : .23f));

                ((RectTransform)v.label.transform.parent).anchoredPosition = pt;
            }
        }
        public void Dispose()
        {
            foreach (var tex in textures.Values)
                Object.Destroy(tex);

            Object.Destroy(boardMaterial);
            Object.Destroy(grid);

        }
    }
}
