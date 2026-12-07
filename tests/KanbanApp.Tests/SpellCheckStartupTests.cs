using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Services;
using KanbanApp.ViewModels;
using KanbanApp.Views;

namespace KanbanApp.Tests;

// Windows takes about 0.2 s to set up each dictionary of each spell-checked box when its spell check starts, which made
// the task window slow to open (3+ s for a task with 7 sub-tasks). So: one combined file per box when it has a list of
// its own and the user's words; the Task and Notes boxes start once the window is drawn; a sub-task's box starts when it
// is first clicked into. Attaching the lists while spell check is off costs nothing, so they are attached from the start.
[Collection(WpfCollection.Name)]
public sealed class SpellCheckStartupTests(WpfDispatcherFixture wpf) : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private MainViewModel OpenBoard()
    {
        DropFileForNewTaskTests.EnsureAppResources();
        return new(new DatabaseService(_temp.File("board.db")));
    }

    private static void Idle(Window window)
    {
        var frame = new DispatcherFrame();
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    [Fact]
    public void TheTaskAndNotesBoxes_StartSpellCheck_OnlyOnceTheWindowIsDrawn() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard()) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, ShowActivated = false };

        Assert.False(SpellCheck.GetIsEnabled(window.DetailsTextBox));
        Assert.False(SpellCheck.GetIsEnabled(window.NotesEditor.TextBox));
        Assert.NotEmpty(SpellCheck.GetCustomDictionaries(window.DetailsTextBox));   // the lists are there already
        Assert.NotEmpty(SpellCheck.GetCustomDictionaries(window.NotesEditor.TextBox));

        window.Show();
        Idle(window);

        Assert.True(SpellCheck.GetIsEnabled(window.DetailsTextBox));
        Assert.True(SpellCheck.GetIsEnabled(window.NotesEditor.TextBox));
        window.Close();
    });

    [Fact]
    public void ASubTask_StartsSpellCheck_WhenFirstClickedInto() => wpf.Run(() =>
    {
        var window = new AddTaskWindow(OpenBoard());
        var add = typeof(AddTaskWindow).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Single(m => m.Name == "AddSubTaskRow" && m.GetParameters().Length >= 2 && m.GetParameters()[0].ParameterType == typeof(string));
        var arguments = add.GetParameters().Select((p, i) => i == 0 ? "Ring the suplier" : i == 1 ? (object)false : p.DefaultValue).ToArray();
        add.Invoke(window, arguments);
        var box = Find<TextBox>(window.SubTasksPanel).Last();

        Assert.False(SpellCheck.GetIsEnabled(box));

        box.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, box) { RoutedEvent = Keyboard.GotKeyboardFocusEvent });

        Assert.True(SpellCheck.GetIsEnabled(box));
    });

    [Fact]
    public void ABoxWithAListOfItsOwn_AndTheUsersWords_GetsOneFileWithBoth() => wpf.Run(() =>
    {
        var folder = _temp.File("words");
        var dictionary = new UserDictionary(folder);
        File.WriteAllText(_temp.File("american.lex"), "color\r\ncolors\r\n");
        var american = new Uri(_temp.File("american.lex"));
        var box = new TextBox();

        dictionary.Attach(box, american);
        Assert.Equal([american], SpellCheck.GetCustomDictionaries(box).Cast<Uri>());     // no words yet: its own list alone

        dictionary.Set("zorbulax\nPayWorks");
        var combined = dictionary.CombinedPath([american]);
        Assert.Equal([new Uri(combined)], SpellCheck.GetCustomDictionaries(box).Cast<Uri>());
        Assert.Equal(["color", "colors", "PayWorks", "payworks", "zorbulax"], File.ReadAllLines(combined));

        dictionary.Add("Kefron");                                                         // a word added later is in it too
        Assert.Contains("Kefron", File.ReadAllLines(combined));

        dictionary.Set("");
        Assert.Equal([american], SpellCheck.GetCustomDictionaries(box).Cast<Uri>());
    });

    private static IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            if (child is T t) yield return t;
            foreach (var d in Find<T>(child)) yield return d;
        }
    }
}
