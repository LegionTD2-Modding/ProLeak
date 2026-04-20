using System;
using Assets;
using Assets.Features.Gameplay;
using Assets.States.Components;
using Coherent.UIGT;
using UnityEngine;
using aag.Natives;

namespace ProLeak.Game.Ui;

/// <summary>
/// A page of ProLeak's drawn on the map, the way the game draws an emote there: a copy of its
/// emote ping showing ProLeak's page in place of the emote's. On the ground, or in the overview as
/// the game's stream view shows a spectator's emote: floating, in the layer the life bars are drawn
/// in over every pane, unlit, and drawn by one pane only (<see cref="PaneOwner"/>). It keeps the
/// emote's size for the camera's height. Main thread.
/// </summary>
internal sealed class GroundView
{
    private const string Prefab = "Extra/EmotePing";
    // An emote stands this high, a stream spectator's higher (EmoteIconHandler).
    private const float Ground = 0.1f;
    private const float Floating = 3f;
    private const string Lit = "Coherent/TransparentDiffuse";
    private const string Unlit = "Coherent/TransparentUnlit";
    // The emote ping's own size, from the camera's height (EmoteIconHandler.AdaptToCamera).
    private const float LowestCamera = 6f;
    private const float HighestCamera = 24f;
    private static readonly Vector3 Hidden = new(500f, 500f, 500f);

    private readonly GameObject _holder;
    private readonly CoherentUIGTView _view;
    private readonly float _degrees;
    private readonly int _layer;
    private readonly float _scale;
    private Action<View>? _waiting;

    private GroundView(GameObject holder, CoherentUIGTView view, float degrees, float scale)
    {
        _holder = holder;
        _view = view;
        _degrees = degrees;
        _layer = holder.layer;
        _scale = scale;
    }

    /// <summary>
    /// A copy of the game's emote ping showing <paramref name="page"/> (from the UI's root), at
    /// <paramref name="scale"/> times an emote's size, hidden until placed; null when the game has
    /// no emote ping. Its own handler goes, so no emote reaches it and the game's events about its
    /// player never ask for a player it does not have.
    /// </summary>
    public static GroundView? Create(string name, string page, float scale = 1f)
    {
        var holder = Extensions.LoadObject(Prefab);
        if (holder == null) { return null; }
        holder.name = name;
        var degrees = 0f;
        if (holder.GetComponent<EmoteIconHandler>() is { } handler)
        {
            degrees = handler.degrees;
            UnityEngine.Object.DestroyImmediate(handler);
        }
        if (holder.GetComponent<CoherentUIGTView>() is not { } view)
        {
            UnityEngine.Object.Destroy(holder);
            return null;
        }
        var own = view.Page ?? "";
        view.Page = own.Substring(0, own.LastIndexOf('/') + 1) + page;
        holder.SetParent(SceneManagement.UI_Objects);
        holder.transform.position = Hidden;
        return new GroundView(holder, view, degrees, scale);
    }

    public bool Gone => _holder == null;

    /// <summary>Stands at <paramref name="ground"/>, as the view in use shows emotes (the overview: floating).</summary>
    public void Place(Vector3 ground)
    {
        var stream = SpectatorOverview.Shown;
        _holder.transform.position = ground + new Vector3(0f, stream ? Floating : Ground, 0f);
        _holder.layer = stream ? Helpers.LayerToInt(ClickLayer.Floating) : _layer;
        if (_holder.GetComponent<Renderer>() is { } renderer && renderer.material != null && Shader.Find(stream ? Unlit : Lit) is { } shader)
        {
            renderer.material.shader = shader;
        }
    }

    public void Hide() => _holder.transform.position = Hidden;

    /// <summary>Sends the page an event, once the page can take it.</summary>
    public void Say(Action<View> say)
    {
        if (_view.IsReadyForBindings && _view.View != null) { say(_view.View); }
        else { _waiting = say; }
    }

    /// <summary>Each frame: what waited for the page goes; the view faces and sizes as an emote does.</summary>
    public void Tick()
    {
        if (_waiting is { } waiting && _view.IsReadyForBindings && _view.View != null)
        {
            _waiting = null;
            waiting(_view.View);
        }
        _holder.transform.rotation = Quaternion.Euler(_degrees, 0f, 0f);
        var size = Mathf.Clamp(GameCamera.CameraPosition.y, LowestCamera, HighestCamera) * global::Assets.Presets.Emote_Scaling_Size * _scale;
        _holder.transform.localScale = new Vector3(-0.01f, 0.01f, 0.01f) * size;
    }

    public void Destroy()
    {
        if (_holder != null) { UnityEngine.Object.Destroy(_holder); }
    }
}
