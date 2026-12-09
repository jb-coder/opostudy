using Android.Widget;

using Microsoft.Maui.Handlers;

namespace OpoStudy.Mobile;

/// <summary>
/// The native selectors (<c>MauiPicker</c>, <c>MauiDatePicker</c>, <c>MauiTimePicker</c>) are <c>EditText</c>s with the Android underline and
/// tint as background. They always live inside a <c>SelectField</c>, which draws the frame, so the native background goes away (and with it
/// the padding it carried). The value may wrap instead of being cut with an ellipsis, so it stays readable with a large font.
/// Accessibility needs no delegate: MAUI's semantics make an EditText with a description announce "description, text" (label and value),
/// and the control is clickable (its dialog opens on tap).
/// </summary>
internal static class SelectFieldPlatform
{
    public static void Register()
    {
        PickerHandler.Mapper.AppendToMapping("SelectField", (handler, _) => Apply(handler.PlatformView));
        DatePickerHandler.Mapper.AppendToMapping("SelectField", (handler, _) => Apply(handler.PlatformView));
        TimePickerHandler.Mapper.AppendToMapping("SelectField", (handler, _) => Apply(handler.PlatformView));
    }

    private static void Apply(EditText editText)
    {
        editText.Background = null;
        editText.SetSingleLine(false);
        editText.SetMaxLines(int.MaxValue);
        editText.Ellipsize = null;
    }
}
