// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

/// <summary>Shows PcInfo in three columns. Any value can be selected and copied.</summary>
public sealed class PcInfoForm : Form
{
    static readonly Color Back = Color.FromArgb(16, 16, 16), Accent = Color.FromArgb(255, 128, 32);

    public PcInfoForm(List<InfoSection> sections)
    {
        Text = "PC info";
        Font = new Font("Segoe UI", 9);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Back;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var columns = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Padding = new Padding(10) };
        foreach (string[] titles in new[] { new[] { "CPU", "Windows" }, ["Motherboard", "RAM"], ["GPU", "Drives"] })
        {
            var column = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.TopDown };
            foreach (string title in titles) column.Controls.Add(Section(sections.First(s => s.Title == title), 260));
            columns.Controls.Add(column);
        }
        var all = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.TopDown };
        all.Controls.Add(columns);
        var drivers = Section(sections.First(s => s.Title == "Drivers"), 700);
        drivers.Margin = new Padding(16, 0, 0, 12);
        all.Controls.Add(drivers);
        Controls.Add(all);
    }

    static TableLayoutPanel Section(InfoSection section, int valueWidth)
    {
        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = new Padding(6, 0, 12, 12) };
        var title = new Label { Text = section.Title, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 11), AutoSize = true, Margin = new Padding(0, 0, 0, 4) };
        table.Controls.Add(title);
        table.SetColumnSpan(title, 2);
        foreach (var (name, value) in section.Rows)
        {
            table.Controls.Add(new Label { Text = name, ForeColor = Color.Silver, AutoSize = true, Margin = new Padding(0, 2, 8, 2) });
            table.Controls.Add(new TextBox
            {
                Text = value, AccessibleName = $"{section.Title} {name.Trim()}", ReadOnly = true, TabStop = false, BorderStyle = BorderStyle.None,
                BackColor = Back, ForeColor = Accent, Width = valueWidth, Margin = new Padding(0, 2, 0, 2),
            });
        }
        return table;
    }
}
