using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class NoteEditorPage : ViewModelPage
{
    public NoteEditorPage(NoteEditorViewModel viewModel, ILogger<NoteEditorPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }

    /// <summary>Android back button: same confirmation as "Cancelar".</summary>
    protected override bool OnBackButtonPressed()
    {
        if (BindingContext is NoteEditorViewModel { CancelCommand: { } cancel })
        {
            cancel.Execute(null);
        }

        return true;
    }
}
