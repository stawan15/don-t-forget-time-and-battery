using System;

namespace DontForgetTimeAndBattery.Overlay.Modules;

/// <summary>Smooth 150 ms entrance/exit animator for Fade and Slide transitions.</summary>
public sealed class OverlayAnimator
{
    /// <summary>Duration of fade/slide transitions in seconds (~150 ms).</summary>
    public const float TransitionDurationSeconds = 0.15f;

    /// <summary>Slide distance at 1x scale in UI pixels.</summary>
    public const float SlideDistancePixels = 8f;

    private float _progress = 1f;
    private bool _initialized;

    /// <summary>Raw linear progress from 0 (hidden) to 1 (fully shown).</summary>
    public float Progress => this._progress;

    /// <summary>Eased opacity in [0, 1].</summary>
    public float Opacity => EaseOutCubic(this._progress);

    /// <summary>Whether the overlay is visible enough to be drawn this frame.</summary>
    public bool ShouldDraw => this._progress > 0.001f;

    /// <summary>Snap immediately to the target visibility state (used on initial launch or Animation=None).</summary>
    public void Snap(bool visible)
    {
        this._progress = visible ? 1f : 0f;
        this._initialized = true;
    }

    /// <summary>Advance animation state toward <paramref name="targetVisible"/>.</summary>
    public void Update(float deltaSeconds, bool targetVisible, OverlayAnimationKind animationKind)
    {
        if (!this._initialized)
        {
            // When loading into a save with Fade/Slide enabled, animate cleanly in from 0.
            this._progress = (targetVisible && animationKind == OverlayAnimationKind.None) ? 1f : 0f;
            this._initialized = true;
        }

        if (animationKind == OverlayAnimationKind.None)
        {
            this._progress = targetVisible ? 1f : 0f;
            return;
        }

        float step = Math.Clamp(deltaSeconds, 0f, 0.1f) / TransitionDurationSeconds;
        this._progress = targetVisible
            ? Math.Min(1f, this._progress + step)
            : Math.Max(0f, this._progress - step);
    }

    /// <summary>Vertical pixel offset for the Slide animation (0 for None or Fade).</summary>
    public float GetVerticalOffset(float scale, bool anchorBottom, OverlayAnimationKind animationKind)
    {
        if (animationKind != OverlayAnimationKind.Slide)
            return 0f;

        float remaining = 1f - this.Opacity;
        float distance = SlideDistancePixels * scale * remaining;
        return anchorBottom ? distance : -distance;
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - Math.Clamp(t, 0f, 1f);
        return 1f - inv * inv * inv;
    }
}
