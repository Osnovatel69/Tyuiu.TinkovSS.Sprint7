using System.Data;
using System.Globalization;
using System.Text;

namespace Project.V14.Lib;

public class DataService
{
    public static readonly string[] Columns =
        { "Вид", "Маршрут", "Дата введения", "Начальная", "Конечная", "Время, мин", "Примечание" };

    public DataTable CreateTable()
    {
        var table = new DataTable();
        for (int i = 0; i < Columns.Length; i++)
        {
            var type = i == 2 ? typeof(DateTime) : i == 5 ? typeof(int) : typeof(string);
            var column = table.Columns.Add(Columns[i], type);
            if (type == typeof(string)) column.DefaultValue = "";
        }
        table.Columns[0].DefaultValue = "Автобус";
        table.Columns[2].DefaultValue = DateTime.Today;
        table.Columns[5].DefaultValue = 1;
        table.ColumnChanging += (s, e) =>
        {
            if (e.Column!.Ordinal == 5 && (e.ProposedValue is not int m || m <= 0))
                throw new ArgumentException("Время должно быть целым числом больше 0");
        };
        return table;
    }

    public DataTable Load(string path)
    {
        var table = CreateTable();
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var p = lines[i].Split(';');
            if (p.Length != 7) throw new FormatException($"Ошибка в строке {i + 1}");
            table.Rows.Add(p[0], p[1], DateTime.ParseExact(p[2], "dd.MM.yyyy", CultureInfo.InvariantCulture),
                p[3], p[4], int.Parse(p[5]), p[6]);
        }
        table.AcceptChanges();
        return table;
    }

    public void Save(DataTable table, string path)
    {
        var lines = new List<string> { string.Join(";", Columns) };
        foreach (DataRow row in table.Rows)
        {
            if (row.RowState == DataRowState.Deleted) continue;
            lines.Add(string.Join(";", row.ItemArray.Select(v => v is DateTime d
                ? d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
                : Convert.ToString(v)!.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' '))));
        }
        File.WriteAllLines(path, lines, new UTF8Encoding(true));
    }

    public string BuildFilter(string search, string type)
    {
        var parts = new List<string>();
        if (type != "Все") parts.Add($"[Вид] = '{type.Replace("'", "''")}'");
        if (search.Length > 0)
        {
            var sb = new StringBuilder();
            foreach (var c in search)
                sb.Append(c is '[' or ']' or '%' or '*' ? $"[{c}]" : c == '\'' ? "''" : c.ToString());
            var cols = new[] { 0, 1, 3, 4, 6 };
            parts.Add("(" + string.Join(" OR ", cols.Select(i => $"[{Columns[i]}] LIKE '%{sb}%'")) + ")");
        }
        return string.Join(" AND ", parts);
    }

    public (int Count, int Sum, double Average, int Min, int Max) GetStats(int[] values) =>
        values.Length == 0 ? (0, 0, 0, 0, 0)
        : (values.Length, values.Sum(), values.Average(), values.Min(), values.Max());
}
