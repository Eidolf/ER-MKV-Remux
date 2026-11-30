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
    private readonly ProgressBar progressBar = new() { Dock = DockStyle.Fill, Height = 18, Visible = false };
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
    private bool remuxing;
    private string mkvmerge = Path.Combine(AppContext.BaseDirectory, "mkvmerge.exe");

    public MainForm()
    {
        Text = "ER-MKV-Remux – Remuxprototyp";
        Width = 1400;
        Height = 900;
        MinimumSize = new Size(850, 650);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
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
        layout.Controls.Add(progressBar, 0, 2);
        foreach (var column in new[] { "Playlist", "Empfehlung", "Laufzeit (nominal)", "Kapitel", "Video (M2TS)", "Audio (MPLS)", "Untertitel (MPLS)" })
            playlists.Columns.Add(column, column);
        layout.Controls.Add(playlists, 0, 3);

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
        layout.Controls.Add(tabs, 0, 4);

        var outputRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, AutoSize = true };
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        outputRow.Controls.Add(new Label { Text = "Zieldatei:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        outputRow.Controls.Add(destination, 1, 0);
        var browseOutput = new Button { Text = "Ziel auswählen", AutoSize = true };
        var chooseMuxer = new Button { Text = "mkvmerge auswählen", AutoSize = true };
        var prepare = new Button { Text = "Remux starten", AutoSize = true };
        outputRow.Controls.Add(browseOutput, 2, 0);
        outputRow.Controls.Add(chooseMuxer, 3, 0);
        outputRow.Controls.Add(prepare, 4, 0);
        layout.Controls.Add(outputRow, 0, 5);

        isoButton.Click += (_, _) => ChooseIso();
        directoryButton.Click += (_, _) => ChooseDirectory();
        analyzeButton.Click += async (_, _) => await AnalyzeAsync();
        playlists.SelectionChanged += (_, _) => ShowSelection();
        browseOutput.Click += (_, _) => ChooseOutput();
        chooseMuxer.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "mkvmerge.exe|mkvmerge.exe", CheckFileExists = true };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                mkvmerge = dialog.FileName;
                status.Text = "mkvmerge gewählt: " + mkvmerge;
            }
        };
        prepare.Click += async (_, _) =>
        {
            if (report is null || playlists.SelectedRows.Count != 1
                || playlists.SelectedRows[0].Tag is not PlaylistCandidateAssessment assessment)
            {
                MessageBox.Show(this, "Bitte zuerst eine Playlist auswählen.", "Remux", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var matches = report.PlaylistAnalyses.Where(item =>
                string.Equals(item.FileName, assessment.PlaylistFileName, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
            {
                MessageBox.Show(this, "Playlist konnte nicht eindeutig zugeordnet werden.", "Remux", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var selectedAudio = audio.CheckedItems.Cast<TrackItem>().Select(item => item.Stream).ToArray();
            var selectedSubtitles = subtitles.CheckedItems.Cast<TrackItem>().Select(item => item.Stream).ToArray();
            var selectedReport = report;
            var output = destination.Text;
            remuxing = true;
            isoButton.Enabled = directoryButton.Enabled = analyzeButton.Enabled = false;
            playlists.Enabled = audio.Enabled = subtitles.Enabled = destination.Enabled = false;
            browseOutput.Enabled = chooseMuxer.Enabled = prepare.Enabled = false;
            progressBar.Visible = true;
            progressBar.Style = ProgressBarStyle.Marquee;
            var progress = new Progress<string>(message => { if (remuxing && !IsDisposed && !Disposing) status.Text = message + " …"; });
            try
            {
                await Task.Run(() => new MkvMergeRemuxer().RemuxAsync(
                    selectedReport, matches[0], selectedAudio, selectedSubtitles, output, mkvmerge, progress));
                status.Text = "Remux abgeschlossen: " + output;
                MessageBox.Show(this, "MKV erstellt und mit mkvmerge geprüft.", "Remux", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or JsonException or InvalidOperationException or KeyNotFoundException or System.ComponentModel.Win32Exception)
            {
                status.Text = "Remux fehlgeschlagen: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Remuxfehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                remuxing = false;
                progressBar.Visible = false;
                isoButton.Enabled = directoryButton.Enabled = analyzeButton.Enabled = true;
                playlists.Enabled = audio.Enabled = subtitles.Enabled = destination.Enabled = true;
                browseOutput.Enabled = chooseMuxer.Enabled = prepare.Enabled = true;
            }
        };
        FormClosing += (_, e) =>
        {
            if (!remuxing) return;
            e.Cancel = true;
            MessageBox.Show(this, "Der Remux läuft noch. Bitte auf den Abschluss warten.", "Remux", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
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
        using var dialog = new FolderBrowserDialog { Description = "BDMV-Ordner selbst oder Disc-Wurzel mit BDMV-Unterordner auswählen" };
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
        progressBar.Visible = false;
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
        var active = true;
        progressBar.Visible = iso;
        progressBar.Style = ProgressBarStyle.Marquee;
        var progress = new Progress<IsoAnalysisProgress>(update =>
        {
            if (!active || IsDisposed || Disposing) return;
            if (update.CompletedBytes is long completed && update.TotalBytes is long total && total > 0)
            {
                var percentage = Math.Clamp(100d * completed / total, 0, 100);
                progressBar.Style = ProgressBarStyle.Blocks;
                progressBar.Value = (int)percentage;
                status.Text = $"{update.Description}: {percentage:0.0}% ({completed / 1048576d:0.0} / {total / 1048576d:0.0} MiB)";
            }
            else
            {
                progressBar.Style = ProgressBarStyle.Marquee;
                status.Text = update.Description + " …";
            }
        });
        try
        {
            var result = await Task.Run(() => iso
                ? new IsoSourceAnalyzer().Analyze(path, progress)
                : new DirectoryContentAnalyzer().Analyze(path));
            active = false;
            if (IsDisposed || Disposing) return;
            report = result;
            ShowReport(result, iso);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            active = false;
            if (IsDisposed || Disposing) return;
            status.Text = $"Analyse fehlgeschlagen: {ex.Message}";
            var guidance = !iso && ex is InvalidDataException
                ? "\n\nBitte den BDMV-Ordner selbst oder die Disc-Wurzel mit BDMV-Unterordner auswählen. Für ISO-Dateien „ISO auswählen“ verwenden."
                : "";
            MessageBox.Show(this, ex.Message + guidance, "Analysefehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            active = false;
            if (!IsDisposed && !Disposing)
            {
                progressBar.Visible = false;
                isoButton.Enabled = directoryButton.Enabled = analyzeButton.Enabled = true;
            }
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
