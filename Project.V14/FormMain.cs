using System.Data;
using Project.V14.Lib;

namespace Project.V14;

public class FormMain_TSS : Form
{
    private readonly DataService ds = new();
    private DataTable table;
    private string? filePath;
    private bool changed;

    private readonly DataGridView dataGridViewRoutes_TSS = new() { Name = "dataGridViewRoutes_TSS", Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = SystemColors.Window };
    private readonly Panel panelShowChart_TSS = new() { Name = "panelShowChart_TSS", Dock = DockStyle.Fill };
    private readonly Label labelShowStats_TSS = new() { Name = "labelShowStats_TSS", Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6) };
    private readonly ToolStripTextBox textBoxInputSearch_TSS = new() { Name = "textBoxInputSearch_TSS", ToolTipText = "Поиск по тексту" };
    private readonly ToolStripComboBox comboBoxSelectType_TSS = new() { Name = "comboBoxSelectType_TSS", ToolTipText = "Фильтр по виду транспорта", DropDownStyle = ComboBoxStyle.DropDownList };

    public FormMain_TSS()
    {
        Name = "FormMain_TSS";
        Text = "Городской транспорт";
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1100, 650);
        MinimumSize = new Size(800, 500);
        StartPosition = FormStartPosition.CenterScreen;

        var menu = new MenuStrip { Name = "menuStripMain_TSS" };
        var file = new ToolStripMenuItem("Файл") { Name = "menuItemShowFile_TSS" };
        file.DropDownItems.Add(new ToolStripMenuItem("Открыть", null, (s, e) => OpenFile(), Keys.Control | Keys.O) { Name = "menuItemOpenFile_TSS" });
        file.DropDownItems.Add(new ToolStripMenuItem("Сохранить", null, (s, e) => SaveFile(), Keys.Control | Keys.S) { Name = "menuItemSaveFile_TSS" });
        file.DropDownItems.Add(new ToolStripMenuItem("Выход", null, (s, e) => Close()) { Name = "menuItemCloseApp_TSS" });
        var help = new ToolStripMenuItem("Справка") { Name = "menuItemShowHelp_TSS" };
        help.DropDownItems.Add(new ToolStripMenuItem("Руководство", null, (s, e) => ShowInfo("FormGuide_TSS", "Руководство пользователя",
            "1. «Открыть» загружает CSV.\n2. «Добавить» создаёт строку, ячейки редактируются двойным щелчком.\n3. «Удалить» убирает выделенные строки.\n4. Поиск и список видов фильтруют таблицу.\n5. Щелчок по заголовку сортирует.\n6. «Сохранить» записывает все данные в файл."), Keys.F1) { Name = "menuItemShowGuide_TSS" });
        help.DropDownItems.Add(new ToolStripMenuItem("О программе", null, (s, e) => ShowInfo("FormAbout_TSS", "О программе",
            "Городской транспорт, вариант 14\nСпринт 7\nРазработчик: Тиньков С.С.")) { Name = "menuItemShowAbout_TSS" });
        menu.Items.AddRange(new ToolStripItem[] { file, help });

        var tools = new ToolStrip { Name = "toolStripMain_TSS" };
        AddButton(tools, "buttonOpenFile_TSS", "Открыть", "Открыть CSV-файл", OpenFile);
        AddButton(tools, "buttonSaveFile_TSS", "Сохранить", "Сохранить в CSV", SaveFile);
        AddButton(tools, "buttonAddRoute_TSS", "Добавить", "Добавить маршрут", AddRoute);
        AddButton(tools, "buttonDeleteRoute_TSS", "Удалить", "Удалить выделенные строки", DeleteRoute);
        tools.Items.Add(new ToolStripLabel("Поиск:") { Name = "labelShowSearch_TSS" });
        tools.Items.Add(textBoxInputSearch_TSS);
        tools.Items.Add(comboBoxSelectType_TSS);

        var layout = new TableLayoutPanel { Name = "tableLayoutPanelMain_TSS", Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        layout.Controls.Add(dataGridViewRoutes_TSS);
        layout.Controls.Add(labelShowStats_TSS);
        layout.Controls.Add(panelShowChart_TSS);

        Controls.Add(layout);
        Controls.Add(tools);
        Controls.Add(menu);
        MainMenuStrip = menu;

        new ToolTip().SetToolTip(dataGridViewRoutes_TSS, "Двойной щелчок: редактирование, заголовок: сортировка");
        new ToolTip().SetToolTip(panelShowChart_TSS, "Количество маршрутов по видам транспорта");

        textBoxInputSearch_TSS.TextChanged += (s, e) => ApplyFilter();
        comboBoxSelectType_TSS.SelectedIndexChanged += (s, e) => ApplyFilter();
        panelShowChart_TSS.Paint += DrawChart;
        panelShowChart_TSS.Resize += (s, e) => panelShowChart_TSS.Invalidate();
        dataGridViewRoutes_TSS.DataError += (s, e) => MessageBox.Show("Неверное значение. Дата: дд.мм.гггг, время: целое число > 0.", "Ошибка ввода");
        FormClosing += (s, e) => e.Cancel = !ConfirmDiscard();

        table = ds.CreateTable();
        var start = Path.Combine(AppContext.BaseDirectory, "routes.csv");
        if (File.Exists(start)) LoadFile(start); else Bind(table);
    }

    private static void AddButton(ToolStrip tools, string name, string text, string tip, Action action)
    {
        var button = new ToolStripButton(text) { Name = name, ToolTipText = tip };
        button.Click += (s, e) => action();
        tools.Items.Add(button);
    }

    private void Bind(DataTable data)
    {
        table = data;
        changed = false;
        dataGridViewRoutes_TSS.DataSource = table.DefaultView;
        table.RowChanged += (s, e) => { changed = true; UpdateInfo(); };
        table.RowDeleted += (s, e) => { changed = true; UpdateInfo(); };
        textBoxInputSearch_TSS.Text = "";
        FillTypes();
        UpdateInfo();
    }

    private void FillTypes()
    {
        comboBoxSelectType_TSS.Items.Clear();
        comboBoxSelectType_TSS.Items.Add("Все");
        foreach (var type in new[] { "Автобус", "Трамвай", "Троллейбус", "Метро" }
            .Union(table.Rows.Cast<DataRow>().Where(r => r.RowState != DataRowState.Deleted).Select(r => r[0].ToString()!)))
            comboBoxSelectType_TSS.Items.Add(type);
        comboBoxSelectType_TSS.SelectedIndex = 0;
    }

    private void ApplyFilter()
    {
        dataGridViewRoutes_TSS.EndEdit();
        table.DefaultView.RowFilter = ds.BuildFilter(textBoxInputSearch_TSS.Text, comboBoxSelectType_TSS.Text is "" ? "Все" : comboBoxSelectType_TSS.Text);
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        var st = ds.GetStats(table.DefaultView.Cast<DataRowView>().Select(r => (int)r[5]).ToArray());
        labelShowStats_TSS.Text = $"Маршрутов: {st.Count}   Время в пути, мин: сумма {st.Sum}, среднее {st.Average:F1}, min {st.Min}, max {st.Max}";
        panelShowChart_TSS.Invalidate();
    }

    private void DrawChart(object? sender, PaintEventArgs e)
    {
        var groups = table.DefaultView.Cast<DataRowView>().GroupBy(r => r[0].ToString()).ToList();
        if (groups.Count == 0) return;
        int width = panelShowChart_TSS.Width / groups.Count;
        int height = panelShowChart_TSS.Height - 45;
        int max = groups.Max(g => g.Count());
        for (int i = 0; i < groups.Count; i++)
        {
            int h = Math.Max(1, height * groups[i].Count() / max);
            int x = i * width + width / 4;
            e.Graphics.FillRectangle(Brushes.SteelBlue, x, height - h + 20, width / 2, h);
            e.Graphics.DrawString(groups[i].Count().ToString(), Font, Brushes.Black, x, height - h);
            e.Graphics.DrawString(groups[i].Key, Font, Brushes.Black, x, height + 22);
        }
    }

    private bool ConfirmDiscard()
    {
        dataGridViewRoutes_TSS.EndEdit();
        return !changed || MessageBox.Show("Есть несохранённые изменения. Продолжить без сохранения?", "Подтверждение", MessageBoxButtons.YesNo) == DialogResult.Yes;
    }

    private void OpenFile()
    {
        if (!ConfirmDiscard()) return;
        using var dialog = new OpenFileDialog { Filter = "CSV|*.csv", Title = "Открыть файл" };
        if (dialog.ShowDialog() == DialogResult.OK) LoadFile(dialog.FileName);
    }

    private void LoadFile(string path)
    {
        try { Bind(ds.Load(path)); filePath = path; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка чтения"); Bind(table); }
    }

    private void SaveFile()
    {
        dataGridViewRoutes_TSS.EndEdit();
        BindingContext![table.DefaultView].EndCurrentEdit();
        if (filePath == null)
        {
            using var dialog = new SaveFileDialog { Filter = "CSV|*.csv", Title = "Сохранить файл" };
            if (dialog.ShowDialog() != DialogResult.OK) return;
            filePath = dialog.FileName;
        }
        try { ds.Save(table, filePath); changed = false; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка записи"); }
    }

    private void AddRoute()
    {
        textBoxInputSearch_TSS.Text = "";
        comboBoxSelectType_TSS.SelectedIndex = 0;
        table.Rows.Add(table.NewRow());
    }

    private void DeleteRoute()
    {
        var rows = dataGridViewRoutes_TSS.SelectedRows.Cast<DataGridViewRow>().Select(r => ((DataRowView)r.DataBoundItem!).Row).ToList();
        if (rows.Count == 0 || MessageBox.Show($"Удалить строк: {rows.Count}?", "Удаление", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        foreach (var row in rows) row.Delete();
    }

    private void ShowInfo(string name, string title, string text)
    {
        using var form = new Form { Name = name, Text = title, Size = new Size(520, 260), StartPosition = FormStartPosition.CenterParent };
        form.Controls.Add(new Label { Name = "labelShowInfo_TSS", Text = text, Dock = DockStyle.Fill, Padding = new Padding(12) });
        form.ShowDialog(this);
    }
}
