using System.Collections;
using System.Text;
using LibraryManagement.Business;

namespace LibraryManagement.WinForms;

public sealed class MainForm : Form
{
    private readonly ILibraryService service;
    private readonly UserSession session;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    public bool LoggedOut { get; private set; }

    public MainForm(ILibraryService service, UserSession session)
    {
        this.service = service;
        this.session = session;
        Text = "Quản lý thư viện - " + session.Name;
        Size = new Size(1250, 760);
        MinimumSize = new Size(950, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        var menu = new MenuStrip();
        var account = new ToolStripMenuItem("Tài khoản");
        account.DropDownItems.Add("Đổi mật khẩu", null, (_, _) => Guard(ChangePassword));
        account.DropDownItems.Add("Đăng xuất", null, (_, _) => { LoggedOut = true; Close(); });
        menu.Items.Add(account);
        Controls.Add(tabs);
        Controls.Add(menu);
        MainMenuStrip = menu;

        Crud("Loại sách", service.Categories, EditCategory, service.DeleteCategory);
        Crud("Đầu sách", service.Books, EditBook, service.DeleteBook);
        Crud("Độc giả", service.Readers, EditReader, service.DeleteReader);
        ReceiptPage();
        CopyPage();
        LoanPage();
        ReportPage();
    }

    private static void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
    private static string Cell(DataGridViewRow? row, string key) =>
        row == null ? "" : Convert.ToString(row.Cells[key].Value) ?? "";
    private static DataGridViewRow Selected(DataGridView grid) =>
        grid.CurrentRow ?? throw new InvalidOperationException("Hãy chọn một dòng.");
    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, RowHeadersVisible = false,
        BackgroundColor = Color.White, AutoGenerateColumns = true
    };
    private (DataGridView, FlowLayoutPanel) Page(string title)
    {
        var page = new TabPage(title);
        var grid = Grid();
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8), WrapContents = true };
        page.Controls.Add(grid);
        page.Controls.Add(bar);
        tabs.TabPages.Add(page);
        return (grid, bar);
    }
    private static void Button(FlowLayoutPanel bar, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Padding = new Padding(6, 2, 6, 2) };
        button.Click += (_, _) => Guard(action);
        bar.Controls.Add(button);
    }
    private void Crud(string title, Func<object> load, Action<DataGridViewRow?> edit, Action<string> delete)
    {
        var (grid, bar) = Page(title);
        void Refresh() { grid.DataSource = load(); }
        Button(bar, "Thêm", () => { edit(null); Refresh(); });
        Button(bar, "Sửa", () => { edit(Selected(grid)); Refresh(); });
        Button(bar, "Xóa", () =>
        {
            var id = Cell(Selected(grid), "Ma");
            if (MessageBox.Show("Xóa " + id + "?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            { delete(id); Refresh(); }
        });
        Button(bar, "Tải lại", Refresh);
        tabs.Selecting += (_, e) => { if (e.TabPage == grid.Parent) Guard(Refresh); };
        Guard(Refresh);
    }
    private void EditCategory(DataGridViewRow? row)
    {
        using var dialog = new EditorForm("Loại sách", [
            new("id", "Mã loại", Cell(row, "Ma"), ReadOnly: row != null),
            new("description", "Mô tả", Cell(row, "MoTa"))
        ], form => service.SaveCategory(form.Value("id"), form.Value("description"), row == null));
        dialog.ShowDialog(this);
    }
    private void EditBook(DataGridViewRow? row)
    {
        using var dialog = new EditorForm("Đầu sách", [
            new("id", "Mã đầu sách", Cell(row, "Ma"), ReadOnly: row != null),
            new("title", "Tiêu đề", Cell(row, "TieuDe")),
            new("publisher", "Nhà xuất bản", Cell(row, "NhaXuatBan")),
            new("author", "Tác giả", Cell(row, "TacGia")),
            new("category", "Loại sách", Cell(row, "MaLoai"), service.CategoryOptions())
        ], form => service.SaveBook(form.Value("id"), form.Value("title"), form.Value("publisher"),
            form.Value("author"), form.Value("category"), row == null));
        dialog.ShowDialog(this);
    }
    private void EditReader(DataGridViewRow? row)
    {
        using var dialog = new EditorForm("Độc giả", [
            new("id", "Mã độc giả", Cell(row, "Ma"), ReadOnly: row != null),
            new("name", "Tên độc giả", Cell(row, "Ten")),
            new("course", "Khóa học", Cell(row, "KhoaHoc")),
            new("type", "Loại độc giả", Cell(row, "Loai") == "Cán bộ/giáo viên" ? "1" : "0",
                [new("0", "Sinh viên"), new("1", "Cán bộ/giáo viên")])
        ], form => service.SaveReader(form.Value("id"), form.Value("name"), form.Value("course"),
            int.Parse(form.Value("type")), row == null));
        dialog.ShowDialog(this);
    }
    private void ReceiptPage()
    {
        var (grid, bar) = Page("Phiếu nhập");
        void Refresh() { grid.DataSource = service.Receipts(); }
        Button(bar, "Thêm phiếu", () => { using var form = new ReceiptForm(service, null); form.ShowDialog(this); Refresh(); });
        Button(bar, "Sửa / xem chi tiết", () =>
        {
            var row = Selected(grid);
            using var form = new ReceiptForm(service, long.Parse(Cell(row, "Ma")),
                (DateTime)row.Cells["NgayNhap"].Value, Cell(row, "GhiChu"));
            form.ShowDialog(this);
            Refresh();
        });
        Button(bar, "Xóa phiếu", () =>
        {
            long id = long.Parse(Cell(Selected(grid), "Ma"));
            if (MessageBox.Show("Xóa phiếu và các bản sao chưa mượn?", "Xác nhận", MessageBoxButtons.YesNo) == DialogResult.Yes)
            { service.DeleteReceipt(id); Refresh(); }
        });
        Button(bar, "Tải lại", Refresh);
        tabs.Selecting += (_, e) => { if (e.TabPage == grid.Parent) Guard(Refresh); };
        Guard(Refresh);
    }
    private void CopyPage()
    {
        var (grid, bar) = Page("Bản sao");
        void Refresh() { grid.DataSource = service.Copies(); }
        Button(bar, "Đánh dấu hỏng", () => { service.SetCopyStatus(Cell(Selected(grid), "Ma"), 2); Refresh(); });
        Button(bar, "Đưa về sẵn sàng", () => { service.SetCopyStatus(Cell(Selected(grid), "Ma"), 0); Refresh(); });
        Button(bar, "Tải lại", Refresh);
        tabs.Selecting += (_, e) => { if (e.TabPage == grid.Parent) Guard(Refresh); };
        Guard(Refresh);
    }
    private void LoanPage()
    {
        var (grid, bar) = Page("Mượn trả");
        void Refresh() { grid.DataSource = service.Loans(); }
        Button(bar, "Cho mượn", () =>
        {
            using var form = new EditorForm("Mượn sách (tối đa 3 cuốn, hạn tối đa 14 ngày)", [
                new("reader", "Độc giả", Options: service.ReaderOptions()),
                new("copy", "Bản sao", Options: service.AvailableCopyOptions()),
                new("due", "Hạn trả (yyyy-MM-dd)", DateTime.Today.AddDays(14).ToString("yyyy-MM-dd"))
            ], input =>
            {
                if (!DateTime.TryParseExact(input.Value("due"), "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var due))
                    throw new InvalidOperationException("Hạn trả cần có định dạng yyyy-MM-dd.");
                service.Borrow(input.Value("copy"), input.Value("reader"), due);
            });
            form.ShowDialog(this);
            Refresh();
        });
        Button(bar, "Nhận trả", () => Return(false));
        Button(bar, "Nhận trả sách hỏng", () => Return(true));
        void Return(bool damaged)
        {
            long id = long.Parse(Cell(Selected(grid), "Ma"));
            if (MessageBox.Show("Xác nhận trả phiếu #" + id + (damaged ? " (sách hỏng)?" : "?"),
                "Trả sách", MessageBoxButtons.YesNo) == DialogResult.Yes)
            { service.Return(id, damaged); Refresh(); }
        }
        Button(bar, "Tải lại", Refresh);
        tabs.Selecting += (_, e) => { if (e.TabPage == grid.Parent) Guard(Refresh); };
        Guard(Refresh);
    }
    private void ReportPage()
    {
        var (grid, bar) = Page("Thống kê / Nợ sách");
        var count = new NumericUpDown { Minimum = 1, Maximum = 1000, Value = 10, Width = 65 };
        var reader = new TextBox { Width = 115, PlaceholderText = "Mã độc giả" };
        var course = new TextBox { Width = 110, PlaceholderText = "Khóa học" };
        var overdue = new CheckBox { Text = "Chỉ quá hạn", AutoSize = true };
        bar.Controls.Add(new Label { Text = "Top", AutoSize = true });
        bar.Controls.Add(count);
        Button(bar, "Sách mượn nhiều", () => grid.DataSource = service.TopBooks((int)count.Value));
        bar.Controls.AddRange([reader, course, overdue]);
        Button(bar, "Độc giả còn nợ", () => grid.DataSource = service.Outstanding(reader.Text, course.Text, overdue.Checked));
        Button(bar, "Xuất CSV", () => Export(grid));
    }
    private static void Export(DataGridView grid)
    {
        if (grid.Rows.Count == 0) throw new InvalidOperationException("Chưa có dữ liệu để xuất.");
        using var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "ThongKe.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        // Tránh Excel diễn giải dữ liệu người dùng nhập thành công thức.
        static string Quote(string value)
        {
            if (value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') ||
                value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@')) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
        var lines = new List<string> { string.Join(",", columns.Select(c => Quote(c.HeaderText))) };
        foreach (DataGridViewRow row in grid.Rows)
            lines.Add(string.Join(",", columns.Select(c => Quote(Convert.ToString(row.Cells[c.Index].Value) ?? ""))));
        File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true));
        MessageBox.Show("Đã xuất dữ liệu.");
    }
    private void ChangePassword()
    {
        using var form = new EditorForm("Đổi mật khẩu", [
            new("old", "Mật khẩu cũ", Secret: true),
            new("new", "Mật khẩu mới", Secret: true),
            new("confirm", "Nhập lại", Secret: true)
        ], input =>
        {
            if (input.Value("new") != input.Value("confirm")) throw new InvalidOperationException("Hai mật khẩu mới không khớp.");
            service.ChangePassword(input.Value("old"), input.Value("new"));
        });
        form.ShowDialog(this);
    }
}
