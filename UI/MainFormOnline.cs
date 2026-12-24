using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using OllamaModelExplorer.Data;
using OllamaModelExplorer.Models;
using OllamaModelExplorer.Services;

namespace OllamaModelExplorer.UI;

public sealed class MainFormOnline : Form
{
    private readonly Database _db = new();
    private readonly OllamaScanner _scanner = new();
    private readonly OllamaOnlineCatalogService _online = new();
    private readonly ModelInformationDatabase _informationDb = new();
    private readonly ModelInformationUpdateService _informationUpdater;

    private readonly TextBox _search = new();
    private readonly ComboBox _category = new();
    private readonly ComboBox _size = new();
    private readonly CheckBox _installed = new();
    private readonly CheckBox _enriched = new();
    private readonly CheckBox _newOnOllama = new();
    private readonly DataGridView _grid = new();
    private readonly Label _summary = new();
    private readonly Button _scanButton = new();
    private readonly Button _selectFolderButton = new();
    private readonly Button _updateButton = new();
    private readonly Button _checkNewButton = new();
    private readonly Button _informationButton = new();
    private ModelInformationUpdateForm? _informationUpdateForm;

    private string _ollamaRoot = "";
    private List<ModelInfo> _allModels = new();
    private List<OllamaOnlineCatalogService.OnlineModel> _newOnline = new();
    private List<ModelInformation> _modelInformation = new();
    private int _sortColumn = 1;
    private ListSortDirection _sortDirection = ListSortDirection.Ascending;

