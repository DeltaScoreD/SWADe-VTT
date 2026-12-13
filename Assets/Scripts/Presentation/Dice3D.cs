using System.Collections.Generic;
using UnityEngine;
using Swade;

/// <summary>3D-кубики (модели PolyhedralDice, CC0) на экране поверх сцены: кувыркаются и останавливаются гранью с выпавшим числом к камере.
/// Меши загружаются из Resources/Models/Dice/Dxx.bytes (формат собственный, без сторонних пакетов).</summary>
public class Dice3D : MonoBehaviour
{

    const float Dist = .68f, Life = 3.8f;
    Camera main, dcam;
    Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
    Material mBody, mNum, mWildBody, mWildNum;
    class Die
    {
        public GameObject go; public Vector3 n, up, off, spin; public Quaternion rot0; public float sx, sy, scale, delay;
    }
    List<Die> dice = new List<Die>(); float t0;

    Shader lit;
    Material Mk(Color c, Texture tex, float metal, float gloss)
    {
        var m = new Material(lit);
        m.color = c;
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Smoothness", gloss);
        if (tex != null)
            m.mainTexture = tex;
        return m;
    }

    public void Init(Camera cam, Shader shader)
    {
        main = dcam = cam;
        lit = shader;
        var tb = Resources.Load<Texture2D>("Models/Dice/dice_body");
        var tg = Resources.Load<Texture2D>("Models/Dice/dice_gold");
        mBody = Mk(Color.white, tb, 0.25f, 0.55f);
        mNum = Mk(Color.white, tg, 0.85f, 0.6f);
        mWildBody = Mk(new Color(0.95f, 0.76f, 0.25f), null, 0.7f, 0.65f);
        mWildNum = Mk(new Color(0.07f, 0.05f, 0.05f), null, 0.3f, 0.5f);
    }

    Mesh GetMesh(int sides)
    {
        Mesh m;
        if (meshes.TryGetValue(sides, out m))
            return m;
        var ta = Resources.Load<TextAsset>("Models/Dice/D" + sides);
        if (ta == null)
        {
            meshes[sides] = null;
            return null;
        }
        using (var br = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
        {
            int nv = br.ReadInt32(), nb = br.ReadInt32(), ng = br.ReadInt32();
            var v = new Vector3[nv];
            var n = new Vector3[nv];
            var uv = new Vector2[nv];
            for (int i = 0; i < nv; i++)
                v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nv; i++)
                n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nv; i++)
                uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
            var bi = new int[nb];
            var gi = new int[ng];
            for (int i = 0; i < nb; i++)
                bi[i] = br.ReadUInt16();
            for (int i = 0; i < ng; i++)
                gi[i] = br.ReadUInt16();
            m = new Mesh();
            m.name = "D" + sides;
            m.vertices = v;
            m.normals = n;
            m.uv = uv;
            m.subMeshCount = 2;
            m.SetTriangles(bi, 0);
            m.SetTriangles(gi, 1);
            m.RecalculateBounds();
            m.RecalculateTangents();
        }
        meshes[sides] = m;
        return m;
    }

    public void Clear()
    {
        foreach (var d in dice)
            if (d.go != null)
                Destroy(d.go);
        dice.Clear();
    }

    /// <summary>pos - центры кубиков в "виртуальных" координатах интерфейса (высота vh), px - желаемый размер кубика, scr - масштаб интерфейса.</summary>
    public void Show(List<Face> r, List<Vector2> pos, float px, float vh, float scr)
    {
        Clear();
        if (r == null || pos == null)
            return;
        t0 = Time.realtimeSinceStartup;
        float vpxPerUnit = vh / (2f * Dist * Mathf.Tan(dcam.fieldOfView * 0.5f * Mathf.Deg2Rad));
        float scale = (px / vpxPerUnit) / 0.74f;
        int n = Mathf.Min(r.Count, pos.Count);
        for (int i = 0; i < n; i++)
        {
            int s = r[i].sides;
            var mesh = GetMesh(s);
            var nrm = DiceData.Normals(s);
            var ups = DiceData.Ups(s);
            if (mesh == null || nrm == null)
                continue;
            int v = Mathf.Clamp(r[i].value, 1, s);
            var go = new GameObject("die" + s);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            bool wild = r[i].wild;
            mr.sharedMaterials = wild ? new[] { mWildBody, mWildNum } : new[] { mBody, mNum };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var d = new Die { go = go, n = nrm[v - 1], up = ups[v - 1], sx = pos[i].x * scr, sy = Screen.height - pos[i].y * scr, scale = scale, delay = i * 0.06f };
            d.rot0 = Random.rotation;
            d.spin = new Vector3(Random.Range(360f, 900f) * (Random.value < .5f ? -1 : 1), Random.Range(360f, 900f) * (Random.value < .5f ? -1 : 1), Random.Range(180f, 540f));
            d.off = new Vector2(Random.Range(-3.2f, -1.6f), Random.Range(1.2f, 2.4f));
            go.SetActive(false);
            dice.Add(d);
        }
    }

    void OnDestroy()
    {
        foreach (var m in meshes.Values)
            if (m)
                Destroy(m);
        Destroy(mBody);
        Destroy(mNum);
        Destroy(mWildBody);
        Destroy(mWildNum);
    }
    public void Roll(List<Face> faces)
    {
        var pos = new List<Vector2>();
        int count = Mathf.Min(faces.Count, 10);
        float px = Screen.height * .057f;
        for (int i = 0; i < count; i++)
            pos.Add(new Vector2(Screen.width * .5f + (i - (count - 1) * .5f) * px * 1.42f, Screen.height * .69f));
        Show(faces, pos, px, Screen.height, 1);
    }
    void LateUpdate()
    {
        if (dice.Count == 0)
            return;
        float t = Time.realtimeSinceStartup - t0;
        if (t > Life)
        {
            Clear();
            return;
        }
        var ct = dcam.transform;
        foreach (var d in dice)
        {
            if (d.go == null)
                continue;
            if (t < d.delay)
            {
                d.go.SetActive(false);
                continue;
            }
            d.go.SetActive(true);
            float u = Mathf.Clamp01((t - d.delay) / 1.2f), e = 1f - (1f - u) * (1f - u);
            Vector3 anchor = dcam.ScreenToWorldPoint(new Vector3(d.sx, d.sy, Dist));
            Vector3 p = Vector3.Lerp(anchor + ct.right * d.off.x * .1f + ct.up * d.off.y * .1f, anchor, e);
            p += ct.up * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2.2f)) * 0.055f * (1f - u);
            Quaternion fin = Quaternion.LookRotation(-ct.forward, ct.up) * Quaternion.Inverse(Quaternion.LookRotation(d.n, d.up));
            Quaternion spin = d.rot0 * Quaternion.Euler(d.spin * e);
            d.go.transform.position = p;
            d.go.transform.rotation = Quaternion.Slerp(spin, fin, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u)));
            float shrink = t > Life - 0.5f ? Mathf.Max(0.01f, (Life - t) / 0.5f) : 1f;
            d.go.transform.localScale = Vector3.one * d.scale * shrink;
        }
    }
}
