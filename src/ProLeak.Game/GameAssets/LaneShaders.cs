using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using ProLeak.Core.GameAssets;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.GameAssets;

/// <summary>
/// Lane skins drawn by a shader: each frame a plugin's material draws into a texture, shown on a
/// copy of the lane's decal laid over it: above the lane's own skin, which shows through wherever
/// the texture is transparent, and below the build grid. The material reads the time, the phase,
/// the units on the lane (where each is on the texture and how fast it moves) and those that just
/// fell there, and with feedback the texture it drew the frame before. A display drawn into a
/// texture draws once a frame, just before the first camera that sees the lane culls, so a lane out
/// of every camera's view costs only its material. On the surface, the last material (the display,
/// else the material) draws on that copy itself, in the scene, and reads where a world point lies
/// on the lane: what it draws can have a depth that each camera sees from its own place. Main
/// thread.
/// </summary>
internal sealed class LaneShaders
{
    /// <summary>The most units a material reads (its <c>_Units</c> and <c>_UnitsInfo</c> arrays).</summary>
    public const int MostUnits = 64;
    // A unit's footprint on the lane, in map units.
    private const float UnitRadius = 0.5f;
    // The build grid's planes, drawn over the shader's layer.
    private static readonly System.Reflection.FieldInfo? GridOverlays = GameSurface.Field("lanes.grid-overlays");
    private static readonly System.Reflection.FieldInfo? BuildCursor = GameSurface.Field("lanes.build-cursor");
    private static readonly System.Reflection.FieldInfo? BuildCursorCells = GameSurface.Field("lanes.build-cursor-cells");
    // How far over the lane's decal its layer lies, in map units.
    private const float Lift = 0.005f;
    // How far over the ground the build cursor's squares stand while a layer is drawn: above the
    // layer, which may write its depth where the squares' tops are.
    private const float CursorLift = 0.02f;
    // How often a lane's look (_LaneLook) is drawn again, in frames, so it follows the lighting.
    private const int LookEvery = 15;
    // The lane's look's pixels a map unit.
    private const float LookTexels = 32f;
    // How far past a lane's layer a camera's view still counts as seeing it, in map units.
    private const float ViewMargin = 1f;

    private sealed class Entry
    {
        public int Lane;
        public string MaterialPath = "";
        public string? DisplayPath;
        public Material? Material;
        public Material? Display;
        public bool Feedback;
        public bool Surface;
        // How far over the lane a surface layer stands, in map units.
        public float Raised;
        // A world point's place on the lane and height over it (LaneSpace), for a surface material.
        public Matrix4x4 FromWorld = Matrix4x4.identity;
        public int Width, Height;
        public RenderTexture? Front, Back, Shown;
        // The state the display colours this frame, and whether a camera has yet to draw it.
        public Texture? ShowFrom;
        public bool ShowPending;
        public Renderer? Decal;
        // The decal's copy that shows what the shader drew.
        public Renderer? Layer;
        // The decal's own mesh, made from the scene's static batch (null: its mesh is its own).
        public Mesh? Own;
        // A raised layer's grid (PlaneGrid), made here.
        public Mesh? Shaped;
        public PlaneUv? Uv;
        // The lane's build grid on the texture (least u, v, most u, v) and one block's size there.
        public Vector4 Grid = new(0f, 0f, 1f, 1f);
        public Vector4 Block;
        public int AxisA, AxisB;
        public readonly Dictionary<string, Texture?> Originals = new();
        public readonly LaneMoves Moves = new();
        public readonly Dictionary<string, Vector4> Values = new();
        // A value for each unit type the plugin named (LaneUnits.ValueOf).
        public IReadOnlyDictionary<string, float> UnitValues = new Dictionary<string, float>();
        public readonly LaneFallen Fallen = new();
        // What the game draws on the lane, seen from above without the units (_LaneLook), the
        // camera that draws it, where a lane point lies on it, and the frames to its next drawing.
        public RenderTexture? Look;
        public Camera? LookCamera;
        public Matrix4x4 LookFromLane = Matrix4x4.identity;
        public int LookIn;
    }

