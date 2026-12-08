using System.Windows;
using System.Windows.Threading;
using KanbanApp.ViewModels;
using KanbanApp.Services;

namespace KanbanApp;

// A task the board refused to finish because it waits on an open task (MainViewModel.DoneRefused): one message for however
// many were refused in one go - a dragged group, Mark All Done - shown over the window in use once the move is over.
public partial class MainWindow
{
    private readonly List<CardViewModel> _doneRefused = [];

    private void QueueDoneRefused(CardViewModel card)
    {
        if (_doneRefused.Contains(card)) return;
        _doneRefused.Add(card);
        if (_doneRefused.Count > 1) return; // already queued

        Dispatcher.BeginInvoke(new Action(() =>
        {
            var cards = _doneRefused.ToList();
            _doneRefused.Clear();
            if (DataContext is not MainViewModel viewModel) return;
            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? this;
            Dialogs.Tell(owner, "Waiting on Another Task", viewModel.DoneRefusedMessage(cards), DialogTone.Warning);
        }), DispatcherPriority.Background);
    }
}
