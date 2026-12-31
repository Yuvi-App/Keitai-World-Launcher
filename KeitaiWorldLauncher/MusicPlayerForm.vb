Imports System.Diagnostics
Imports System.IO
Imports System.Threading
Imports KeitaiWorldLauncher.My.Managers

<ComponentModel.DesignerCategory("Code")>
Friend Class MusicPlayerForm
    Inherits FixedMaterialForm

    Private ReadOnly tracks As New ListView With {.Dock = DockStyle.Fill, .View = View.Details,
        .BackColor = CompactUiTheme.Surface, .ForeColor = CompactUiTheme.TextPrimary, .BorderStyle = BorderStyle.None,
        .FullRowSelect = True, .HideSelection = False, .MultiSelect = False, .ShowItemToolTips = True,
        .HeaderStyle = ColumnHeaderStyle.Nonclickable, .AccessibleName = "MLD tracks and sources"}
    Private ReadOnly status As New Label With {.Dock = DockStyle.Fill, .AutoEllipsis = True,
        .ForeColor = CompactUiTheme.TextSecondary, .UseMnemonic = False,
        .TextAlign = ContentAlignment.MiddleLeft, .Text = "Open a local file or drop it here."}
    Private ReadOnly playButton As Button = CompactUiTheme.CreateCompactButton("Play", True)
    Private ReadOnly stopButton As Button = CompactUiTheme.CreateCompactButton("Stop")
    Private ReadOnly detailsButton As Button = CompactUiTheme.CreateCompactButton("Scan details")
    Private ReadOnly openDojaJar As String
    Private ReadOnly dialogs As New UIDialogManager()
    Private javaBin As String
    Private scan As CancellationTokenSource
    Private playback As CancellationTokenSource
    Private warnings As List(Of String)

    Public Sub New(Optional javaFolder As String = Nothing, Optional toolsFolder As String = "data\tools")
        Text = "Music Player"
        StartPosition = FormStartPosition.CenterScreen
        ClientSize = New Size(680, 436)
        Padding = New Padding(0, 63, 0, 3)
        Icon = DirectCast(New ComponentModel.ComponentResourceManager(GetType(MainForm)).GetObject("$this.Icon"), Icon)
        AllowDrop = True
        javaBin = javaFolder
        openDojaJar = Path.Combine(Path.GetFullPath(toolsFolder, AppContext.BaseDirectory), "OpenDoja", "opendoja-release.jar")
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 3,
            .Padding = New Padding(14, 8, 14, 4), .BackColor = CompactUiTheme.AppBackground}
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 43))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))
        Dim bar As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .WrapContents = False}
        Dim openButton = CompactUiTheme.CreateCompactButton("Open files…")
        openButton.Width = 100
        detailsButton.Width = 100
        detailsButton.Visible = False
        playButton.Enabled = False
        stopButton.Enabled = False
        bar.Controls.AddRange({openButton, playButton, stopButton, detailsButton})
        layout.Controls.Add(bar, 0, 0)
        Dim trackSurface As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(1),
            .BackColor = CompactUiTheme.Border, .Margin = New Padding(3, 2, 3, 2)}
        tracks.Columns.Add("Track", 224)
        tracks.Columns.Add("Source", 394)
        trackSurface.Controls.Add(tracks)
        layout.Controls.Add(trackSurface, 0, 1)
        layout.Controls.Add(status, 0, 2)
        Controls.Add(layout)
        AcceptButton = playButton
        AddHandler openButton.Click, AddressOf ChooseFiles
        AddHandler playButton.Click, AddressOf PlaySelected
        AddHandler tracks.ItemActivate, AddressOf PlaySelected
        AddHandler tracks.SelectedIndexChanged, Sub() playButton.Enabled = tracks.SelectedItems.Count = 1
        AddHandler stopButton.Click, Sub()
                                         StopPlayback()
                                         status.Text = "Stopped."
                                     End Sub
        AddHandler detailsButton.Click, Sub() dialogs.ShowDetailsNotice(Me, "Scan details", String.Join(Environment.NewLine, warnings))
        AddHandler DragEnter, Sub(sender, e)
                                  If e.Data.GetDataPresent(DataFormats.FileDrop) Then e.Effect = DragDropEffects.Copy
                              End Sub
        AddHandler DragDrop, AddressOf DropFiles
    End Sub

    Private Async Sub DropFiles(sender As Object, e As DragEventArgs)
        Dim files = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
        If files IsNot Nothing Then Await OpenFilesAsync(files)
    End Sub

    Private Async Sub ChooseFiles(sender As Object, e As EventArgs)
        Using picker As New OpenFileDialog With {.Title = "Open music files", .Multiselect = True,
            .Filter = "All files (*.*)|*.*|MLD, JAR and SP files|*.mld;*.jar;*.sp", .RestoreDirectory = True}
            If picker.ShowDialog(Me) = DialogResult.OK Then Await OpenFilesAsync(picker.FileNames)
        End Using
    End Sub

    Friend Async Function OpenFilesAsync(files As String(), Optional appTitle As String = Nothing) As Task
        scan?.Cancel()
        StopPlayback()
        Dim request As New CancellationTokenSource()
        scan = request
        tracks.Items.Clear()
        playButton.Enabled = False
        detailsButton.Visible = False
        Text = If(String.IsNullOrWhiteSpace(appTitle), "Music Player", $"{appTitle} — Music Player")
        status.Text = "Scanning for MLD tracks…"
        Try
            Dim result = Await Task.Run(Function() MldScanner.Scan(files, request.Token), request.Token)
            If request.IsCancellationRequested Then Return
            tracks.BeginUpdate()
            Try
                For Each track In result.Tracks
                    Dim source = track.ToString()
                    Dim fallbackName = Path.GetFileName(track.Sources(0))
                    Dim row As New ListViewItem(If(String.IsNullOrWhiteSpace(track.Title), fallbackName, track.Title)) With {
                        .Tag = track, .ToolTipText = source}
                    row.SubItems.Add(source)
                    tracks.Items.Add(row)
                Next
                If tracks.Items.Count > 0 Then
                    tracks.Items(0).Selected = True
                    tracks.Items(0).Focused = True
                End If
            Finally
                tracks.EndUpdate()
            End Try
            warnings = result.Warnings
            detailsButton.Visible = warnings.Count > 0
            Select Case result.Tracks.Count
                Case 0
                    status.Text = "No MLD tracks found."
                Case 1
                    status.Text = "1 MLD track found."
                Case Else
                    status.Text = $"{result.Tracks.Count} MLD tracks found."
            End Select
            If warnings.Count > 0 Then status.Text &= " Some data could not be scanned. See scan details."
        Catch ex As OperationCanceledException When request.IsCancellationRequested
        Catch ex As Exception
            If Not request.IsCancellationRequested Then status.Text = $"Scan failed. {ex.Message}"
        Finally
            If scan Is request Then scan = Nothing
            request.Dispose()
        End Try
    End Function

    Private Async Sub PlaySelected(sender As Object, e As EventArgs)
        If tracks.SelectedItems.Count <> 1 Then Return
        Dim selected = DirectCast(tracks.SelectedItems(0).Tag, MldTrack)
        StopPlayback()
        Dim request As New CancellationTokenSource()
        playback = request
        stopButton.Enabled = True
        status.Text = "Starting playback…"
        Try
            If Not File.Exists(openDojaJar) Then Throw New FileNotFoundException($"OpenDoja is required for playback. Expected {openDojaJar}")
            If String.IsNullOrEmpty(javaBin) Then
                Dim home = Await UtilManager.FindJava24PlusHomeAsync()
                request.Token.ThrowIfCancellationRequested()
                If String.IsNullOrEmpty(home) Then Throw New InvalidOperationException("Install a Java 24 or newer JDK to play MLD tracks.")
                javaBin = Path.Combine(home, "bin")
            End If
            Dim info As New ProcessStartInfo(Path.Combine(javaBin, "java.exe")) With {
                .UseShellExecute = False, .CreateNoWindow = True, .RedirectStandardInput = True,
                .RedirectStandardError = True, .RedirectStandardOutput = True}
            info.ArgumentList.Add("-Djava.awt.headless=true")
            info.ArgumentList.Add("-cp")
            info.ArgumentList.Add(openDojaJar)
            info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "MusicPlayer", "PlayMld.java"))
            Using child = Process.Start(info)
                Using registration = request.Token.Register(Sub()
                                                                Try
                                                                    child.Kill()
                                                                Catch ex As InvalidOperationException
                                                                    ' The player exited.
                                                                End Try
                                                            End Sub)
                    Dim errors = child.StandardError.ReadToEndAsync()
                    Dim output = child.StandardOutput.BaseStream.CopyToAsync(Stream.Null)
                    Try
                        Using input = child.StandardInput.BaseStream
                            Await input.WriteAsync(selected.Data, request.Token)
                        End Using
                    Catch ex As IOException
                    End Try
                    If Not request.IsCancellationRequested Then status.Text = $"Playing {selected.Sources(0)}"
                    Await child.WaitForExitAsync()
                    Dim diagnostic = Await errors
                    Await output
                    request.Token.ThrowIfCancellationRequested()
                    If child.ExitCode <> 0 Then Throw New InvalidOperationException(If(String.IsNullOrWhiteSpace(diagnostic),
                        $"Java exited with code {child.ExitCode}.", diagnostic.Trim()))
                End Using
            End Using
            status.Text = "Playback finished."
        Catch ex As OperationCanceledException When request.IsCancellationRequested
        Catch ex As Exception
            If Not request.IsCancellationRequested Then
                status.Text = "Playback failed."
                dialogs.ShowDetailsNotice(Me, "Could not play this track", ex.Message)
            End If
        Finally
            If playback Is request Then
                playback = Nothing
                stopButton.Enabled = False
            End If
            request.Dispose()
        End Try
    End Sub

    Private Sub StopPlayback()
        playback?.Cancel()
        playback = Nothing
        stopButton.Enabled = False
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        scan?.Cancel()
        StopPlayback()
        MyBase.OnFormClosed(e)
    End Sub
End Class
