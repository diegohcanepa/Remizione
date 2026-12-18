using System;

namespace Engendro
{
    // AnalogButtonSide
    public enum AnalogButtonSide { Left, Right }

    // AnimationDirection
    public enum AnimationDirection { Forward, Reverse }

    // AudioCategories
    [Flags]
    public enum AudioCategories
    {
        None = 0,
        FX = 1,
        Ambience = 2,
        Voice = 4,
        Music = 8,
        All = FX | Ambience | Voice | Music
    }

    // AudioCategoryName
    public enum AudioCategoryName { FX, Ambience, Voice, Music }

    // CameraShakeState
    public enum CameraShakeState { None, X, Y, XY }

    // FadeMode
    public enum FadeMode { In, Out }

    // FadeState
    public enum FadeState { None, In, Out }

    // FramePosition
    public enum FramePosition { First, Next, Previous, Last, Random }

    // GamePadThumbStick
    public enum GamePadThumbStick { Left, Right }

    // GamePadStyle
    public enum GamePadStyle { Xbox, XBoxOne, XBoxSeries, PlayStation, PlayStation4, PlayStation5, NintendoSwitch }

    // HandleInputResult
    public enum HandleInputResult { Handled, Unhandled }

    // HorizontalAlignment
    public enum HorizontalAlignment { Left, Center, Right }

    // InputMethod
    public enum InputMethod { None, Mouse, GamePad, Keyboard }

    // LoadState
    public enum LoadState { Unloaded, Loading, Loaded }

    // ModifiersKey
    [Flags]
    public enum ModifiersKey { None = 0, Alt = 1, Control = 2, Shift = 4 }

    // MouseButton
    public enum MouseButton { None, Left, Right }

    // PlacementMode
    public enum PlacementMode { Relative, Absolute }

    // PolygonOrientation
    public enum PolygonOrientation { Clockwise, CounterClockwise }

    // RectanglePoint
    public enum RectanglePoint { LeftTop, Top, RightTop, Left, Center, Right, LeftBottom, Bottom, RightBottom }

    // RunningPlatform
    public enum RunningPlatform { Unknown, NintendoSwitch, PlayStation4, PlayStation5, XboxOne, XboxSeries, Windows }

    // RunningState
    public enum RunningState { Stopped, Running, Paused }

    // ScrollLock
    public enum ScrollLock { None, Horizontal, Vertical, All }

    // SoundScope
    public enum SoundScope { Scene, Global }

    // SoundPopMode
    public enum SoundPopMode { Cyclic, Random }

    // StopBehavior
    public enum StopBehavior { AsIs, ForceComplete }

    // SwitchState
    public enum SwitchState { Off, On }

    // TransformChange
    public enum TransformChange { Altitude, BoundingBox, Effects, PivotOrigin, Position, Rotation, Scale }

    // TransitionState
    public enum TransitionState { In, Out }

    // TweenStyle
    public enum TweenStyle { Linear, ElasticIn, ElasticOut, ElasticInOut, QuadraticIn, QuadraticOut, QuadraticInOut, CubicIn, CubicOut, CubicInOut, QuarticIn, QuarticOut, QuarticInOut, QuinticIn, QuinticOut, QuinticInOut, SineIn, SineOut, SineInOut }

    // VertexType
    public enum VertexType { Concave, Convex }

    // VerticalAlignment
    public enum VerticalAlignment { Top, Center, Bottom }

    // ZoomState
    public enum ZoomState { None, In, Out }
}