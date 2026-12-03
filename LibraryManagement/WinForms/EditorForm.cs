using LibraryManagement.Business;

namespace LibraryManagement.WinForms;

public sealed class LoginForm : Form
{
    public LoginForm(ILibraryService service)
    {
        Text = "Đăng nhập thư viện";
        Size = new Size(440, 290);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10);
        var id = new TextBox { Left = 150, Top = 35, Width = 235 };
        var password = new TextBox { Left = 150, Top = 85, Width = 235, UseSystemPasswordChar = true };
        var login = new Button { Text = "Đăng nhập", Left = 150, Top = 140, Width = 140, Height = 36 };
        Controls.AddRange([new Label { Text = "Mã thủ thư", Left = 25, Top = 38, AutoSize = true }, id,
            new Label { Text = "Mật khẩu", Left = 25, Top = 88, AutoSize = true }, password, login]);
        login.Click += (_, _) =>
        {
            try
            {
                if (service.Login(id.Text, password.Text)) { DialogResult = DialogResult.OK; Close(); }
                else MessageBox.Show("Mã thủ thư hoặc mật khẩu không đúng.");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi đăng nhập"); }
        };
        AcceptButton = login;
    }
}
public record Field(string Key, string Label, string Value = "", List<Option>? Options = null, bool ReadOnly = false, bool Secret = false);

public sealed class EditorForm : Form
{
    private readonly Dictionary<string, Control> inputs = [];
    public string Value(string key) => inputs[key] is ComboBox combo
        ? Convert.ToString(combo.SelectedValue) ?? "" : inputs[key].Text;

    public EditorForm(string title, IEnumerable<Field> fields, Action<EditorForm> save)
    {
        Text = title;
        Width = 600;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10);
        var list = fields.ToList();
        Height = list.Count * 50 + 150;
        int top = 20;
        foreach (var field in list)
        {
            var label = new Label { Text = field.Label, Left = 20, Top = top + 4, Width = 155 };
            Control input;
            if (field.Options != null)
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                    DisplayMember = "Text", ValueMember = "Id", DataSource = field.Options };
                if (field.Value != "") combo.SelectedValue = field.Value;
                input = combo;
            }
            else input = new TextBox { Text = field.Value, ReadOnly = field.ReadOnly, UseSystemPasswordChar = field.Secret };
            input.SetBounds(180, top, 375, 30);
            input.Enabled = !field.ReadOnly;
            inputs.Add(field.Key, input);
            Controls.AddRange([label, input]);
            top += 50;
        }
        var ok = new Button { Text = "Lưu", Left = 340, Top = top + 10, Width = 100, Height = 35 };
        var cancel = new Button { Text = "Hủy", Left = 450, Top = top + 10, Width = 100, Height = 35, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) =>
        {
            try { save(this); DialogResult = DialogResult.OK; Close(); }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Không thể lưu"); }
        };
        Controls.AddRange([ok, cancel]);
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
