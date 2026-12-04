#if ANDROID
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
#endif

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>
/// Makes the native view of a control a clickable, focusable button for the screen reader (TalkBack says "botón" and double tap clicks).
/// The description is read through <c>description</c> each time the accessibility node is built, because controls whose properties are
/// set in XAML got them before the handler existed and the native view ended up without it. When <c>canClick</c> says the control is not
/// actionable, the node keeps its description but is a plain focusable view: no click action, not clickable, not a "botón". No-op outside Android.
/// </summary>
internal sealed class NativeButton(Func<string> description, Action onClick, Func<bool>? canClick = null)
{
#if ANDROID
    private Android.Views.View? _native;

    /// <summary>Call from <c>OnHandlerChanged</c> with the control's current handler (null when detached).</summary>
    public void Attach(IElementHandler? handler)
    {
        if (_native is not null)
        {
            _native.Click -= OnNativeClick;
            _native = null;
        }

        if (handler?.PlatformView is not Android.Views.View view)
        {
            return;
        }

        _native = view;
        view.Focusable = true;
        view.Click += OnNativeClick;
        ViewCompat.SetAccessibilityDelegate(view, new ButtonAccessibilityDelegate(description, IsActionable));
        Refresh();
    }

    private bool IsActionable() => canClick?.Invoke() ?? true;

    /// <summary>Call when the actionable state or the description changes: updates the native view and tells the reader the node changed.</summary>
    public void Refresh()
    {
        if (_native is not { } view)
        {
            return;
        }

        view.Clickable = IsActionable();
        view.SendAccessibilityEvent(Android.Views.Accessibility.EventTypes.WindowContentChanged);
    }

    private void OnNativeClick(object? sender, EventArgs e) => onClick();

    private sealed class ButtonAccessibilityDelegate(Func<string> description, Func<bool> actionable) : AccessibilityDelegateCompat
    {
        public override void OnInitializeAccessibilityNodeInfo(Android.Views.View? host, AccessibilityNodeInfoCompat? info)
        {
            base.OnInitializeAccessibilityNodeInfo(host, info);
            HideChildren(host);
            if (info is null)
            {
                return;
            }

            info.ContentDescription = description();
            if (actionable())
            {
                info.ClassName = "android.widget.Button";
                info.Clickable = true;
                info.AddAction(AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick);
            }
            else
            {
                info.ClassName = "android.widget.TextView";
                info.Clickable = false;
                info.RemoveAction(AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick);
            }
        }

        /// <summary>
        /// The description already says everything the children show, so they must not be separate nodes for the reader. Done here
        /// because the children exist only after the handler connects, and this runs each time the node is built.
        /// </summary>
        private static void HideChildren(Android.Views.View? host)
        {
            if (host is not Android.Views.ViewGroup group)
            {
                return;
            }

            for (var i = 0; i < group.ChildCount; i++)
            {
                group.GetChildAt(i)?.ImportantForAccessibility = Android.Views.ImportantForAccessibility.NoHideDescendants;
            }
        }
    }
#else
    /// <summary>Call from <c>OnHandlerChanged</c>; nothing to do outside Android.</summary>
    public void Attach(IElementHandler? handler)
    {
    }

    /// <summary>Nothing to do outside Android.</summary>
    public void Refresh()
    {
    }
#endif
}
