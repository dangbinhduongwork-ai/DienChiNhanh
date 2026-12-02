using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using DienChiNhanh.Data.Models;
using DienChiNhanh.Desktop.Printing;

namespace DienChiNhanh.Desktop.Views;

public partial class InvoicePrintPreviewWindow : Window
{
    private readonly InvoiceDetailDto _invoice;

    public InvoicePrintPreviewWindow(InvoiceDetailDto invoice)
    {
        InitializeComponent();
        _invoice = invoice;
        DocumentViewer.Document = InvoiceDocumentBuilder.BuildA4Document(invoice);
    }

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        var printDialog = new PrintDialog();
        if (printDialog.ShowDialog() != true)
        {
            return;
        }

        // Tạo FlowDocument mới đúng kích thước vùng in của máy in đã chọn
        var printDoc = InvoiceDocumentBuilder.BuildA4Document(_invoice);
        printDoc.PageWidth = printDialog.PrintableAreaWidth;
        printDoc.PageHeight = printDialog.PrintableAreaHeight;
        printDoc.ColumnWidth = printDialog.PrintableAreaWidth;

        var paginator = ((IDocumentPaginatorSource)printDoc).DocumentPaginator;
        printDialog.PrintDocument(paginator, $"PhieuTienDien-{_invoice.InvoiceNumber}");
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