    private readonly Dictionary<long, Entry> _entries = new();
    private readonly Func<string, Material?> _resolve;
    private readonly Vector4[] _units = new Vector4[MostUnits];
    private readonly Vector4[] _info = new Vector4[MostUnits];
    private readonly Vector4[] _fallen = new Vector4[LaneFallen.Most];
    private readonly Vector4[] _fallenInfo = new Vector4[LaneFallen.Most];
    private int _fallenCount;
    private long _next;
    private readonly Action<string> _warn;
    // The view-projection matrix of the camera about to cull, row by row.
    private readonly float[] _view = new float[16];
    // Set once drawing the displays before the cameras cull has failed: they draw in LateTick.
    private bool _drawEveryDisplay;

    /// <param name="resolve">A material by its bundle path; null while its bundle loads.</param>
    /// <param name="warn">Told when the displays fall back to drawing every frame.</param>
    public LaneShaders(Func<string, Material?> resolve, Action<string> warn)
    {
        _resolve = resolve;
        _warn = warn;
        Camera.onPreCull += BeforeCull;
    }

    /// <summary>
    /// Starts drawing <paramref name="lane"/>'s skin with the material at <paramref name="material"/>
    /// (a copy of it), and the one at <paramref name="display"/> after it when given; each is taken
    /// once its bundle has loaded. With <paramref name="surface"/> the last of them draws on the lane
    /// in the scene, <paramref name="lift"/> map units over it.
    /// </summary>
    public long Start(int lane, string material, string? display, bool feedback, bool surface, int width, int height, float lift)
    {
        var id = ++_next;
        _entries[id] = new Entry { Lane = lane, MaterialPath = material, DisplayPath = display, Feedback = feedback, Surface = surface, Width = width, Height = height, Raised = lift };
        return id;
    }

    /// <summary>Sets a value the material reads each frame: one number, or up to four.</summary>
    public void Set(long id, string name, float[] value)
    {
        if (!_entries.TryGetValue(id, out var e)) { return; }
        // One number is set as a float, marked by a NaN second part; more as a vector.
        e.Values[name] = value.Length == 1
            ? new Vector4(value[0], float.NaN, 0f, 0f)
            : new Vector4(value.ElementAtOrDefault(0), value.ElementAtOrDefault(1), value.ElementAtOrDefault(2), value.ElementAtOrDefault(3));
    }

    /// <summary>Gives each unit of the named types a value the materials read (<c>_UnitsInfo</c>'s w, and a fallen unit's); 0 for the others.</summary>
    public void SetUnitValues(long id, IReadOnlyDictionary<string, float> values)
    {
        if (_entries.TryGetValue(id, out var e)) { e.UnitValues = new Dictionary<string, float>(values, StringComparer.Ordinal); }
    }

