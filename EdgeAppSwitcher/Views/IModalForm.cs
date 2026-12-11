namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): share owned-window close handling between settings and menu editing.
public interface IModalForm
{
    Action? CloseRequested { get; set; }
    Task CancelAsync();
}
