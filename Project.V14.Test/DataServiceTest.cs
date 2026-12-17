using Microsoft.VisualStudio.TestTools.UnitTesting;
using Project.V14.Lib;

namespace Project.V14.Test;

[TestClass]
public class DataServiceTest
{
    private readonly DataService ds = new();

    [TestMethod]
    public void ValidStats()
    {
        Assert.AreEqual((3, 60, 20.0, 10, 30), ds.GetStats(new[] { 10, 20, 30 }));
    }

    [TestMethod]
    public void ValidSaveLoad()
    {
        var table = ds.CreateTable();
        table.Rows.Add("Трамвай", "4", new DateTime(2020, 5, 1), "А", "Б", 25, "");
        var path = Path.GetTempFileName();
        ds.Save(table, path);
        var result = ds.Load(path);
        File.Delete(path);
        Assert.AreEqual(1, result.Rows.Count);
        Assert.AreEqual(25, result.Rows[0][5]);
    }

    [TestMethod]
    public void ValidFilter()
    {
        var table = ds.CreateTable();
        table.Rows.Add("Автобус", "1", DateTime.Today, "Вокзал", "Парк", 10, "");
        table.Rows.Add("Трамвай", "2", DateTime.Today, "Центр", "Порт", 15, "");
        table.DefaultView.RowFilter = ds.BuildFilter("вокз", "Все");
        Assert.AreEqual(1, table.DefaultView.Count);
    }
}
