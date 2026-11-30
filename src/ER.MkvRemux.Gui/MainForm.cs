using System.Text;
using System.Text.Json;
using ER.MkvRemux.Infrastructure;

namespace ER.MkvRemux.Gui;

internal sealed class MainForm : Form
{
    private readonly TextBox source = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly TextBox destination = new() { Dock = DockStyle.Fill };
    private readonly Button isoButton = new() { Text = "ISO auswählen", AutoSize = true };
    private readonly Button directoryButton = new() { Text = "BDMV auswählen", AutoSize = true };
    private readonly Button analyzeButton = new() { Text = "Analyse starten", AutoSize = true };
    private readonly Label status = new() { AutoSize = true, Text = "Quelle auswählen. Keine Playlist wird automatisch ausgewählt." };
    private readonly DataGridView playlists = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        RowHeadersVisible = false
    };
    private readonly TextBox details = ReadOnlyText();
    private readonly TextBox allResults = ReadOnlyText();
    private readonly CheckedListBox audio = new() { Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true };
    private readonly CheckedListBox subtitles = new() { Dock = DockStyle.Fill, CheckOnClick = true, HorizontalScrollbar = true };
    private IsoAnalysisReport? report;
    private bool isIso;
    private bool loading;

    public MainForm()
    {
        Text = "ER-MKV-Remux – Analyseprototyp";
        Width = 1400;
        Height = 900;
        MinimumSize = new Size(850, 650);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);

        var sourceRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, AutoSize = true };
        sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        sourceRow.Controls.Add(source, 0, 0);
        sourceRow.Controls.Add(isoButton, 1, 0);
        sourceRow.Controls.Add(directoryButton, 2, 0);
        sourceRow.Controls.Add(analyzeButton, 3, 0);
        layout.Controls.Add(sourceRow, 0, 0);
        layout.Controls.Add(status, 0, 1);
        foreach (var column in new[] { "Playlist", "Empfehlung", "Laufzeit (nominal)", "Kapitel", "Video (M2TS)", "Audio (MPLS)", "Untertitel (MPLS)" })
            playlists.Columns.Add(column, column);
        layout.Controls.Add(playlists, 0, 2);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var selectionTab = new TabPage("Details und Spurauswahl");
        var selection = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
        selection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        selection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        selection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        selection.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        selection.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        selection.Controls.Add(new Label { Text = "Empfehlung, Mehrdeutigkeiten und Caveats", AutoSize = true }, 0, 0);
        selection.Controls.Add(new Label { Text = "Audio-Deskriptoren auswählen", AutoSize = true }, 1, 0);
        selection.Controls.Add(new Label { Text = "Untertitel-Deskriptoren auswählen", AutoSize = true }, 2, 0);
        selection.Controls.Add(details, 0, 1);
        selection.Controls.Add(audio, 1, 1);
        selection.Controls.Add(subtitles, 2, 1);
        selectionTab.Controls.Add(selection);
        tabs.TabPages.Add(selectionTab);
        var rawTab = new TabPage("Alle Analysedaten (JSON)");
        rawTab.Controls.Add(allResults);
        tabs.TabPages.Add(rawTab);
        layout.Controls.Add(tabs, 0, 3);

        var outputRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, AutoSize = true };
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.Controls.Add(new Label { Text = "Zieldatei:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        outputRow.Controls.Add(destination, 1, 0);
        var browseOutput = new Button { Text = "Ziel auswählen", AutoSize = true };
        var prepare = new Button { Text = "Remux (noch nicht verfügbar)", AutoSize = true };
        outputRow.Controls.Add(browseOutput, 2, 0);
        outputRow.Controls.Add(prepare, 3, 0);
        layout.Controls.Add(outputRow, 0, 4);

        isoButton.Click += (_, _) => ChooseIso();
        directoryButton.Click += (_, _) => ChooseDirectory();
        analyzeButton.Click += async (_, _) => await AnalyzeAsync();
        playlists.SelectionChanged += (_, _) => ShowSelection();
        browseOutput.Click += (_, _) => ChooseOutput();
        prepare.Click += (_, _) => MessageBox.Show(this,
            "Remuxing ist noch nicht implementiert. Die Auswahl ist nur eine Vorbereitung und erzeugt keine Ausgabedatei.",
            "Noch nicht verfügbar", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static TextBox ReadOnlyText() => new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
        ScrollBars = ScrollBars.Both, WordWrap = false
    };

    private void ChooseIso()
    {
        using var dialog = new OpenFileDialog { Filter = "ISO-Dateien (*.iso)|*.iso", CheckFileExists = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            SetSource(dialog.FileName, true);
    }

    private void ChooseDirectory()
    {
        using var dialog = new FolderBrowserDialog { Description = "BDMV-Verzeichnis oder Disc-Wurzel auswählen" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            SetSource(dialog.SelectedPath, false);
    }

    private void SetSource(string path, bool iso)
    {
        source.Text = path;
        isIso = iso;
        report = null;
        playlists.Rows.Clear();
        details.Clear();
        allResults.Clear();
        audio.Items.Clear();
        subtitles.Items.Clear();
        status.Text = "Quelle gewählt. Analyse starten.";
    }

    private async Task AnalyzeAsync()
    {
        if (string.IsNullOrWhiteSpace(source.Text))
        {
            MessageBox.Show(this, "Bitte zuerst eine Quelle auswählen.", "Analyse", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var path = source.Text;
        var iso = isIso;
        isoButton.Enabled = directoryButton.Enabled = analyzeButton.Enabled = false;
        report = null;
        playlists.Rows.Clear();
        details.Clear();
        allResults.Clear();
        audio.Items.Clear();
        subtitles.Items.Clear();
        status.Text = iso
            ? "ISO wird lesend analysiert; zwei vollständige SHA-256-Läufe können lange dauern."
            : "BDMV wird lesend analysiert.";
        try
        {
            var result = await Task.Run(() => iso
                ? new IsoSourceAnalyzer().Analyze(path)
                : new DirectoryContentAnalyzer().Analyze(path));
            report = result;
            ShowReport(result, iso);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            status.Text = $"Analyse fehlgeschlagen: {ex.Message}";
            MessageBox.Show(this, ex.ToString(), "Analysefehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            isoButton.Enabled = directoryButton.Enabled = analyzeButton.Enabled = true;
        }
    }

    private void ShowReport(IsoAnalysisReport result, bool iso)
    {
        loading = true;
        try
        {
            foreach (var assessment in result.PlaylistCandidateAssessments)
            {
                var matching = result.PlaylistAnalyses.Where(p =>
                    string.Equals(p.FileName, assessment.PlaylistFileName, StringComparison.OrdinalIgnoreCase)).ToArray();
                var playlist = matching.Length == 1 ? matching[0] : null;
                var video = playlist is null ? [] : result.M2tsFileAnalyses
                    .Where(file => playlist.M2tsReferences.Any(r => string.Equals(r.StreamPath, file.FileName, StringComparison.OrdinalIgnoreCase)))
                    .SelectMany(file => file.Streams)
                    .Where(stream => stream.Kind == "Video")
                    .Select(stream => $"{stream.Codec}, {(stream.Width is int w && stream.Height is int h ? $"{w}x{h}" : "Auflösung unbekannt")}, {(stream.FrameRateFramesPerSecond is double fps ? $"{fps:0.###} fps" : "Framerate unbekannt")}")
                    .Distinct().ToArray();
                var index = playlists.Rows.Add(assessment.PlaylistFileName, assessment.Recommendation,
                    assessment.DurationSeconds is double seconds ? TimeSpan.FromSeconds(seconds).ToString("c") : "unbekannt",
                    assessment.ChapterCount?.ToString() ?? "unbekannt",
                    video.Length > 0 ? string.Join("; ", video) : "nicht erkannt",
                    assessment.AudioVariants.Count == 0 ? "keine Angaben" : string.Join("; ", assessment.AudioVariants),
                    assessment.SubtitleVariants.Count == 0 ? "keine Angaben" : string.Join("; ", assessment.SubtitleVariants));
                playlists.Rows[index].Tag = assessment;
            }
            playlists.ClearSelection();
            playlists.CurrentCell = null;
            allResults.Text = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
            status.Text = result.Success
                ? $"Analyse abgeschlossen: {result.PlaylistCandidates.Length} Playlists. " + (iso ? $"Bericht: {result.ReportPath}" : "Kein Bericht geschrieben.")
                : $"Analyse unvollständig oder fehlgeschlagen: {result.Error} " + (iso ? $"Bericht: {result.ReportPath}" : "Details siehe JSON.");
        }
        finally
        {
            loading = false;
        }
    }

    private void ShowSelection()
    {
        if (loading) return;
        audio.Items.Clear();
        subtitles.Items.Clear();
        details.Clear();
        if (report is null || playlists.SelectedRows.Count != 1
            || playlists.SelectedRows[0].Tag is not PlaylistCandidateAssessment assessment)
            return;
        var text = new StringBuilder();
        AppendSection(text, "Begründungen", assessment.RecommendationReasons);
        AppendSection(text, "Ambiguities / Mehrdeutigkeiten", assessment.Ambiguities);
        AppendSection(text, "Caveats / Einschränkungen", assessment.Caveats);
        AppendSection(text, "Weitere Belege", assessment.Evidence);
        details.Text = text.ToString();
        var matches = report.PlaylistAnalyses.Where(p =>
            string.Equals(p.FileName, assessment.PlaylistFileName, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1) return;
        foreach (var track in matches[0].Clips.SelectMany(c => c.AudioStreams).Distinct())
            audio.Items.Add(new TrackItem(track, $"{track.Role}, PID 0x{track.Pid:X4}, {track.Codec}, {track.Language}, {track.AudioFormat}, {track.SampleRate}"));
        foreach (var track in matches[0].Clips.SelectMany(c => c.SubtitleStreams).Distinct())
            subtitles.Items.Add(new TrackItem(track, $"{track.Role}, PID 0x{track.Pid:X4}, {track.Codec}, {track.Language}, Zeichensatz {track.CharacterCode?.ToString() ?? "unbekannt"}"));
    }

    private static void AppendSection(StringBuilder text, string title, IReadOnlyList<string> values)
    {
        text.AppendLine(title + ":");
        if (values.Count == 0) text.AppendLine("  Keine angegeben.");
        foreach (var value in values) text.AppendLine("  • " + value);
        text.AppendLine();
    }

    private void ChooseOutput()
    {
        using var dialog = new SaveFileDialog { Filter = "Matroska-Dateien (*.mkv)|*.mkv", AddExtension = true, DefaultExt = "mkv", FileName = destination.Text, OverwritePrompt = false };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            destination.Text = dialog.FileName;
    }

    private sealed record TrackItem(MplsStream Stream, string Label)
    {
        public override string ToString() => Label;
    }
}
