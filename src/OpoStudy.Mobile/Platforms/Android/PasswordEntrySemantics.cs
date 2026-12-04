using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;

using Microsoft.Maui.Handlers;

namespace OpoStudy.Mobile;

/// <summary>
/// For an Entry with <c>SemanticProperties.Description</c>, MAUI builds the accessibility text as "description, text". In a password field
/// that puts the password in clear text in the accessibility tree, which any accessibility service can read (a native Android password field
/// never exposes its text). Password entries get their own delegate instead: the native node (text hidden by Android) plus the description as
/// hint (and as text while the field is empty, as Android does with a hint), so TalkBack still says "Contraseña". It runs after MAUI's
/// semantics mapping, so it replaces MAUI's delegate.
/// </summary>
internal static class PasswordEntrySemantics
{
    public static void Register()
    {
        EntryHandler.Mapper.AppendToMapping(nameof(IView.Semantics), Apply);
        EntryHandler.Mapper.AppendToMapping(nameof(IEntry.IsPassword), OnIsPasswordChanged);
    }

    // When a field stops being a password field, MAUI's own semantics come back.
    private static void OnIsPasswordChanged(IEntryHandler handler, IEntry entry)
    {
        if (entry.IsPassword)
        {
            Apply(handler, entry);
        }
        else
        {
            ViewCompat.SetAccessibilityDelegate(handler.PlatformView, null);
            handler.UpdateValue(nameof(IView.Semantics));
        }
    }

    private static void Apply(IEntryHandler handler, IEntry entry)
    {
        if (entry.IsPassword)
        {
            ViewCompat.SetAccessibilityDelegate(handler.PlatformView, new PasswordDelegate(() => entry.Semantics?.Description));
        }
    }

    private sealed class PasswordDelegate(Func<string?> description) : AccessibilityDelegateCompat
    {
        public override void OnInitializeAccessibilityNodeInfo(Android.Views.View? host, AccessibilityNodeInfoCompat? info)
        {
            base.OnInitializeAccessibilityNodeInfo(host, info);
            if (info is not null && description() is { Length: > 0 } name)
            {
                info.HintText = name;

                // Like a native field with a hint: while empty, the node's text is the hint.
                if (host is Android.Widget.TextView { Text.Length: 0 })
                {
                    info.Text = name;
                }
            }
        }
    }
}