    public void Stop(long id)
    {
        if (!_entries.TryGetValue(id, out var e)) { return; }
        _entries.Remove(id);
        Restore(e);
        foreach (var rt in new[] { e.Front, e.Back, e.Shown, e.Look }) { if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); } }
        if (e.LookCamera != null) { UnityEngine.Object.Destroy(e.LookCamera.gameObject); }
        if (e.Material != null) { UnityEngine.Object.Destroy(e.Material); }
        if (e.Display != null) { UnityEngine.Object.Destroy(e.Display); }
    }

    /// <summary>After the frame's updates: each shader draws, and its lane shows it.</summary>
    public void LateTick()
    {
        if (_entries.Count == 0) { return; }
        var inGame = HudApi.CurrentView == "game";
        foreach (var e in _entries.Values)
        {
            if (!inGame)
            {
                Restore(e);
                e.Decal = null;
                continue;
            }
            if (e.Material == null && _resolve(e.MaterialPath) is { } m) { e.Material = new Material(m); }
            if (e.Display == null && e.DisplayPath != null && _resolve(e.DisplayPath) is { } d) { e.Display = new Material(d); }
            if (e.Material == null || (e.DisplayPath != null && e.Display == null)) { continue; }
            if (e.Decal == null && !Find(e)) { continue; }
            Draw(e);
        }
    }

    private static bool Find(Entry e)
    {
        var name = (ClientApi.Is2v2Map() ? "LaneDecal_Lane" : "C_LaneDecal_Lane") + e.Lane.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var decal = GameObject.Find(name)?.GetComponent<Renderer>();
        if (decal == null || OwnMesh(decal) is not { } own) { return false; }
        var (mesh, made) = own;
        // The mesh lies in the plane of its two longest axes; its texture runs across that plane.
        var size = mesh.bounds.size;
        var axes = new[] { (0, size.x), (1, size.y), (2, size.z) }.OrderByDescending(a => a.Item2).Take(2).Select(a => a.Item1).ToArray();
        var vertices = mesh.vertices;
        var uvs = mesh.uv;
        e.AxisA = axes[0];
        e.AxisB = axes[1];
        e.Uv = PlaneUv.Fit(Enumerable.Range(0, Math.Min(vertices.Length, uvs.Length))
            .Select(i => (vertices[i][e.AxisA], vertices[i][e.AxisB], uvs[i].x, uvs[i].y)).ToList());
        if (e.Uv == null)
        {
            if (made) { UnityEngine.Object.Destroy(mesh); }
            return false;
        }
        e.Decal = decal;
        e.Originals.Clear();
        foreach (var p in LaneUnits.SkinProperties.Where(decal.material.HasProperty)) { e.Originals[p] = decal.material.GetTexture(p); }
        e.Moves.Clear();
        GridOf(e, decal);
        Restore(e);
        e.Own = made ? mesh : null;
        if (e.Surface && e.Raised > 0f) { e.Shaped = Shaped(e, mesh); }
        e.Layer = Layer(decal, e.Shaped ?? mesh, e.Lane, e.Surface ? e.Display ?? e.Material : null, e.Raised);
        e.FromWorld = FromWorld(e, decal, e.Layer.transform.position);
        return true;
    }

    // A raised layer's mesh: a grid of quads over the rectangle the decal's mesh spans in its plane,
    // in the decal's own space, each point with the texture coordinates the decal has there.
    private static Mesh Shaped(Entry e, Mesh decalMesh)
    {
        var bounds = decalMesh.bounds;
        var normal = 3 - e.AxisA - e.AxisB;
        var (points, triangles) = PlaneGrid.Of(bounds.min[e.AxisA], bounds.max[e.AxisA], bounds.min[e.AxisB], bounds.max[e.AxisB], PlaneGrid.Along, PlaneGrid.Across);
        var vertices = new Vector3[points.Count];
        var uvs = new Vector2[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var v = Vector3.zero;
            v[e.AxisA] = points[i].A;
            v[e.AxisB] = points[i].B;
            v[normal] = bounds.center[normal];
            vertices[i] = v;
            var (u, w) = e.Uv!.At(points[i].A, points[i].B);
            uvs[i] = new Vector2(u, w);
        }
        var mesh = new Mesh { name = "ProLeak raised lane " + e.Lane.ToString(System.Globalization.CultureInfo.InvariantCulture), vertices = vertices, uv = uvs, triangles = triangles };
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        return mesh;
    }

    // Where a world point lies on the lane's texture, and its height over the layer at origin.
    private static Matrix4x4 FromWorld(Entry e, Renderer decal, Vector3 origin)
    {
        var toLocal = decal.transform.worldToLocalMatrix;
        float[] Row(int axis) => new[] { toLocal[axis, 0], toLocal[axis, 1], toLocal[axis, 2], toLocal[axis, 3] };
        var normal = decal.transform.TransformDirection(Vector3.Cross(Axis(e.AxisA), Axis(e.AxisB)));
        var m = LaneSpace.FromWorld(e.Uv!, Row(e.AxisA), Row(e.AxisB), (normal.x, normal.y, normal.z), (origin.x, origin.y, origin.z));
        if (m == null) { return Matrix4x4.identity; }
        var result = new Matrix4x4();
        for (var i = 0; i < 16; i++) { result[i / 4, i % 4] = m[i]; }
        return result;
    }

    private static Vector3 Axis(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;

    // Where the lane's build grid lies on the texture, and how big one block (a map unit) is there.
    private static void GridOf(Entry e, Renderer decal)
    {
        var toLocal = decal.transform.worldToLocalMatrix;
        var bounds = decal.bounds;
        (float U, float V) Uv(float x, float z)
        {
            var local = toLocal.MultiplyPoint3x4(new Vector3(x, 0f, z));
            return e.Uv!.At(local[e.AxisA], local[e.AxisB]);
        }
        var corners = new List<(float U, float V)>();
        foreach (var r in SquareApi.GetBuildableAreas(Convert.ToUInt16(e.Lane)))
        {
            var cx = (r.BottomLeft.x + r.TopRight.x) / 2f;
            var cz = (r.BottomLeft.z + r.TopRight.z) / 2f;
            if (cx < bounds.min.x || cx > bounds.max.x || cz < bounds.min.z || cz > bounds.max.z) { continue; }
            corners.Add(Uv(r.BottomLeft.x, r.BottomLeft.z));
            corners.Add(Uv(r.TopRight.x, r.TopRight.z));
            corners.Add(Uv(r.BottomLeft.x, r.TopRight.z));
            corners.Add(Uv(r.TopRight.x, r.BottomLeft.z));
        }
        var (u0, v0, u1, v1) = LaneUnits.Grid(corners);
        e.Grid = new Vector4(u0, v0, u1, v1);
        var c = bounds.center;
        var at = Uv(c.x, c.z);
        var x1 = Uv(c.x + 1f, c.z);
        var z1 = Uv(c.x, c.z + 1f);
        e.Block = new Vector4(Mathf.Abs(x1.U - at.U) + Mathf.Abs(z1.U - at.U), Mathf.Abs(x1.V - at.V) + Mathf.Abs(z1.V - at.V), 0f, 0f);
    }

    // The decal's mesh in its own space, and whether it was made here. In a scene whose statics
    // are batched, the renderer draws one sub-mesh of the scene's combined mesh, whose vertices lie
    // in world space (the build batches with no root): copied whole, a lane's layer would draw
    // every static object of the scene. The 2v2 map batches as it loads, so its combined mesh can
    // be read and the decal's sub-mesh copied; the 4v4 map's batches are baked into the build and
    // cannot be read back, so its decals are drawn as what they are, Unity's built-in plane.
    // Null when it cannot be read.
    private static (Mesh Mesh, bool Made)? OwnMesh(Renderer decal)
    {
        var shared = decal.GetComponent<MeshFilter>()?.sharedMesh;
        if (shared == null) { return null; }
        var batched = decal.isPartOfStaticBatch && decal is MeshRenderer;
        var index = decal is MeshRenderer r ? r.subMeshStartIndex : -1;
        switch (DecalMesh.Source(batched, shared.isReadable, index, shared.subMeshCount))
        {
            case DecalMeshSource.Shared: return (shared, false);
            case DecalMeshSource.Plane: return BuiltinPlane() is { } plane ? (plane, false) : null;
        }
        var (used, triangles) = SubMesh.Of(shared.GetTriangles(index));
        var vertices = shared.vertices;
        var uvs = shared.uv;
        var mesh = new Mesh { name = decal.name + " (ProLeak)" };
        mesh.vertices = used.Select(i => decal.transform.InverseTransformPoint(vertices[i])).ToArray();
        mesh.uv = used.Select(i => i < uvs.Length ? uvs[i] : Vector2.zero).ToArray();
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        return (mesh, true);
    }

    private static Mesh? _plane;

    // Unity's built-in plane (the game's default resources), as a primitive is made with.
    private static Mesh? BuiltinPlane()
    {
        if (_plane != null) { return _plane; }
        var primitive = GameObject.CreatePrimitive(PrimitiveType.Plane);
        _plane = primitive.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(primitive);
        return _plane;
    }

    // A copy of the decal's plane just over it, drawn after it: with a copy of the decal's material,
    // or with the surface material given; a raised one stands that high over it, drawn after the
    // scene's solid models (LaneUnits.RaisedQueue).
    private static Renderer Layer(Renderer decal, Mesh mesh, int lane, Material? surface, float raised)
    {
        var copy = new GameObject("ProLeak lane shader " + lane.ToString(System.Globalization.CultureInfo.InvariantCulture));
        copy.layer = decal.gameObject.layer;
        var t = copy.transform;
        t.SetParent(decal.transform.parent, worldPositionStays: false);
        t.localPosition = decal.transform.localPosition;
        t.localRotation = decal.transform.localRotation;
        t.localScale = decal.transform.localScale;
        t.position += Vector3.up * (Lift + raised);
        copy.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = copy.AddComponent<MeshRenderer>();
        var queue = LaneUnits.RaisedQueue(LaneUnits.LayerQueue(decal.sharedMaterial.renderQueue), raised);
        if (surface != null) { surface.renderQueue = queue; }
        renderer.sharedMaterial = surface ?? new Material(decal.sharedMaterial) { renderQueue = queue };
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return renderer;
    }

    // The build grid drawn after the shader's layer (its planes, and the effect each holds), and
    // the build cursor's squares (the cells a fighter being placed takes) after it too, which
    // otherwise flicker in and out of the layer at the same height.
    private static void GridOver(int queue)
    {
        if (GridOverlays?.GetValue(null) is List<GameObject> grids) { DrawAfter(grids, queue); }
        if (BuildCursor?.GetValue(null) is { } aimer && BuildCursorCells?.GetValue(aimer) is List<GameObject> cells)
        {
            DrawAfter(cells, queue);
            foreach (var cell in cells)
            {
                if (cell == null) { continue; }
                var at = cell.transform.localPosition;
                if (at.y != CursorLift) { cell.transform.localPosition = new Vector3(at.x, CursorLift, at.z); }
            }
        }
    }

    private static void DrawAfter(List<GameObject> objects, int queue)
    {
        foreach (var o in objects)
        {
            if (o == null) { continue; }
            foreach (var r in o.GetComponentsInChildren<Renderer>(includeInactive: true))
            {
                if (r.sharedMaterial != null) { r.sharedMaterial.renderQueue = LaneUnits.GridQueue(r.sharedMaterial.renderQueue, queue); }
            }
        }
    }

    private void Draw(Entry e)
    {
        var m = e.Material!;
        var floor = LaneUnits.Floor(e.Originals);
        var count = Units(e);
        Look(e);
        Feed(m, e, floor, count);
        if (e.Surface)
        {
            m.SetMatrix("_LaneFromWorld", e.FromWorld);
            if (e.Display == null)
            {
                if (floor != null) { m.SetTexture("_MainTex", floor); }
                GridOver(m.renderQueue);
                return;
            }
        }
        e.Front ??= Target(e.Width, e.Height, e.Feedback);
        if (e.Feedback)
        {
            e.Back ??= Target(e.Width, e.Height, true);
            Graphics.Blit(e.Back, e.Front, m);
            (e.Front, e.Back) = (e.Back, e.Front);
        }
        else { Graphics.Blit(floor, e.Front, m); }
        Texture drawn = e.Feedback ? e.Back! : e.Front;
        if (e.Display != null)
        {
            Feed(e.Display, e, floor, count);
            if (e.Surface)
            {
                e.Display.SetMatrix("_LaneFromWorld", e.FromWorld);
                e.Display.SetTexture("_MainTex", drawn);
                GridOver(e.Display.renderQueue);
                return;
            }
            var first = e.Shown == null;
            e.Shown ??= Target(e.Width, e.Height, false);
            if (first || _drawEveryDisplay) { Graphics.Blit(drawn, e.Shown, e.Display); }
            else
            {
                e.ShowFrom = drawn;
                e.ShowPending = true;
            }
            drawn = e.Shown;
        }
        if (e.Layer == null) { return; }
        var layer = e.Layer.sharedMaterial;
        foreach (var p in e.Originals.Keys) { layer.SetTexture(p, drawn); }
        GridOver(layer.renderQueue);
    }

    // Before a camera culls: the displays of the lanes it sees that no camera has drawn this frame,
    // from this frame's state. The lanes' own look cameras see no layer.
    private void BeforeCull(Camera camera)
    {
        if (_entries.Count == 0 || _drawEveryDisplay) { return; }
        try
        {
            var placed = false;
            foreach (var e in _entries.Values)
            {
                if (!e.ShowPending || e.Layer == null || e.Shown == null || e.ShowFrom == null || e.Display == null) { continue; }
                if (camera == e.LookCamera || (camera.cullingMask & (1 << e.Layer.gameObject.layer)) == 0) { continue; }
                if (!placed)
                {
                    var view = camera.projectionMatrix * camera.worldToCameraMatrix;
                    for (var i = 0; i < 16; i++) { _view[i] = view[i / 4, i % 4]; }
                    placed = true;
                }
                var bounds = e.Layer.bounds;
                var (c, x) = (bounds.center, bounds.extents);
                if (!ViewBox.Seen(_view, (c.x, c.y, c.z), (x.x, x.y, x.z), ViewMargin)) { continue; }
                var was = RenderTexture.active;
                Graphics.Blit(e.ShowFrom, e.Shown, e.Display);
                RenderTexture.active = was;
                e.ShowPending = false;
            }
        }
        catch (Exception ex)
        {
            _drawEveryDisplay = true;
            _warn("lane shaders: drawing the displays before the cameras cull failed, drawing them every frame: " + ex);
        }
    }

    // What each of a lane's materials reads every frame: the time, the phase, the lane's skin, the
    // units on the lane (count of them, from Units), the grid and the values the plugin set.
    private void Feed(Material m, Entry e, Texture? floor, int count)
    {
        m.SetFloat("_LaneTime", Time.timeSinceLevelLoad);
        m.SetFloat("_Phase", VisibilityApi.CachedIsBattlePhase ? 1f : 0f);
        if (floor != null) { m.SetTexture("_Floor", floor); }
        m.SetFloat("_UnitCount", count);
        m.SetVectorArray("_Units", _units);
        m.SetVectorArray("_UnitsInfo", _info);
        m.SetFloat("_FallenCount", _fallenCount);
        m.SetVectorArray("_Fallen", _fallen);
        m.SetVectorArray("_FallenInfo", _fallenInfo);
        m.SetVector("_Grid", e.Grid);
        m.SetVector("_Block", e.Block);
        if (e.Look != null)
        {
            m.SetTexture("_LaneLook", e.Look);
            m.SetMatrix("_LaneLookFromLane", e.LookFromLane);
        }
        foreach (var kv in e.Values)
        {
            if (float.IsNaN(kv.Value.y)) { m.SetFloat(kv.Key, kv.Value.x); }
            else { m.SetVector(kv.Key, kv.Value); }
        }
    }

    // What the game draws on the lane under the shader's layer, from straight above and lit as the
    // scene is: the decal and the ground under it, without the units, the shaders' layers, the
    // build grid or the build cursor. Drawn for the materials that read _LaneLook, every LookEvery
    // frames.
    private void Look(Entry e)
    {
        var reads = (e.Material?.HasProperty("_LaneLook") ?? false) || (e.Display?.HasProperty("_LaneLook") ?? false);
        if (!reads || e.Decal == null) { return; }
        if (e.Look != null && --e.LookIn > 0) { return; }
        e.LookIn = LookEvery;
        var bounds = e.Decal.bounds;
        if (e.Look == null || e.LookCamera == null)
        {
            var width = Mathf.Clamp(Mathf.RoundToInt(bounds.size.x * LookTexels), 64, 2048);
            var height = Mathf.Clamp(Mathf.RoundToInt(bounds.size.z * LookTexels), 64, 2048);
            e.Look = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { wrapMode = TextureWrapMode.Clamp };
            e.Look.Create();
            var camera = new GameObject("ProLeak lane look " + e.Lane.ToString(System.Globalization.CultureInfo.InvariantCulture)).AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;
            camera.targetTexture = e.Look;
            var layers = 1 << e.Decal.gameObject.layer;
            foreach (var ground in Terrain.activeTerrains) { if (ground != null) { layers |= 1 << ground.gameObject.layer; } }
            camera.cullingMask = layers;
            e.LookCamera = camera;
        }
        var cam = e.LookCamera;
        cam.transform.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.max.y + 5f, bounds.center.z),
            Quaternion.LookRotation(Vector3.down, Vector3.forward));
        cam.orthographicSize = bounds.extents.z;
        cam.aspect = bounds.size.x / Mathf.Max(bounds.size.z, 1e-3f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = bounds.size.y + 35f;
        var hidden = new List<Renderer>();
        void Hide(GameObject? o)
        {
            if (o == null) { return; }
            foreach (var r in o.GetComponentsInChildren<Renderer>(includeInactive: false))
            {
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
            }
        }
        try
        {
            foreach (var other in _entries.Values) { Hide(other.Layer?.gameObject); }
            foreach (var id in World.GameWorld.LiveUnits()) { Hide(World.GameWorld.UnitObject(id)?.Container); }
            if (GridOverlays?.GetValue(null) is List<GameObject> grids) { foreach (var g in grids) { Hide(g); } }
            if (BuildCursor?.GetValue(null) is { } aimer && BuildCursorCells?.GetValue(aimer) is List<GameObject> cells) { foreach (var c in cells) { Hide(c); } }
            cam.Render();
        }
        finally
        {
            foreach (var r in hidden) { if (r != null) { r.forceRenderingOff = false; } }
        }
        // A lane point (u, v, height) to the world, through the camera, to its place on the look.
        var toTexture = Matrix4x4.TRS(new Vector3(0.5f, 0.5f, 0f), Quaternion.identity, new Vector3(0.5f, 0.5f, 1f));
        e.LookFromLane = toTexture * cam.projectionMatrix * cam.worldToCameraMatrix * e.FromWorld.inverse;
    }

    // The units the game draws over the lane's decal (LaneUnits): where each stands on its texture,
    // how fast it moves there, its footprint, whose it is (1 the lane's team, -1 the other side),
    // whether it flies and its type's value; and those that fell there in the last seconds
    // (LaneFallen): where, how long ago and their type's value, with what they were as they stood.
    private int Units(Entry e)
    {
        var bounds = e.Decal!.bounds;
        var toLocal = e.Decal.transform.worldToLocalMatrix;
        var dt = Mathf.Max(Time.deltaTime, 0.0001f);
        var clock = Time.timeSinceLevelLoad;
        var count = 0;
        _fallenCount = 0;
        var seen = new HashSet<short>();
        foreach (var id in World.GameWorld.LiveUnits())
        {
            var t = World.GameWorld.UnitObject(id)?.Container?.transform;
            if (t == null) { continue; }
            var flags = Snapshot.UnitProperties[id].Flags.Get();
            var dead = (flags & TargetFilter.Dead) != 0;
            var type = Snapshot.UnitProperties[id].UnitType.Get() ?? "";
            if (!LaneUnits.Fed((flags & TargetFilter.Hidden) != 0, false, t.gameObject.activeInHierarchy, ModelScale(type))) { continue; }
            if (dead ? _fallenCount == LaneFallen.Most : count == MostUnits) { continue; }
            var p = t.position;
            if (p.x < bounds.min.x || p.x > bounds.max.x || p.z < bounds.min.z || p.z > bounds.max.z) { continue; }
            var local = toLocal.MultiplyPoint3x4(p);
            var (u, v) = e.Uv!.At(local[e.AxisA], local[e.AxisB]);
            seen.Add(id);
            var reach = toLocal.MultiplyVector(new Vector3(UnitRadius, 0f, 0f));
            var (ru, _) = e.Uv.Along(reach[e.AxisA], reach[e.AxisB]);
            var owner = Snapshot.UnitProperties[id].Owner.Get();
            var info = LaneUnits.Info(ru, owner == e.Lane || PlayerApi.IsPlayerAlly(owner, Convert.ToUInt16(e.Lane)), (flags & TargetFilter.Air) != 0,
                LaneUnits.ValueOf(e.UnitValues, type));
            var row = new Vector4(info.Radius, info.Side, info.Flying, info.Value);
            if (e.Fallen.Seen(id, dead, clock) is { } since)
            {
                _fallen[_fallenCount] = new Vector4(u, v, since, info.Value);
                _fallenInfo[_fallenCount++] = row;
            }
            if (dead)
            {
                e.Moves.Fell(id);
                continue;
            }
            var (du, dv) = e.Moves.Seen(id, u, v, dt);
            _units[count] = new Vector4(u, v, du, dv);
            _info[count] = row;
            count++;
        }
        e.Moves.Keep(seen);
        e.Fallen.Keep(seen);
        for (var i = count; i < MostUnits; i++)
        {
            _units[i] = Vector4.zero;
            _info[i] = Vector4.zero;
        }
        for (var i = _fallenCount; i < LaneFallen.Most; i++)
        {
            _fallen[i] = Vector4.zero;
            _fallenInfo[i] = Vector4.zero;
        }
        return count;
    }

    private readonly Dictionary<string, float> _modelScales = new(StringComparer.Ordinal);

    // The map's modelscale of a unit type, read once.
    private float ModelScale(string type)
    {
        if (!_modelScales.TryGetValue(type, out var scale))
        {
            float read = type.Length == 0 ? 0f : MapApi.Get("units", type, "modelscale");
            _modelScales[type] = scale = read;
        }
        return scale;
    }

    // A texture a material draws into, empty (transparent black) to start with: a new render
    // texture's contents are undefined, and a material that keeps its state reads them back.
    private static RenderTexture Target(int width, int height, bool feedback)
    {
        var rt = new RenderTexture(width, height, 0, feedback ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32) { wrapMode = TextureWrapMode.Clamp };
        rt.Create();
        var was = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = was;
        return rt;
    }

    private static void Restore(Entry e)
    {
        if (e.Layer != null)
        {
            // A surface material stays the entry's own until it stops.
            if (!e.Surface) { UnityEngine.Object.Destroy(e.Layer.sharedMaterial); }
            UnityEngine.Object.Destroy(e.Layer.gameObject);
        }
        e.Layer = null;
        if (e.Own != null) { UnityEngine.Object.Destroy(e.Own); }
        e.Own = null;
        if (e.Shaped != null) { UnityEngine.Object.Destroy(e.Shaped); }
        e.Shaped = null;
    }

    /// <summary>Stops every shader, the lanes back to their own skins alone.</summary>
    public void Clear()
    {
        foreach (var id in _entries.Keys.ToList()) { Stop(id); }
    }
}
