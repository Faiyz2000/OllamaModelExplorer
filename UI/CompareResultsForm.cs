using OllamaModelExplorer.Models;

namespace OllamaModelExplorer.UI;

public sealed class CompareResultsForm : Form
{
    private readonly DataGridView _grid = new();
    private readonly Label _fontLabel = new();
    private float _fontSize = 10f;

    public CompareResultsForm(IReadOnlyList<ModelInfo> models)
    {
        if (models is null || models.Count < 2)
            throw new ArgumentException("At least two models are required for comparison.", nameof(models));

        Text = $"Model Comparison ({models.Count} models)";
        StartPosition = FormStartPosition.CenterParent;
        Width = 1250;
        Height = 760;
        MinimumSize = new Size(850, 500);
        BuildUi(models);
    }

    private void BuildUi(IReadOnlyList<ModelInfo> models)
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(12, 7, 12, 5),
            WrapContents = false
        };

        var decrease = new Button { Text = "−", Width = 42, Height = 30, AccessibleName = "Decrease comparison font size" };
        decrease.Click += (_, _) => SetFontSize(_fontSize - 1);
        var increase = new Button { Text = "+", Width = 42, Height = 30, AccessibleName = "Increase comparison font size" };
        increase.Click += (_, _) => SetFontSize(_fontSize + 1);
        _fontLabel.AutoSize = true;
        _fontLabel.Padding = new Padding(6, 7, 6, 0);
        toolbar.Controls.AddRange(new Control[] { decrease, increase, _fontLabel });

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToOrderColumns = true;
        _grid.AllowUserToResizeColumns = true;
        _grid.AllowUserToResizeRows = false;
        _grid.RowHeadersVisible = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.ScrollBars = ScrollBars.Both;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.BorderStyle = BorderStyle.Fixed3D;
        _grid.ColumnHeadersHeight = 42;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Property",
            HeaderText = "Comparison",
            Frozen = true,
            Width = 190,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        foreach (var model in models)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = model.Id.ToString(),
                HeaderText = $"{model.Publisher}/{model.DisplayName}",
                Width = 240,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        var fields = new (string Name, Func<ModelInfo, string> Value)[]
        {
            ("Installed", m => m.Installed ? "Yes (Found)" : "No (Missing)"),
            ("Model", m => m.DisplayName),
            ("Publisher", m => m.Publisher),
            ("Size", m => FormatBytes(m.SizeBytes)),
            ("Parameters", m => Empty(m.ParameterSize)),
            ("Family", m => Empty(m.Family)),
            ("Quantization", m => Empty(m.Quantization)),
            ("Architecture", m => Empty(m.Architecture)),
            ("Format", m => Empty(m.Format)),
            ("Storage Format", m => Empty(m.StorageFormat)),
            ("GGUF Loader", m => Empty(m.GgufLoader)),
            ("Disk Tensor Access", m => Empty(m.DiskBackedTensorAccess)),
            ("Memory Budget", m => Empty(m.MemoryBudgetManager)),
            ("Architecture Support", m => Empty(m.ArchitectureSupport)),
            ("MoE Expert Streaming", m => Empty(m.MoeExpertStreaming)),
            ("Input Modality", m => Empty(m.InputModality)),
            ("Context Length", m => Empty(m.Context)),
            ("Categories", m => Empty(m.CategoryText)),
            ("Capabilities", m => string.IsNullOrWhiteSpace(m.Capabilities) ? "Unknown" : m.Capabilities.Replace("|", ", ")),
            ("Description", m => Empty(m.Description)),
            ("Modified", m => m.ModifiedUtc == DateTime.MinValue ? "Unknown" : m.ModifiedUtc.ToLocalTime().ToString("g")),
            ("Metadata Updated", m => m.MetadataUpdatedUtc?.ToLocalTime().ToString("g") ?? "No"),
            ("Ollama Page", m => Empty(m.OllamaUrl))
        };

        foreach (var field in fields)
        {
            var values = new object?[models.Count + 1];
            values[0] = field.Name;
            for (var i = 0; i < models.Count; i++)
                values[i + 1] = field.Value(models[i]);
            _grid.Rows.Add(values);
        }

        foreach (DataGridViewRow row in _grid.Rows)
            row.MinimumHeight = 30;

        Controls.Add(_grid);
        Controls.Add(toolbar);
        SetFontSize(_fontSize);
    }

    private void SetFontSize(float size)
    {
        _fontSize = Math.Clamp(size, 8f, 24f);
        _fontLabel.Text = $"Font size: {_fontSize:0} pt";
        var font = new Font("Segoe UI", _fontSize, FontStyle.Regular);
        _grid.DefaultCellStyle.Font = font;
        _grid.RowsDefaultCellStyle.Font = font;
        _grid.AlternatingRowsDefaultCellStyle.Font = font;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", _fontSize, FontStyle.Bold);
        _grid.RowTemplate.Height = Math.Max(28, (int)Math.Ceiling(_fontSize * 2.8));
    }

    private static string Empty(string? value) => string.IsNullOrWhiteSpace(value) ? "Unknown" : value.Trim();

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        double value = bytes;
        string[] units = { "KB", "MB", "GB", "TB" };
        int i = -1;
        do { value /= 1024; i++; } while (value >= 1024 && i < units.Length - 1);
        return $"{value:0.##} {units[i]}";
    }
}
