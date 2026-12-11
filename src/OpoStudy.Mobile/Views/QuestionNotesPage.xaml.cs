using Microsoft.Extensions.Logging;

using OpoStudy.Mobile.Core.ViewModels;

namespace OpoStudy.Mobile.Views;

public partial class QuestionNotesPage : ViewModelPage
{
    public QuestionNotesPage(QuestionNotesViewModel viewModel, ILogger<QuestionNotesPage> logger) : base(viewModel, logger)
    {
        InitializeComponent();
    }
}
