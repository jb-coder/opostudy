using System.Windows.Input;

namespace OpoStudy.Mobile.Views.Controls;

/// <summary>Dismissible "new version" notice with a download action and a close action. The page binds the text and both commands.</summary>
public partial class UpdateNotice : ContentView
{
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(UpdateNotice), string.Empty);

    public static readonly BindableProperty DownloadCommandProperty =
        BindableProperty.Create(nameof(DownloadCommand), typeof(ICommand), typeof(UpdateNotice));

    public static readonly BindableProperty DismissCommandProperty =
        BindableProperty.Create(nameof(DismissCommand), typeof(ICommand), typeof(UpdateNotice));

    public UpdateNotice()
    {
        InitializeComponent();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ICommand? DownloadCommand
    {
        get => (ICommand?)GetValue(DownloadCommandProperty);
        set => SetValue(DownloadCommandProperty, value);
    }

    public ICommand? DismissCommand
    {
        get => (ICommand?)GetValue(DismissCommandProperty);
        set => SetValue(DismissCommandProperty, value);
    }
}
