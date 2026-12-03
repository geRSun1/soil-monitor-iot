using LibraryManagement.Business;

namespace LibraryManagement.WinForms;

public sealed class ReceiptForm : Form
{
    public ReceiptForm(ILibraryService service, long? id, DateTime? date = null, string note = "")
    {
        Text = id.HasValue ? "Sửa phiếu nhập #" + id : "Tạo phiếu nhập";
        Size = new Size(850, 530);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10);
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(10), WrapContents = true };
        var importedAt = new DateTimePicker { Width = 150, Format = DateTimePickerFormat.Short, Value = date ?? DateTime.Today };
        var notes = new TextBox { Width = 300, Text = note };
        header.Controls.AddRange([new Label { Text = "Ngày nhập", AutoSize = true }, importedAt,
            new Label { Text = "Ghi chú", AutoSize = true }, notes]);
        var grid = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = true, AllowUserToDeleteRows = true, RowHeadersVisible = true };
        grid.Columns.Add(new DataGridViewComboBoxColumn { Name = "Book", HeaderText = "Đầu sách",
            DataSource = service.BookOptions(), DisplayMember = "Text", ValueMember = "Id" });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Quantity", HeaderText = "Số lượng (1–1000)" });
        if (id.HasValue)
            foreach (var line in service.ReceiptLines(id.Value)) grid.Rows.Add(line.BookId, line.Quantity);
        grid.DataError += (_, e) => { e.ThrowException = false; MessageBox.Show("Vui lòng chọn đầu sách và nhập số lượng nguyên."); };
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(10) };
        var save = new Button { Text = "Lưu phiếu", Width = 130, Height = 34 };
        var cancel = new Button { Text = "Hủy", Width = 100, Height = 34, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) =>
        {
            try
            {
                grid.EndEdit();
                var lines = new List<ReceiptLine>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.IsNewRow) continue;
                    var bookId = Convert.ToString(row.Cells["Book"].Value);
                    if (string.IsNullOrWhiteSpace(bookId) || !int.TryParse(Convert.ToString(row.Cells["Quantity"].Value), out int quantity))
                        throw new InvalidOperationException("Mỗi dòng cần đầu sách và số lượng nguyên.");
                    lines.Add(new ReceiptLine(bookId, quantity));
                }
                service.SaveReceipt(id, importedAt.Value, notes.Text, lines);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Không thể lưu"); }
        };
        footer.Controls.AddRange([save, cancel]);
        Controls.Add(grid);
        Controls.Add(header);
        Controls.Add(footer);
        CancelButton = cancel;
    }
}
