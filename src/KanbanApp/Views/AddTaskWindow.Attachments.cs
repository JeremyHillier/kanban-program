using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KanbanApp.Models;
using KanbanApp.Services;
using KanbanApp.ViewModels;

namespace KanbanApp.Views;

// The task's attached files: the rows, adding by file picker, drag and drop or a pasted
// screenshot, and on close removing any file pasted in this session that didn't get saved.
public partial class AddTaskWindow
{
    private void AddAttachmentRow(AttachmentViewModel attachment)
    {
        // Transparent rather than no background, so a right-click anywhere on the row opens its menu.
        var row = new Grid { Margin = new Thickness(0, 0, 0, 6), Tag = attachment, Background = Brushes.Transparent };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        FrameworkElement preview;
        if (attachment.IsImage && File.Exists(attachment.FilePath))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 40;
                bitmap.UriSource = new Uri(attachment.FilePath);
                bitmap.EndInit();
                preview = new Image { Source = bitmap, Width = 40, Height = 40, Stretch = Stretch.UniformToFill, Margin = new Thickness(0, 0, 8, 0) };
            }
            catch
            {
                preview = new TextBlock { Text = "🖼", FontSize = 20, Width = 40, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            }
        }
        else
        {
            preview = new TextBlock { Text = AttachmentPaths.IsFolder(attachment.FilePath) ? "📁" : "📄", FontSize = 20, Width = 40, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        }
        Grid.SetColumn(preview, 0);
        preview.Cursor = Cursors.Hand;
        preview.MouseLeftButtonUp += (_, _) => OpenAttachment(attachment.FilePath);

        var nameText = new TextBlock
        {
            Text = attachment.DisplayName,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            Cursor = Cursors.Hand,
            ToolTip = $"{attachment.FilePath}\nClick to open. Right-click to copy, save a copy or show it in its folder."
        };
        nameText.MouseLeftButtonUp += (_, _) => OpenAttachment(attachment.FilePath);
        Grid.SetColumn(nameText, 1);

        var deleteButton = new Button
        {
            Width = 26,
            Height = 26,
            Padding = new Thickness(0), // the whole button, so the mark sits in its middle
            Margin = new Thickness(6, 0, 0, 0),
            Background = (Brush)FindResource("ButtonBackgroundBrush"),
            Foreground = (Brush)FindResource("PrimaryTextBrush"),
            ToolTip = "Remove attachment"
        };
        ButtonGlyph.SetShape(deleteButton, ButtonGlyphShape.Cross);
        Grid.SetColumn(deleteButton, 2);
        deleteButton.Click += (_, _) => AttachmentsPanel.Children.Remove(row);

        row.Children.Add(preview);
        row.Children.Add(nameText);
        row.Children.Add(deleteButton);
        AttachAttachmentMenu(row, attachment);
        AttachmentsPanel.Children.Add(row);
    }

