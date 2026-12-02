using System.Windows;
using DienChiNhanh.Data.Models;
using DienChiNhanh.Desktop.Views;

namespace DienChiNhanh.Desktop.Services;

public interface IUserDialogService
{
    bool Confirm(string title, string message);
    void ShowInfo(string title, string message);
    void ShowInvoicePrintPreview(InvoiceDetailDto invoice);
}

public sealed class WpfUserDialogService : IUserDialogService
{
    public bool Confirm(string title, string message)
    {
        var result = MessageBox.Show(
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);

        return result == MessageBoxResult.Yes;
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    public void ShowInvoicePrintPreview(InvoiceDetailDto invoice)
    {
        var window = new InvoicePrintPreviewWindow(invoice)
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}
