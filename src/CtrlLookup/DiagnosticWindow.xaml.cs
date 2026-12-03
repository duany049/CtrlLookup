using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using CtrlLookup.Dictionary;

namespace CtrlLookup;

public partial class DiagnosticWindow : Window
{
    private readonly DiagnosticLog _log;

    internal DiagnosticWindow(DiagnosticLog log)
    {
        _log = log;
        InitializeComponent();
        RefreshLog();
    }

    internal void RefreshLog()
    {
        var entries = _log.Snapshot();
        LogText.Text = string.Join(Environment.NewLine, entries);
        LogText.ScrollToEnd();
        CopyButton.IsEnabled = entries.Length != 0;
        Feedback.Text = entries.Length == 0 ? "暂无日志" : $"显示最近 {entries.Length} 条";
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => RefreshLog();

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(LogText.Text);
            Feedback.Text = "已复制到剪贴板";
        }
        catch (ExternalException)
        {
            Feedback.Text = "剪贴板暂不可用，请重试";
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        Close();
    }
}