    private static void OpenAttachment(string path)
    {
        if (!AttachmentPaths.Exists(path))
        {
            Dialogs.Tell(ActiveWindow, "File Not Found",
                "This attachment can no longer be found.\n\nIt may have been moved, renamed or deleted, or be on a drive that is not connected.", DialogTone.Warning, path);
            return;
        }

        // A folder opens in Explorer; only a file can be a program.
        if (!AttachmentPaths.IsFolder(path) && AttachmentFiles.CanRunAProgram(path)
            && !Dialogs.Confirm(ActiveWindow, AttachmentFiles.ProgramQuestion(path)))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Dialogs.Tell(ActiveWindow, "Could Not Open", "Windows could not open this attachment. There may be no program set up for this kind of file.",
                DialogTone.Error, $"{path}\n\n{ex.Message}");
        }
    }

    // The window a message about an attachment belongs over: whichever of the app's windows is in front.
    private static Window? ActiveWindow => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);

    private void AddFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose a File to Attach",
            Filter = "All Files (*.*)|*.*",
            InitialDirectory = Directory.Exists(_viewModel.LinkedFilesDefaultPath) ? _viewModel.LinkedFilesDefaultPath : null
        };

        if (dialog.ShowDialog() != true) return;

        string destPath;
        try
        {
            destPath = OutlookDragDropHelper.CopyFileIntoAttachmentsDir(dialog.FileName, _viewModel.AttachmentsDir);
        }
        catch (Exception ex)
        {
            Dialogs.Tell(this, "Could Not Attach", "The file could not be copied into the attachments folder, so it was not attached.", DialogTone.Error, ex.Message);
            return;
        }

        _sessionPastedFilePaths.Add(destPath);

        var attachment = new AttachmentViewModel(new CardAttachment
        {
            FilePath = destPath,
            DisplayName = Path.GetFileName(destPath),
            AddedDate = DateTime.Now
        });
        AddAttachmentRow(attachment);
    }

    // A file or an email dragged anywhere on the window is attached, as if dropped on the Attachments box. That includes
    // the Task and Notes boxes, which would otherwise paste an email's From, Subject and other lines in as text, so these
    // are the window's Preview handlers and act before any box does. Only the Link box keeps a real file or folder from
    // Explorer, as the task's link (LinkTextBox_PreviewDrop). Simple View hides the attachments, so there nothing is taken.
    // The Attachments box lights up while a file is held over the window, and the Secondary tab, where attachments are
    // listed, comes forward afterwards so the new row can be seen.
    private void Window_FileDragOver(object sender, DragEventArgs e)
    {
        if (!TakesAsAttachment(e)) return;
        e.Effects = _simplified ? DragDropEffects.None : DragDropEffects.Copy;
        AttachmentsDropTarget.Tag = _simplified ? null : "Over";
        e.Handled = true;
    }

    private void Window_FileDragLeave(object sender, DragEventArgs e) => AttachmentsDropTarget.Tag = null;

    private void Window_FileDrop(object sender, DragEventArgs e)
    {
        AttachmentsDropTarget.Tag = null;
        if (!TakesAsAttachment(e)) return;
        e.Handled = true;
        if (_simplified) return;
        if (OutlookDragDropHelper.ReadDroppedFiles(this, e.Data, _viewModel.AttachmentsDir) is not { } files) return;

        AddDroppedRows(files);
        ShowSecondaryTab();
    }

    private bool TakesAsAttachment(DragEventArgs e) => TakesAsAttachment(e.Data, IsWithin(e.OriginalSource, WebsiteUrlTextBox));

    // Anything that is a file or an email, except a real file over the Link box. Plain text dragged in is left to the boxes.
    internal static bool TakesAsAttachment(IDataObject data, bool overLinkBox) =>
        OutlookDragDropHelper.HasDroppableFiles(data)
        && !(overLinkBox && data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 });

    private static bool IsWithin(object? source, DependencyObject container)
    {
        for (var item = source as DependencyObject; item is not null;
             item = item is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(item) : LogicalTreeHelper.GetParent(item))
        {
            if (ReferenceEquals(item, container)) return true;
        }
        return false;
    }

    // Files dropped on the board outside a card, for a new task (MainWindow.FileDrop): attached as if dropped here. The
    // window changes to the full view, where attachments are listed; the Main tab stays in front for the task itself.
    // The task starts with the first file's email subject or name (DroppedFiles.TaskName), ready to change. The opening
    // state is taken on Loaded, after this, so cancelling straight away asks nothing.
    public void AttachDroppedFiles(IEnumerable<(string FilePath, string DisplayName, bool WasSaved)> files)
    {
        var dropped = files.ToList();
        if (_simplified) ApplyViewMode(false);
        if (dropped.Count > 0 && string.IsNullOrWhiteSpace(DetailsTextBox.Text))
        {
            DetailsTextBox.Text = DroppedFiles.TaskName(dropped[0].FilePath, dropped[0].DisplayName);
            DetailsTextBox.CaretIndex = DetailsTextBox.Text.Length;
        }
        AddDroppedRows(dropped);
    }

    // A copy the app made is removed again on close if the task is not saved (OnClosed).
    private void AddDroppedRows(IEnumerable<(string FilePath, string DisplayName, bool WasSaved)> files)
    {
        foreach (var file in files)
        {
            if (file.WasSaved)
            {
                _sessionPastedFilePaths.Add(file.FilePath);
            }

            AddAttachmentRow(new AttachmentViewModel(new CardAttachment
            {
                FilePath = file.FilePath,
                DisplayName = file.DisplayName,
                AddedDate = DateTime.Now
            }));
        }
    }

    private void PasteScreenshot_Click(object sender, RoutedEventArgs e)
    {
        if (!Clipboard.ContainsImage())
        {
            Dialogs.Tell(this, "No Image Found",
                "There is no picture on the clipboard.\n\nCopy a screenshot first, for example with the Snipping Tool (Windows+Shift+S) or Print Screen, then try again.");
            return;
        }

        BitmapSource? image;
        try
        {
            image = Clipboard.GetImage();
        }
        catch (Exception ex)
        {
            Dialogs.Tell(this, "Could Not Paste", "The picture on the clipboard could not be read, so nothing was attached.", DialogTone.Error, ex.Message);
            return;
        }

        if (image is null) return;

        var attachmentsDir = _viewModel.AttachmentsDir;
        Directory.CreateDirectory(attachmentsDir);

        var fileName = $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
        var filePath = Path.Combine(attachmentsDir, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            encoder.Save(stream);
        }

        _sessionPastedFilePaths.Add(filePath);

        var attachment = new AttachmentViewModel(new CardAttachment
        {
            FilePath = filePath,
            DisplayName = fileName,
            AddedDate = DateTime.Now
        });
        AddAttachmentRow(attachment);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        var survivingPaths = SelectedAttachments.Select(a => a.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var path in _sessionPastedFilePaths)
        {
            if (survivingPaths.Contains(path)) continue;
            try { AttachmentPaths.Delete(path); } catch { /* best effort */ }
        }
    }
}
