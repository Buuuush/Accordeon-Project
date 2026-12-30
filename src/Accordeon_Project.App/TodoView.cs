using Accordeon_Project.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Accordeon_Project.App;

public sealed class TodoView : UserControl, IViewLifecycle
{
    public void OnEnter() => Refresh();

    public void OnLeave() { } // rien à arrêter : la page « Suivi » n'écoute rien
    readonly TextBlock progressText = new();
    readonly ProgressBar progress = new() { Maximum = 100 };
    readonly ComboBox filter = new() { Header = "Afficher", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly StackPanel list = new() { Spacing = 4 };
    readonly TextBox title = new() { Header = "Titre" };
    readonly TextBox description = new() { Header = "Description", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 90 };
    readonly TextBox feature = new() { Header = "Fonctionnalité" };
    readonly ComboBox status = new() { Header = "État", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly ComboBox priority = new() { Header = "Priorité", HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly StackPanel subTasks = new() { Spacing = 4 };
    readonly TextBox newSubTask = new() { PlaceholderText = "Nouvelle sous-tâche" };
    readonly Button delete = new() { Content = "Supprimer" };
    readonly TextBlock message = new() { TextWrapping = TextWrapping.Wrap };
    TodoItem current = new();
    List<SubTask> draft = [];

    public TodoView()
    {
        filter.Items.Add("Tout");
        foreach (var s in TodoList.Statuses) { filter.Items.Add(s); status.Items.Add(s); }
        foreach (var p in TodoList.Priorities) priority.Items.Add(p);
        filter.SelectedIndex = 0;
        filter.SelectionChanged += (_, _) => Refresh();

        var add = new Button { Content = "Nouvelle tâche" };
        add.Click += (_, _) => Edit(new TodoItem());
        var addSub = new Button { Content = "Ajouter la sous-tâche" };
        addSub.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(newSubTask.Text)) return;
            draft.Add(new SubTask { Title = newSubTask.Text.Trim() });
            newSubTask.Text = "";
            DrawSubTasks();
        };
        var save = new Button { Content = "Enregistrer", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
        save.Click += (_, _) => Save();
        delete.Click += (_, _) => Delete();

        var left = new StackPanel { Spacing = 8 };
        foreach (UIElement e in new UIElement[] { progressText, progress, filter, add, list }) left.Children.Add(e);
        var right = new StackPanel { Spacing = 8 };
        foreach (UIElement e in new UIElement[] { title, description, feature, status, priority, subTasks, newSubTask, addSub, save, delete, message }) right.Children.Add(e);

        var grid = new Grid { Padding = new Thickness(24), ColumnSpacing = 24 };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var leftScroll = new ScrollViewer { Content = left };
        var rightScroll = new ScrollViewer { Content = right };
        Grid.SetColumn(rightScroll, 1);
        grid.Children.Add(leftScroll);
        grid.Children.Add(rightScroll);
        Content = Responsive.Wrap(grid, 700);
        Edit(new TodoItem());
    }

    public void Refresh()
    {
        progress.Value = Store.Todo.Percent;
        progressText.Text = $"Avancement du projet : {Store.Todo.Percent} %";
        list.Children.Clear();
        var shown = Store.Todo.Items
            .Where(i => filter.SelectedIndex == 0 || i.Status == (string)filter.SelectedItem)
            .OrderBy(i => Array.IndexOf(TodoList.Statuses, i.Status))
            .ThenBy(i => Array.IndexOf(TodoList.Priorities, i.Priority));
        foreach (var item in shown)
        {
            string done = item.SubTasks.Count == 0 ? "" : $" · {item.SubTasks.Count(s => s.Done)}/{item.SubTasks.Count}";
            var row = new Button
            {
                Content = new TextBlock { Text = $"{item.Title}\n{item.Status} · {item.Priority} · {item.Feature}{done}", TextWrapping = TextWrapping.Wrap },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
            };
            row.Click += (_, _) => Edit(item);
            list.Children.Add(row);
        }
    }

    /// <summary>Le formulaire travaille sur une copie : rien ne change avant « Enregistrer ».</summary>
    void Edit(TodoItem item)
    {
        current = item;
        title.Text = item.Title;
        description.Text = item.Description;
        feature.Text = item.Feature;
        status.SelectedItem = item.Status;
        priority.SelectedItem = item.Priority;
        draft = item.SubTasks.Select(s => new SubTask { Title = s.Title, Done = s.Done }).ToList();
        delete.Content = "Supprimer";
        message.Text = "";
        DrawSubTasks();
        title.StartBringIntoView();
    }

    void DrawSubTasks()
    {
        subTasks.Children.Clear();
        foreach (var sub in draft)
        {
            var box = new CheckBox { Content = sub.Title, IsChecked = sub.Done };
            box.Click += (_, _) => sub.Done = box.IsChecked == true;
            var remove = new Button { Content = "Retirer" };
            remove.Click += (_, _) => { draft.Remove(sub); DrawSubTasks(); };
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            line.Children.Add(box);
            line.Children.Add(remove);
            subTasks.Children.Add(line);
        }
    }

    void Save()
    {
        if (string.IsNullOrWhiteSpace(title.Text)) { message.Text = "Donnez un titre à la tâche."; return; }
        current.Title = title.Text.Trim();
        current.Description = description.Text;
        current.Feature = feature.Text.Trim();
        current.Status = (string)status.SelectedItem;
        current.Priority = (string)priority.SelectedItem;
        current.SubTasks = draft.Select(s => new SubTask { Title = s.Title, Done = s.Done }).ToList();
        try { Store.Todo.UpsertAsync(current); message.Text = "Tâche enregistrée."; }
        catch (Exception e) { message.Text = $"Non enregistrée : {e.Message}"; }
        Refresh();
    }

    void Delete()
    {
        if (!Store.Todo.Items.Contains(current)) return;
        if ((string)delete.Content != "Confirmer la suppression") { delete.Content = "Confirmer la suppression"; return; }
        try { Store.Todo.DeleteAsync(current); Edit(new TodoItem()); }
        catch (Exception e) { message.Text = $"Non supprimée : {e.Message}"; }
        Refresh();
    }
}
