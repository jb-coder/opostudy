using System.Runtime.CompilerServices;

using AndroidX.RecyclerView.Widget;

using Microsoft.Maui.Controls.Handlers.Items;

using AView = Android.Views.View;

namespace OpoStudy.Mobile;

/// <summary>
/// MAUI makes the container of every CollectionView item clickable and focusable even without selection. The container has no name,
/// so TalkBack and the keyboard stop twice on each row: on the empty container and on the row's own button. In lists without selection
/// the container is taken out of the focus order and of the accessibility tree; its children stay accessible.
/// </summary>
internal static class CollectionItemFocus
{
    private static readonly ConditionalWeakTable<RecyclerView, ItemListener> Listeners = [];

    public static void Register() =>
        CollectionViewHandler.Mapper.AppendToMapping("NoItemFocus", (handler, view) =>
        {
            if (Listeners.TryGetValue(handler.PlatformView, out _))
            {
                return;
            }

            var listener = new ItemListener(new WeakReference<CollectionView>(view));
            Listeners.Add(handler.PlatformView, listener);
            handler.PlatformView.AddOnChildAttachStateChangeListener(listener);
        });

    // The selection mode is read each time an item is attached, so a list that changes it later is handled too.
    private sealed class ItemListener(WeakReference<CollectionView> collection) : Java.Lang.Object, RecyclerView.IOnChildAttachStateChangeListener
    {
        public void OnChildViewAttachedToWindow(AView view)
        {
            if (!collection.TryGetTarget(out var list) || list.SelectionMode != SelectionMode.None)
            {
                return;
            }

            view.Clickable = false;
            view.Focusable = false;
            view.ImportantForAccessibility = Android.Views.ImportantForAccessibility.No;
        }

        public void OnChildViewDetachedFromWindow(AView view)
        {
        }
    }
}