    public MainFormOnline()
    {
        Text = "Ollama Model Explorer";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1500;
        Height = 850;
        MinimumSize = new Size(1100, 650);
        _informationUpdater = new ModelInformationUpdateService(_online);
        BuildUi();
        LoadModels();
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.FromArgb(25, 29, 44) };
        var title = new Label { Text = "OLLAMA MODEL EXPLORER", ForeColor = Color.White, Font = new Font("Segoe UI", 18, FontStyle.Bold), Location = new Point(28, 14), AutoSize = true };
        _summary.Text = "No local models scanned.";
        _summary.ForeColor = Color.Silver;
        _summary.Location = new Point(29, 50);
        _summary.AutoSize = true;
        var version = Assembly.GetEntryAssembly()?.GetName().Version;
        var versionLabel = new Label
        {
            Text = version is null ? "Version unknown" : $"Version {version.Major}.{version.Minor}.{version.Build}",
            ForeColor = Color.Gainsboro,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            Dock = DockStyle.Right,
            AutoSize = true,
            Padding = new Padding(0, 20, 18, 0)
        };
        header.Controls.Add(title);
        header.Controls.Add(_summary);
        header.Controls.Add(versionLabel);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(18, 8, 18, 6), WrapContents = false };
        _selectFolderButton.Text = "Select Ollama Folder";
        _selectFolderButton.AutoSize = true;
        _selectFolderButton.Click += async (_, _) => await SelectFolderAsync();
        _scanButton.Text = "Scan Local Models";
        _scanButton.AutoSize = true;
        _scanButton.Click += async (_, _) => await ScanLocalAsync();
        _updateButton.Text = "Update Model Information";
        _updateButton.AutoSize = true;
        _updateButton.Click += (_, _) => StartModelInformationUpdate();
        _informationButton.Text = "Model Information";
        _informationButton.AutoSize = true;
        _informationButton.Click += (_, _) => ShowModelInformation();
        _checkNewButton.Text = "Check for New";
        _checkNewButton.AutoSize = true;
        _checkNewButton.Click += async (_, _) => await CheckForNewAsync();
        var compare = new Button { Text = "Compare Selected", AutoSize = true };
        compare.Click += (_, _) => CompareSelected();
        var downloadPages = new Button { Text = "Download Selected Model Pages", AutoSize = true };
        downloadPages.Click += (_, _) => StartSelectedModelPageDownload();
        toolbar.Controls.AddRange(new Control[] { _selectFolderButton, _scanButton, _updateButton, _informationButton, _checkNewButton, compare, downloadPages });

        var filter = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(18, 7, 18, 5), WrapContents = false };
        _search.Width = 260;
        _search.PlaceholderText = "Search model / publisher / description";
        _search.TextChanged += (_, _) => ApplyFilters();
        _category.Width = 150;
        _category.DropDownStyle = ComboBoxStyle.DropDownList;
        _category.Items.Add("All categories");
        _category.SelectedIndex = 0;
        _category.SelectedIndexChanged += (_, _) => ApplyFilters();
        _size.Width = 130;
        _size.DropDownStyle = ComboBoxStyle.DropDownList;
        _size.Items.AddRange(new object[] { "All sizes", "0–10 GB", "11–20 GB", "21–50 GB", "51–100 GB", "100+ GB" });
        _size.SelectedIndex = 0;
        _size.SelectedIndexChanged += (_, _) => ApplyFilters();
        _installed.Text = "Installed";
        _installed.Checked = true;
        _installed.AutoSize = true;
        _installed.CheckedChanged += (_, _) => ApplyFilters();
        _enriched.Text = "Enriched";
        _enriched.AutoSize = true;
        _enriched.CheckedChanged += (_, _) => ApplyFilters();
        _newOnOllama.Text = "New on Ollama";
        _newOnOllama.AutoSize = true;
        _newOnOllama.CheckedChanged += (_, _) => ApplyFilters();
        filter.Controls.AddRange(new Control[] { _search, _category, _size, _installed, _enriched, _newOnOllama });

        ConfigureGrid();
        Controls.Add(_grid);
        Controls.Add(filter);
        Controls.Add(toolbar);
        Controls.Add(header);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.AllowUserToResizeRows = false;
        _grid.ScrollBars = ScrollBars.Both;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.RowTemplate.Height = 30;
        AddColumn("#", "RowNumber", 55, typeof(int));
        AddColumn("Name", "DisplayName", 300);
        AddColumn("Status", "InstallationStatus", 90);
        AddColumn("Size", "SizeDisplay", 100);
        AddColumn("Publisher", "Publisher", 140);
        AddColumn("Parameters", "ParameterSize", 110);
        AddColumn("Family", "Family", 120);
        AddColumn("Quantization", "Quantization", 120);
        AddColumn("Architecture", "Architecture", 130);
        AddColumn("Storage Format", "StorageFormat", 115);
        AddColumn("GGUF Loader", "GgufLoader", 125);
        AddColumn("Disk Tensor Access", "DiskBackedTensorAccess", 170);
        AddColumn("Memory Budget", "MemoryBudgetManager", 135);
        AddColumn("Architecture Support", "ArchitectureSupport", 155);
        AddColumn("MoE Expert Streaming", "MoeExpertStreaming", 210);
        AddColumn("Input Modality", "InputModality", 130);
        AddColumn("Categories", "CategoryText", 230);
        AddColumn("Modified", "ModifiedDisplay", 150);
        AddColumn("Metadata", "MetadataDisplay", 100);
        AddColumn("Model Info", "ModelInformationStatus", 125);
        _grid.ColumnHeaderMouseClick += Grid_ColumnHeaderMouseClick;
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Rows[e.RowIndex].DataBoundItem is ModelRow row)
                ShowDetails(row.Model);
        };
    }

    private void AddColumn(string header, string property, int width, Type? type = null)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, Width = width, SortMode = DataGridViewColumnSortMode.Programmatic, ValueType = type });
    }

    private void LoadModels()
    {
        _allModels = _db.GetAll();
        ApplyCachedOnlineMetadata();
        foreach (var m in _allModels)
        {
            CategoryService.ApplyHeuristics(m);
            ModelCapabilityFeature.Apply(m);
        }
        RefreshCategoryList();
        ApplyFilters();
    }

    private void ApplyCachedOnlineMetadata()
    {
        var cache = _online.LoadCache();
        var map = cache.ToDictionary(x => $"{x.Publisher}/{x.Name}", StringComparer.OrdinalIgnoreCase);
        foreach (var m in _allModels)
        {
            if (!map.TryGetValue($"{m.Publisher}/{m.Name}", out var online)) continue;
            if (!string.IsNullOrWhiteSpace(online.Description)) m.Description = online.Description;
            if (!string.IsNullOrWhiteSpace(online.Capabilities)) m.Capabilities = online.Capabilities;
            if (!string.IsNullOrWhiteSpace(online.OllamaUrl)) m.OllamaUrl = online.OllamaUrl;
        }
    }

    private async Task SelectFolderAsync()
    {
        using var dialog = new FolderBrowserDialog { Description = "Select the root of your Ollama model storage", UseDescriptionForTitle = true, ShowNewFolderButton = false };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _ollamaRoot = dialog.SelectedPath;
        await ScanLocalAsync();
    }

    private async Task ScanLocalAsync()
    {
        if (string.IsNullOrWhiteSpace(_ollamaRoot))
        {
            using var dialog = new FolderBrowserDialog { Description = "Select the root containing blobs and manifests", ShowNewFolderButton = false };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _ollamaRoot = dialog.SelectedPath;
        }
        try
        {
            SetBusy(true);
            var progress = new Progress<string>(x => _summary.Text = x);
            var models = await _scanner.ScanAsync(_ollamaRoot, progress);
            foreach (var m in models)
            {
                CategoryService.ApplyHeuristics(m);
                ModelCapabilityFeature.Apply(m);
            }
            var result = _db.UpsertLocalModels(models);
            _db.MarkInstalledModels(models);
            _allModels = _db.GetAll();
            ApplyCachedOnlineMetadata();
            foreach (var m in _allModels)
            {
                CategoryService.ApplyHeuristics(m);
                ModelCapabilityFeature.Apply(m);
            }
            RefreshCategoryList();
            ApplyFilters();
            MessageBox.Show(this, $"Ollama API reports: {models.Count} models{Environment.NewLine}Saved/updated: {result.Succeeded}{Environment.NewLine}Installed models in grid: {_allModels.Count(x => x.Installed)}", "Ollama scan complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex is HttpRequestException ? "Ollama could not be reached at http://localhost:11434. Make sure Ollama is running." : ex.Message, "Scan error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void StartModelInformationUpdate()
    {
        // Synchronization intentionally ignores every grid filter. The complete model
        // inventory is synchronized, including models currently marked Found and Missing.
        var modelsToUpdate = _allModels
            .DistinctBy(model => model.Id)
            .ToList();

        if (modelsToUpdate.Count == 0)
        {
            MessageBox.Show(this, "There are no models in the model inventory to update.",
                "Model information update", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_informationUpdateForm is not null && !_informationUpdateForm.IsDisposed)
        {
            _informationUpdateForm.Activate();
            return;
        }

        var answer = MessageBox.Show(this,
            $"This operation will contact Ollama.com for all {modelsToUpdate.Count} models in the model inventory, including Found and Missing models. " +
            "Grid filters are ignored. Existing information is preserved and new information is appended only. Continue?",
            "Online model information update", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        _informationDb.SeedFromModels(_allModels);
        _modelInformation = _informationDb.LoadAll();
        _informationUpdateForm = new ModelInformationUpdateForm(
            _informationDb, _informationUpdater, modelsToUpdate, _modelInformation);

        _informationUpdateForm.FormClosed += (_, _) =>
        {
            _modelInformation = _informationDb.LoadAll();
            _informationUpdateForm = null;
            ApplyFilters();
        };

        _informationUpdateForm.Show(this);
    }

    private void StartSelectedModelPageDownload()
    {
        var selected = _grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(row => row.DataBoundItem as ModelRow)
            .Where(row => row is not null)
            .Select(row => row!.Model)
            .DistinctBy(model => model.Id)
            .ToList();

        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Select one or more models whose Ollama pages should be saved locally.",
                "Download model pages", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_informationUpdateForm is not null && !_informationUpdateForm.IsDisposed)
        {
            _informationUpdateForm.Activate();
            return;
        }

        var answer = MessageBox.Show(this,
            $"Download and preserve the Ollama.com model pages for {selected.Count} selected model(s)? Existing snapshots will be retained.",
            "Download model pages", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        _informationDb.SeedFromModels(selected);
        _modelInformation = _informationDb.LoadAll();
        _informationUpdateForm = new ModelInformationUpdateForm(
            _informationDb, _informationUpdater, selected, _modelInformation);
        _informationUpdateForm.FormClosed += (_, _) =>
        {
            _modelInformation = _informationDb.LoadAll();
            _informationUpdateForm = null;
        };
        _informationUpdateForm.Show(this);
    }

    private void ShowModelInformation()
    {
        _informationDb.SeedFromModels(_allModels);
        _modelInformation = _informationDb.LoadAll();
        var form = new ModelInformationForm(_informationDb, _allModels, _modelInformation);
        form.Show(this);
    }

    private async Task CheckForNewAsync()
    {
        var answer = MessageBox.Show(this, "Check Ollama.com for newly published models? This will contact Ollama.com but will not send your local model list or any other local data.", "Check for new models", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;
        try
        {
            SetBusy(true);
            var progress = new Progress<string>(x => _summary.Text = x);
            var result = await _online.CheckForNewAsync(progress);
            _newOnline = result.NewModels.ToList();
            var message = result.NewModels.Count == 0
                ? $"No new models were detected in the current Ollama.com newest-model catalog.\r\n\r\nCatalog entries checked: {result.CatalogModels}"
                : $"{result.NewModels.Count} new model(s) detected:\r\n\r\n" + string.Join("\r\n", result.NewModels.Take(50).Select(x => "• " + x.Name));
            MessageBox.Show(this, message, "Ollama.com new models", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "The check could not be completed:" + Environment.NewLine + ex.Message, "Online check error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _selectFolderButton.Enabled = !busy;
        _scanButton.Enabled = !busy;
        _updateButton.Enabled = !busy;
        _checkNewButton.Enabled = !busy;
        _informationButton.Enabled = !busy;
    }

    private void RefreshCategoryList()
    {
        var current = _category.SelectedItem?.ToString();
        var categories = _allModels.SelectMany(x => x.CategoryText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        _category.SelectedIndexChanged -= CategoryChanged;
        _category.Items.Clear();
        _category.Items.Add("All categories");
        foreach (var c in categories) _category.Items.Add(c);
        _category.SelectedIndex = string.IsNullOrWhiteSpace(current) ? 0 : Math.Max(0, _category.Items.IndexOf(current));
        _category.SelectedIndexChanged += CategoryChanged;
    }

    private void CategoryChanged(object? sender, EventArgs e) => ApplyFilters();

    private void ApplyFilters()
    {
        IEnumerable<ModelInfo> q = _allModels;
        if (_installed.Checked) q = q.Where(x => x.Installed);
        if (_enriched.Checked) q = q.Where(x => x.MetadataUpdatedUtc.HasValue || !string.IsNullOrWhiteSpace(x.Description));
        if (_newOnOllama.Checked)
        {
            var keys = _newOnline.Select(x => $"{x.Publisher}/{x.Name}").ToHashSet(StringComparer.OrdinalIgnoreCase);
            q = q.Where(x => keys.Contains($"{x.Publisher}/{x.Name}"));
        }
        var search = _search.Text.Trim();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) || x.Publisher.Contains(search, StringComparison.OrdinalIgnoreCase) || x.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
        if (_category.SelectedIndex > 0)
        {
            var cat = _category.SelectedItem?.ToString() ?? "";
            q = q.Where(x => x.CategoryText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(cat, StringComparer.OrdinalIgnoreCase));
        }
        q = ApplySizeFilter(q);
        var rows = q.Select((m, i) => new ModelRow(m, i + 1, GetModelInformationStatus(m))).ToList();
        SortRows(rows);
        ReNumber(rows);
        _grid.DataSource = new BindingList<ModelRow>(rows);
        _summary.Text = $"{rows.Count} shown • {_allModels.Count(x => x.Installed)} installed • {_allModels.Count(x => !x.Installed)} missing • {FormatBytes(_allModels.Where(x => x.Installed).Sum(x => x.SizeBytes))} local storage • {_allModels.Count(x => x.MetadataUpdatedUtc.HasValue || !string.IsNullOrWhiteSpace(x.Description))} enriched";
    }

    private IEnumerable<ModelInfo> ApplySizeFilter(IEnumerable<ModelInfo> source) => _size.SelectedIndex switch
    {
        1 => source.Where(x => x.SizeBytes >= 0 && x.SizeBytes < 10L * 1024 * 1024 * 1024),
        2 => source.Where(x => x.SizeBytes >= 10L * 1024 * 1024 * 1024 && x.SizeBytes < 20L * 1024 * 1024 * 1024),
        3 => source.Where(x => x.SizeBytes >= 20L * 1024 * 1024 * 1024 && x.SizeBytes < 50L * 1024 * 1024 * 1024),
        4 => source.Where(x => x.SizeBytes >= 50L * 1024 * 1024 * 1024 && x.SizeBytes < 100L * 1024 * 1024 * 1024),
        5 => source.Where(x => x.SizeBytes >= 100L * 1024 * 1024 * 1024),
        _ => source
    };

    private void Grid_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.ColumnIndex < 0) return;
        if (_sortColumn == e.ColumnIndex)
            _sortDirection = _sortDirection == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;
        else
        {
            _sortColumn = e.ColumnIndex;
            _sortDirection = ListSortDirection.Ascending;
        }
        ApplyFilters();
    }

    private void SortRows(List<ModelRow> rows)
    {
        var property = _sortColumn >= 0 && _sortColumn < _grid.Columns.Count
            ? _grid.Columns[_sortColumn].DataPropertyName
            : "";

        Comparison<ModelRow>? c = property switch
        {
            "RowNumber" => (a, b) => a.RowNumber.CompareTo(b.RowNumber),
            "DisplayName" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.DisplayName, b.Model.DisplayName),
            "InstallationStatus" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.InstallationStatus, b.Model.InstallationStatus),
            "SizeDisplay" => (a, b) => a.Model.SizeBytes.CompareTo(b.Model.SizeBytes),
            "Publisher" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.Publisher, b.Model.Publisher),
            "ParameterSize" => (a, b) => CompareNatural(a.Model.ParameterSize, b.Model.ParameterSize),
            "Family" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.Family, b.Model.Family),
            "Quantization" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.Quantization, b.Model.Quantization),
            "Architecture" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.Architecture, b.Model.Architecture),
            "StorageFormat" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.StorageFormat, b.Model.StorageFormat),
            "GgufLoader" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.GgufLoader, b.Model.GgufLoader),
            "DiskBackedTensorAccess" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.DiskBackedTensorAccess, b.Model.DiskBackedTensorAccess),
            "MemoryBudgetManager" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.MemoryBudgetManager, b.Model.MemoryBudgetManager),
            "ArchitectureSupport" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.ArchitectureSupport, b.Model.ArchitectureSupport),
            "MoeExpertStreaming" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.MoeExpertStreaming, b.Model.MoeExpertStreaming),
            "InputModality" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.InputModality, b.Model.InputModality),
            "CategoryText" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Model.CategoryText, b.Model.CategoryText),
            "ModifiedDisplay" => (a, b) => a.Model.ModifiedUtc.CompareTo(b.Model.ModifiedUtc),
            "MetadataDisplay" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.MetadataDisplay, b.MetadataDisplay),
            "ModelInformationStatus" => (a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.ModelInformationStatus, b.ModelInformationStatus),
            _ => null
        };

        if (c is null) return;
        rows.Sort(_sortDirection == ListSortDirection.Ascending ? c : (a, b) => c(b, a));
    }

    private static int CompareNatural(string a, string b)
    {
        double pa = Parse(a), pb = Parse(b);
        if (pa >= 0 && pb >= 0) return pa.CompareTo(pb);
        return StringComparer.OrdinalIgnoreCase.Compare(a, b);
        static double Parse(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return -1;
            var t = s.Trim().ToUpperInvariant();
            var digits = new string(t.TakeWhile(ch => char.IsDigit(ch) || ch == '.' || ch == ',').ToArray());
            if (!double.TryParse(digits.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) return -1;
            if (t.Contains('B')) return n * 1_000_000_000;
            if (t.Contains('M')) return n * 1_000_000;
            return n;
        }
    }

    private static void ReNumber(List<ModelRow> rows) { for (int i = 0; i < rows.Count; i++) rows[i].RowNumber = i + 1; }

    private void ShowDetails(ModelInfo m)
    {
        var text = $"Model: {m.DisplayName}\r\nPublisher: {m.Publisher}\r\nSize: {FormatBytes(m.SizeBytes)}\r\nModified: {m.ModifiedUtc:G}\r\nParameters: {m.ParameterSize}\r\nFamily: {m.Family}\r\nArchitecture: {m.Architecture}\r\nQuantization: {m.Quantization}\r\nStorage format: {m.StorageFormat}\r\nGGUF loader: {m.GgufLoader}\r\nDisk tensor access: {m.DiskBackedTensorAccess}\r\nMemory budget: {m.MemoryBudgetManager}\r\nArchitecture support: {m.ArchitectureSupport}\r\nMoE expert streaming: {m.MoeExpertStreaming}\r\nInput modality: {m.InputModality}\r\nFormat: {m.Format}\r\nContext: {m.Context}\r\nCategories: {m.CategoryText}\r\nCapabilities: {m.Capabilities.Replace("|", ", ")}\r\nMetadata updated: {m.MetadataUpdatedUtc?.ToString("G") ?? "No"}\r\nInstalled: {m.Installed}\r\nOllama URL: {m.OllamaUrl}\r\n\r\n{m.Description}";
        using var f = new Form { Text = m.DisplayName, Width = 850, Height = 600, StartPosition = FormStartPosition.CenterParent };
        f.Controls.Add(new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, Text = text, Font = new Font("Consolas", 10) });
        f.ShowDialog(this);
    }

    private void CompareSelected()
    {
        var selected = _grid.SelectedRows.Cast<DataGridViewRow>()
            .Select(x => x.DataBoundItem as ModelRow)
            .Where(x => x is not null)
            .Select(x => x!.Model)
            .DistinctBy(x => x.Id)
            .ToList();

        if (selected.Count < 2)
        {
            MessageBox.Show(this, "Select at least two model rows.", "Compare",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var form = new CompareResultsForm(selected);
        form.ShowDialog(this);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        double value = bytes;
        string[] units = { "KB", "MB", "GB", "TB" };
        int i = -1;
        do { value /= 1024; i++; } while (value >= 1024 && i < units.Length - 1);
        return $"{value:0.##} {units[i]}";
    }

    private string GetModelInformationStatus(ModelInfo model)
    {
        var matching = _modelInformation.Where(info =>
            string.Equals(info.Publisher, string.IsNullOrWhiteSpace(model.Publisher) ? "library" : model.Publisher, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(info.Name, model.Name, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(string.IsNullOrWhiteSpace(info.Tag) ? "latest" : info.Tag,
                string.IsNullOrWhiteSpace(model.Tag) ? "latest" : model.Tag, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matching.Any(info => !string.IsNullOrWhiteSpace(info.OfflineHtml)))
            return "Downloaded";
        if (matching.Count > 0)
            return "Needs Update";
        return "Missing";
    }

    private sealed class ModelRow
    {
        public ModelInfo Model { get; }
        public int RowNumber { get; set; }
        public string ModelInformationStatus { get; }
        public ModelRow(ModelInfo model, int rowNumber, string modelInformationStatus) { Model = model; RowNumber = rowNumber; ModelInformationStatus = modelInformationStatus; }
        public string SizeDisplay => FormatBytes(Model.SizeBytes);
        public string DisplayName => Model.DisplayName;
        public string InstallationStatus => Model.InstallationStatus;
        public string Publisher => Model.Publisher;
        public string ParameterSize => string.IsNullOrWhiteSpace(Model.ParameterSize) ? "Unknown" : Model.ParameterSize;
        public string Family => Model.Family;
        public string Quantization => Model.Quantization;
        public string Architecture => Model.Architecture;
        public string StorageFormat => Model.StorageFormat;
        public string GgufLoader => Model.GgufLoader;
        public string DiskBackedTensorAccess => Model.DiskBackedTensorAccess;
        public string MemoryBudgetManager => Model.MemoryBudgetManager;
        public string ArchitectureSupport => Model.ArchitectureSupport;
        public string MoeExpertStreaming => Model.MoeExpertStreaming;
        public string InputModality => Model.InputModality;
        public string CategoryText => Model.CategoryText;
        public string ModifiedDisplay => Model.ModifiedUtc == DateTime.MinValue ? "Unknown" : Model.ModifiedUtc.ToString("yyyy-MM-dd HH:mm");
        public string MetadataDisplay => Model.MetadataUpdatedUtc.HasValue || !string.IsNullOrWhiteSpace(Model.Description) ? "Enriched" : "Local";
    }
}
