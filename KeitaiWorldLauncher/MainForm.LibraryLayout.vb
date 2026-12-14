Imports System.IO
Imports System.Drawing.Drawing2D
Imports System.Threading
Imports KeitaiWorldLauncher.My.logger
Imports KeitaiWorldLauncher.My.Managers
Imports KeitaiWorldLauncher.My.Models
Imports Newtonsoft.Json.Linq

Partial Public Class MainForm
    Private Const MachiCharaOfficialLauncherKey As String = "OfficialSDK"
    Private Const MachiCharaDesktopLauncherKey As String = "MachiCharaDesktop"
    Private Const KeitaiWikiCardHeight As Integer = 190
    Private Const InstalledKeitaiWikiCardHeight As Integer = 220
    Private Const SelectedGameSummaryHeightWithWiki As Integer = 420

    Private _compactLibraryInitialized As Boolean
    Private _appLibraryGrid As TableLayoutPanel
    Private _machiLibraryGrid As TableLayoutPanel
    Private _charaLibraryGrid As TableLayoutPanel
    Private _libraryRoot As TableLayoutPanel
    Private _libraryCategoryTabs As TabControl
    Private _downloadQueueBorder As Panel
    Private _downloadQueueTitle As Label
    Private _downloadQueueStatus As Label
    Private _downloadQueueCount As Label

    Private _gameActionBar As FlowLayoutPanel
    Private _btnGameActions As Button
    Private _btnAppGacha As Button
    Private _gameActionsMenu As ContextMenuStrip
    Private _actionRedownload As ToolStripMenuItem
    Private _actionBackupSave As ToolStripMenuItem
    Private _actionFavorite As ToolStripMenuItem
    Private _actionOpenFolder As ToolStripMenuItem
    Private _actionDelete As ToolStripMenuItem
    Private _txtMachiSearch As TextBox
    Private _lblMachiTitle As Label
    Private _lblMachiMetadata As Label
    Private _lblMachiStatus As Label
    Private _btnMachiActions As Button
    Private _machiActionsMenu As ContextMenuStrip
    Private _actionMachiRedownload As ToolStripMenuItem
    Private _actionMachiDelete As ToolStripMenuItem
    Private _cbxMachiCharaLauncher As ComboBox

    Private _txtCharaSearch As TextBox
    Private _lblCharaTitle As Label
    Private _lblCharaMetadata As Label
    Private _lblCharaStatus As Label
    Private _btnCharaActions As Button
    Private _charaActionsMenu As ContextMenuStrip
    Private _actionCharaRedownload As ToolStripMenuItem
    Private _actionCharaDelete As ToolStripMenuItem

    Private _lblActivityTotalTime As Label
    Private _lblActivityTotalTimeHint As Label
    Private _lblActivitySessions As Label
    Private _lblActivitySessionsHint As Label
    Private _lblActivityApps As Label
    Private _lblActivityAppsHint As Label
    Private _lblActivityMostPlayed As Label
    Private _lblActivityMostPlayedHint As Label
    Private _lblActivityHistoryCount As Label
    Private _activityEmptyState As Label

    Private _tpPopular As TabPage
    Private _popularCards As FlowLayoutPanel
    Private _cbxPopularEmulator As ComboBox
    Private _btnPopularRefresh As Button
    Private _lblPopularStatus As Label
    Private _popularEmptyState As Label
    Private _popularRequestSequence As Integer
    Private _popularApps As New List(Of PopularApp)
    Private _popularFeed As JObject
    Private _popularFeedExpiresAt As DateTimeOffset
    Private _popularFeedTask As Task(Of JObject)

    Private Class PopularApp
        Public Property AppName As String
        Public Property Emulator As String
        Public Property Plays As Long
    End Class

    Private _settingsNavigation As ListBox
    Private _settingsPages As List(Of Panel)
    Private _cbxFlashWindowScale As ComboBox
    Private _cbxGameTitleLanguage As ComboBox
    Private _applyingGameTitleLanguageSetting As Boolean
    Private _chkHideOriginalApps As CheckBox
    Private _applyingHideOriginalAppsSetting As Boolean
    Private _chkEnableKeitaiWiki As CheckBox
    Private _applyingKeitaiWikiSetting As Boolean
    Private _keitaiWikiLookupCts As CancellationTokenSource
    Private _keitaiWikiDetailsHost As Panel
    Private _keitaiWikiLookupSequence As Integer

    Private Sub InitializeCompactLibrary()
        If _compactLibraryInitialized Then Return
        _compactLibraryInitialized = True

        SuspendLayout()
        Try
            ClientSize = New Size(1280, 800)
            MinimumSize = Size
            MaximumSize = Size
            MaximizeBox = False
            Sizable = False
            BackColor = CompactUiTheme.AppBackground

            tpAppli.Text = "Library"
            tpConfig.Text = "Settings"
            tpStats.Text = "Activity"
            tpAppli.BackColor = CompactUiTheme.AppBackground

            BuildUnifiedLibraryTabs()
            BuildCompactAppLayout()
            BuildCompactMachiCharaLayout()
            BuildCompactCharaDenLayout()
            StyleActivityView()
            BuildPopularView()
            StyleSettingsView()
            InitializeAccessibilityPolish()

            AddHandler Resize, AddressOf MainForm_ResponsiveResize
            AddHandler ListViewGames.SizeChanged, AddressOf LibraryList_SizeChanged
            AddHandler ListViewMachiChara.SizeChanged, AddressOf LibraryList_SizeChanged
            AddHandler ListViewCharaDen.SizeChanged, AddressOf LibraryList_SizeChanged

            ShowNoGameSelected()
            ShowNoMachiCharaSelected()
            ShowNoCharaDenSelected()
            UpdateResponsiveShellLayout()
        Finally
            ResumeLayout(True)
        End Try
    End Sub

    Private Sub StyleActivityView()
        tpStats.SuspendLayout()
        tpStats.Controls.Clear()
        tpStats.BackColor = CompactUiTheme.AppBackground
        tpStats.Padding = New Padding(16, 14, 16, 16)

        Dim root As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 3
        }
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 58.0F))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 116.0F))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim header As New Panel With {
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim titleLabel As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 17.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Location = New Point(0, 0),
            .Size = New Size(340, 31),
            .Text = "Activity overview",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim subtitleLabel As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Location = New Point(2, 32),
            .Size = New Size(420, 20),
            .Text = "Your play history across the launcher.",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim refreshButton = CompactUiTheme.CreateCompactButton("Refresh")
        refreshButton.AccessibleName = "Refresh activity"
        refreshButton.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        refreshButton.Size = New Size(86, 32)
        refreshButton.Location = New Point(Math.Max(0, header.Width - refreshButton.Width), 8)
        AddHandler refreshButton.Click, AddressOf ActivityRefresh_Click
        AddHandler header.Resize,
            Sub()
                refreshButton.Left = Math.Max(0, header.ClientSize.Width - refreshButton.Width)
            End Sub
        header.Controls.AddRange(New Control() {titleLabel, subtitleLabel, refreshButton})

        Dim cards As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 4,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0, 0, 0, 12),
            .Padding = New Padding(0),
            .RowCount = 1
        }
        For index = 0 To 3
            cards.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
        Next
        cards.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim totalCard = CreateActivityStatCard(
            "TOTAL PLAY TIME", "0m", "Across all tracked apps", CompactUiTheme.Primary,
            _lblActivityTotalTime, _lblActivityTotalTimeHint)
        Dim sessionsCard = CreateActivityStatCard(
            "SESSIONS", "0", "Times apps were launched", CompactUiTheme.Accent,
            _lblActivitySessions, _lblActivitySessionsHint)
        Dim appsCard = CreateActivityStatCard(
            "APPS PLAYED", "0", "Apps with recorded activity", CompactUiTheme.Success,
            _lblActivityApps, _lblActivityAppsHint)
        Dim mostPlayedCard = CreateActivityStatCard(
            "MOST PLAYED", ChrW(&H2014), "No playtime recorded", Color.FromArgb(104, 78, 153),
            _lblActivityMostPlayed, _lblActivityMostPlayedHint)

        totalCard.Margin = New Padding(0, 0, 9, 0)
        sessionsCard.Margin = New Padding(3, 0, 6, 0)
        appsCard.Margin = New Padding(6, 0, 3, 0)
        mostPlayedCard.Margin = New Padding(9, 0, 0, 0)
        cards.Controls.Add(totalCard, 0, 0)
        cards.Controls.Add(sessionsCard, 1, 0)
        cards.Controls.Add(appsCard, 2, 0)
        cards.Controls.Add(mostPlayedCard, 3, 0)

        Dim historyBorder As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(1)
        }
        Dim historySurface As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 3
        }
        historySurface.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        historySurface.RowStyles.Add(New RowStyle(SizeType.Absolute, 54.0F))
        historySurface.RowStyles.Add(New RowStyle(SizeType.Absolute, 1.0F))
        historySurface.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        historyBorder.Controls.Add(historySurface)

        Dim historyHeader As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(16, 0, 16, 0)
        }
        Dim historyTitle As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 11.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = "Play history",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        _lblActivityHistoryCount = New Label With {
            .Dock = DockStyle.Right,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Size = New Size(120, 54),
            .Text = "0 apps",
            .TextAlign = ContentAlignment.MiddleRight
        }
        historyHeader.Controls.Add(historyTitle)
        historyHeader.Controls.Add(_lblActivityHistoryCount)
        _lblActivityHistoryCount.BringToFront()

        Dim historyDivider As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim historyContent As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12, 4, 12, 10)
        }
        Dim historyBody As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 2
        }
        historyBody.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        historyBody.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))
        historyBody.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim historyColumns As New TableLayoutPanel With {
            .BackColor = Color.FromArgb(248, 249, 251),
            .ColumnCount = 3,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(12, 0, 12, 0),
            .RowCount = 1
        }
        historyColumns.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 71.5F))
        historyColumns.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 20.0F))
        historyColumns.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 8.5F))
        historyColumns.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        historyColumns.Controls.Add(CreateActivityColumnLabel("APP", ContentAlignment.MiddleLeft), 0, 0)
        historyColumns.Controls.Add(CreateActivityColumnLabel("TOTAL TIME", ContentAlignment.MiddleLeft), 1, 0)
        historyColumns.Controls.Add(CreateActivityColumnLabel("SESSIONS", ContentAlignment.MiddleCenter), 2, 0)

        GroupBox9.Controls.Remove(lvwPlaytimes)
        lvwPlaytimes.Dock = DockStyle.Fill
        lvwPlaytimes.Font = FixedLayout.CreateFont("Segoe UI", 9.5F)
        lvwPlaytimes.BackColor = CompactUiTheme.Surface
        lvwPlaytimes.BorderStyle = BorderStyle.None
        lvwPlaytimes.ForeColor = CompactUiTheme.TextPrimary
        lvwPlaytimes.GridLines = False
        lvwPlaytimes.HeaderStyle = ColumnHeaderStyle.None
        lvwPlaytimes.HideSelection = False
        lvwPlaytimes.MultiSelect = False
        EnableDoubleBuffering(lvwPlaytimes)

        _activityEmptyState = New Label With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "No activity yet" & Environment.NewLine & Environment.NewLine &
                    "Play an app and its history will appear here.",
            .TextAlign = ContentAlignment.MiddleCenter,
            .Visible = True
        }
        historyContent.Controls.Add(lvwPlaytimes)
        historyContent.Controls.Add(_activityEmptyState)
        _activityEmptyState.BringToFront()

        historyBody.Controls.Add(historyColumns, 0, 0)
        historyBody.Controls.Add(historyContent, 0, 1)

        historySurface.Controls.Add(historyHeader, 0, 0)
        historySurface.Controls.Add(historyDivider, 0, 1)
        historySurface.Controls.Add(historyBody, 0, 2)

        root.Controls.Add(header, 0, 0)
        root.Controls.Add(cards, 0, 1)
        root.Controls.Add(historyBorder, 0, 2)
        tpStats.Controls.Add(root)

        AddHandler lvwPlaytimes.SizeChanged, AddressOf ActivityList_SizeChanged
        tpStats.ResumeLayout(True)
    End Sub

    Private Function CreateActivityColumnLabel(text As String, alignment As ContentAlignment) As Label
        Return New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Margin = New Padding(6, 0, 6, 0),
            .Text = text,
            .TextAlign = alignment
        }
    End Function

    Private Sub BuildPopularView()
        _tpPopular = New TabPage("Popular this week") With {
            .BackColor = CompactUiTheme.AppBackground,
            .Padding = New Padding(16, 14, 16, 16)
        }
        MaterialTabControl1.TabPages.Add(_tpPopular)

        Dim root As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground, .Dock = DockStyle.Fill,
            .ColumnCount = 1, .RowCount = 3, .Margin = New Padding(0)
        }
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 58))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 30))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}
        Dim title As New Label With {
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 17.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary, .Location = New Point(0, 0),
            .Size = New Size(420, 31), .Text = "Popular this week"
        }
        _lblPopularStatus = New Label With {
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary, .Location = New Point(2, 32),
            .Size = New Size(760, 20), .Text = "Most played across all KWL users this week."
        }
        Dim filterLabel As New Label With {
            .AutoSize = True, .Text = "Emulator", .ForeColor = CompactUiTheme.TextSecondary,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F)
        }
        _cbxPopularEmulator = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F), .Width = 150,
            .AccessibleName = "Popular apps emulator filter", .TabIndex = 0
        }
        _cbxPopularEmulator.Items.AddRange(New Object() {
            "All", "DOJA", "STAR", "JSKY", "Vodafone", "SoftBank",
            "AirEdge", "EZplus", "Flash", "MachiChara", "CharaDen"
        })
        _cbxPopularEmulator.SelectedIndex = 0
        _btnPopularRefresh = CompactUiTheme.CreateCompactButton("Refresh")
        _btnPopularRefresh.AccessibleName = "Refresh popular apps"
        _btnPopularRefresh.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        _btnPopularRefresh.Size = New Size(86, 32)
        _btnPopularRefresh.TabIndex = 1
        AddHandler header.Resize,
            Sub()
                _btnPopularRefresh.Location = New Point(Math.Max(0, header.ClientSize.Width - _btnPopularRefresh.Width), 8)
                _cbxPopularEmulator.Location = New Point(_btnPopularRefresh.Left - 162, 9)
                filterLabel.Location = New Point(_cbxPopularEmulator.Left - 68, 13)
            End Sub
        header.Controls.AddRange(New Control() {title, _lblPopularStatus, filterLabel, _cbxPopularEmulator, _btnPopularRefresh})

        Dim hint As New Label With {
            .Dock = DockStyle.Fill, .Text = "COMMUNITY TOP 10  " & ChrW(&H2022) & "  Select an app to open it in Library",
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.5F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary, .TextAlign = ContentAlignment.MiddleLeft,
            .Margin = New Padding(0)
        }
        Dim content As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}
        _popularCards = New FlowLayoutPanel With {
            .Dock = DockStyle.Fill, .AutoScroll = True, .WrapContents = True,
            .BackColor = CompactUiTheme.AppBackground, .Margin = New Padding(0),
            .AccessibleName = "Popular apps this week", .TabIndex = 0
        }
        EnableDoubleBuffering(_popularCards)
        _popularEmptyState = New Label With {
            .Dock = DockStyle.Fill, .BackColor = CompactUiTheme.AppBackground,
            .ForeColor = CompactUiTheme.TextSecondary, .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
            .Text = "Select this tab to load popular apps.", .TextAlign = ContentAlignment.MiddleCenter
        }
        content.Controls.Add(_popularCards)
        content.Controls.Add(_popularEmptyState)
        _popularEmptyState.BringToFront()
        root.Controls.Add(header, 0, 0)
        root.Controls.Add(hint, 0, 1)
        root.Controls.Add(content, 0, 2)
        _tpPopular.Controls.Add(root)

        AddHandler _cbxPopularEmulator.SelectedIndexChanged, AddressOf PopularRefresh_Click
        AddHandler _btnPopularRefresh.Click, AddressOf PopularRefresh_Click
        AddHandler _popularCards.SizeChanged, Sub() ResizePopularCards()
    End Sub

    Private Async Sub PopularRefresh_Click(sender As Object, e As EventArgs)
        Await LoadPopularAppsAsync(sender Is _btnPopularRefresh)
    End Sub

    Private Async Function DownloadPopularFeedAsync() As Task(Of JObject)
        Dim json = Await Http.GetStringAsync("https://keitaiarchive.org/ptw.json?t=" & DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
        Dim feed = JObject.Parse(json)
        If feed.Value(Of Integer)("schemaVersion") <> 1 OrElse TryCast(feed("rankings"), JObject) Is Nothing Then
            Throw New InvalidDataException("Invalid popular apps feed.")
        End If
        Return feed
    End Function

    Private Async Function LoadPopularAppsAsync(Optional forceRefresh As Boolean = False) As Task
        _popularRequestSequence += 1
        Dim requestSequence = _popularRequestSequence
        Dim emulator = _cbxPopularEmulator.SelectedItem.ToString().ToLowerInvariant()
        _btnPopularRefresh.Enabled = False
        _popularApps.Clear()
        ClearPopularCards()
        _popularEmptyState.Text = "Loading popular apps..."
        _popularEmptyState.Visible = True
        _popularEmptyState.BringToFront()
        Try
            Dim feed = _popularFeed
            If forceRefresh OrElse feed Is Nothing OrElse DateTimeOffset.UtcNow >= _popularFeedExpiresAt OrElse
               (_popularFeedTask IsNot Nothing AndAlso Not _popularFeedTask.IsCompleted) Then
                If _popularFeedTask Is Nothing OrElse _popularFeedTask.IsCompleted Then
                    _popularFeedTask = DownloadPopularFeedAsync()
                End If
                feed = Await _popularFeedTask
                If IsDisposed OrElse requestSequence <> _popularRequestSequence Then Return
                _popularFeed = feed
                _popularFeedExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
            End If
            If IsDisposed OrElse requestSequence <> _popularRequestSequence Then Return
            Dim response = TryCast(feed("rankings")(emulator), JObject)
            If response Is Nothing Then Throw New InvalidDataException("Missing emulator ranking.")
            Dim apps = TryCast(response("apps"), JArray)
            If Not response.Value(Of Boolean)("ok") OrElse apps Is Nothing Then
                Throw New InvalidDataException("Invalid popular apps response.")
            End If
            _popularApps = apps.ToObject(Of List(Of PopularApp))().
                Where(Function(app) Not String.IsNullOrWhiteSpace(app.AppName) AndAlso app.Plays > 0).
                Take(10).ToList()
            _lblPopularStatus.Text = $"Week of {response.Value(Of String)("weekStart")}"
            RenderPopularApps()
        Catch ex As Exception
            If IsDisposed OrElse requestSequence <> _popularRequestSequence Then Return
            _popularEmptyState.Text = "Popular apps are unavailable right now. Try Refresh."
            Logger.LogWarning($"[Popular] Unable to load weekly rankings: {ex.Message}")
        Finally
            If Not IsDisposed AndAlso requestSequence = _popularRequestSequence Then _btnPopularRefresh.Enabled = True
        End Try
    End Function

    Private Function FindPopularApp(app As PopularApp) As Object
        Dim name = Path.GetFileNameWithoutExtension(app.AppName)
        Select Case app.Emulator
            Case "machichara"
                Return machicharas?.FirstOrDefault(Function(item) String.Equals(Path.GetFileNameWithoutExtension(item.CFDName), name, StringComparison.OrdinalIgnoreCase))
            Case "charaden"
                Return charadens?.FirstOrDefault(Function(item) String.Equals(Path.GetFileNameWithoutExtension(item.AFDName), name, StringComparison.OrdinalIgnoreCase))
            Case Else
                Return games?.FirstOrDefault(Function(game) String.Equals(game.Emulator, app.Emulator, StringComparison.OrdinalIgnoreCase) AndAlso
                    String.Equals(Path.GetFileNameWithoutExtension(game.ZIPName), name, StringComparison.OrdinalIgnoreCase))
        End Select
    End Function

    Private Sub RenderPopularApps()
        If _popularCards Is Nothing Then Return
        _popularCards.SuspendLayout()
        Try
            ClearPopularCards()
            For Each app In _popularApps
                Dim target = FindPopularApp(app)
                Dim title = Path.GetFileNameWithoutExtension(app.AppName).Replace("_", " ")
                If TypeOf target Is Game Then
                    title = GetGameDisplayTitle(DirectCast(target, Game))
                ElseIf TypeOf target Is MachiChara Then
                    title = DirectCast(target, MachiChara).ENTitle
                ElseIf TypeOf target Is CharaDen Then
                    title = DirectCast(target, CharaDen).ENTitle
                End If
                Dim rank = _popularCards.Controls.Count + 1
                Dim platform = app.Emulator.ToUpperInvariant()
                If app.Emulator = "machichara" Then platform = "Machi-Chara"
                If app.Emulator = "charaden" Then platform = "Chara-Den"
                Dim card As New Button With {
                    .Tag = app,
                    .Text = title, .UseMnemonic = False, .FlatStyle = FlatStyle.Flat,
                    .BackColor = CompactUiTheme.AppBackground, .Cursor = Cursors.Hand,
                    .Margin = New Padding(0, 0, 12, 12), .TabIndex = rank - 1,
                    .AccessibleName = $"Rank {rank}: {title}, {platform}, {app.Plays:N0} {If(app.Plays = 1, "play", "plays")}",
                    .AccessibleDescription = If(target Is Nothing, "This app is not in your current library.", "Open this app in Library.")
                }
                card.FlatAppearance.BorderSize = 0
                card.FlatAppearance.MouseOverBackColor = CompactUiTheme.AppBackground
                card.FlatAppearance.MouseDownBackColor = CompactUiTheme.AppBackground
                Dim plays = app.Plays
                AddHandler card.Paint, Sub(sender, e) DrawPopularCard(DirectCast(sender, Button), e.Graphics, rank, title, platform, plays)
                AddHandler card.MouseEnter, Sub() card.Invalidate()
                AddHandler card.MouseLeave, Sub() card.Invalidate()
                AddHandler card.GotFocus,
                    Sub()
                        _popularCards.ScrollControlIntoView(card)
                        card.Invalidate()
                    End Sub
                AddHandler card.LostFocus, Sub() card.Invalidate()
                AddHandler card.Click, AddressOf PopularApp_Click
                _productToolTips?.SetToolTip(card, title)
                _popularCards.Controls.Add(card)
            Next
            _popularCards.AutoScrollPosition = Point.Empty
            ResizePopularCards()
        Finally
            _popularCards.ResumeLayout(True)
        End Try
        _popularEmptyState.Text = "No plays recorded this week for this emulator."
        _popularEmptyState.Visible = _popularCards.Controls.Count = 0
    End Sub

    Private Sub ClearPopularCards()
        While _popularCards.Controls.Count > 0
            _popularCards.Controls(0).Dispose()
        End While
    End Sub

    Private Sub ResizePopularCards()
        Dim available = Math.Max(300, _popularCards.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4)
        For index = 0 To _popularCards.Controls.Count - 1
            _popularCards.Controls(index).Size = If(index = 0,
                New Size(available - 12, 132), New Size(available \ 3 - 12, 122))
        Next
    End Sub

    Private Async Sub PopularApp_Click(sender As Object, e As EventArgs)
        Await OpenPopularAppAsync(DirectCast(DirectCast(sender, Control).Tag, PopularApp))
    End Sub

    Private Async Function OpenPopularAppAsync(app As PopularApp) As Task
        If app Is Nothing Then Return
        Dim target = FindPopularApp(app)
        If target Is Nothing Then
            NotificationManager.ShowInformation(Me, "App unavailable", "This app is not in your current library.")
            Return
        End If

        MaterialTabControl1.SelectedTab = tpAppli
        Dim list As ListView
        If TypeOf target Is Game Then
            _libraryCategoryTabs.SelectedIndex = 0
            txtLVSearch.Clear()
            searchDebounceTimer.Stop()
            cbxFilterType.SelectedIndex = 0
            Await FilterAndHighlightGamesAsync()
            list = ListViewGames
        ElseIf TypeOf target Is MachiChara Then
            _libraryCategoryTabs.SelectedIndex = 1
            _txtMachiSearch.Clear()
            list = ListViewMachiChara
        Else
            _libraryCategoryTabs.SelectedIndex = 2
            _txtCharaSearch.Clear()
            list = ListViewCharaDen
        End If
        If IsDisposed Then Return
        Dim selected = list.Items.Cast(Of ListViewItem)().FirstOrDefault(Function(item) item.Tag Is target)
        If selected Is Nothing Then Return
        For Each item As ListViewItem In list.SelectedItems.Cast(Of ListViewItem)().ToArray()
            item.Selected = False
        Next
        selected.Selected = True
        selected.Focused = True
        selected.EnsureVisible()
        list.Focus()
    End Function

    Private Sub DrawPopularCard(card As Button, graphics As Graphics, rank As Integer, title As String, platform As String, plays As Long)
        graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim featured = rank = 1
        Dim hovered = card.ClientRectangle.Contains(card.PointToClient(Control.MousePosition))
        Dim bounds As New Rectangle(1, 1, card.Width - 3, card.Height - 3)
        Dim foreground = If(featured, Color.White, CompactUiTheme.TextPrimary)
        Dim muted = If(featured, Color.FromArgb(218, 224, 255), CompactUiTheme.TextSecondary)
        Dim accent = If(rank = 2, Color.FromArgb(101, 120, 148), If(rank = 3, Color.FromArgb(173, 104, 57), CompactUiTheme.Primary))
        Using outline = PopularCardOutline(bounds, 12)
            If featured Then
                Using fill As New LinearGradientBrush(bounds, CompactUiTheme.Primary, Color.FromArgb(91, 64, 146), 0.0F)
                    graphics.FillPath(fill, outline)
                End Using
                Using decoration As New SolidBrush(Color.FromArgb(16, Color.White))
                    graphics.FillEllipse(decoration, card.Width - 310, -110, 360, 360)
                    graphics.FillEllipse(decoration, card.Width - 140, -40, 220, 220)
                End Using
            Else
                Using fill As New SolidBrush(If(hovered OrElse card.Focused, Color.FromArgb(240, 243, 255), CompactUiTheme.Surface))
                    graphics.FillPath(fill, outline)
                End Using
            End If
            Using pen As New Pen(If(card.Focused, CompactUiTheme.Accent, If(featured OrElse hovered, CompactUiTheme.Primary, CompactUiTheme.Border)), If(card.Focused, 2.0F, 1.0F))
                graphics.DrawPath(pen, outline)
            End Using
        End Using

        Dim badge As New Rectangle(If(featured, 22, 16), If(featured, 35, 20), If(featured, 54, 34), If(featured, 54, 34))
        Using fill As New SolidBrush(If(featured, Color.FromArgb(48, Color.White), If(rank = 3, Color.FromArgb(253, 239, 225), Color.FromArgb(236, 240, 248))))
            graphics.FillEllipse(fill, badge)
        End Using
        Using rankFont = FixedLayout.CreateFont("Segoe UI Semibold", If(featured, 19.0F, 11.0F), FontStyle.Bold)
            TextRenderer.DrawText(graphics, rank.ToString("00"), rankFont, badge, If(featured, Color.White, accent),
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
        End Using

        Dim textLeft = If(featured, 98, 64)
        Using titleFont = FixedLayout.CreateFont("Segoe UI Semibold", If(featured, 21.0F, 11.5F), FontStyle.Bold),
              smallFont = FixedLayout.CreateFont("Segoe UI", 8.5F),
              countFont = FixedLayout.CreateFont("Segoe UI Semibold", If(featured, 27.0F, 11.0F), FontStyle.Bold),
              badgeFont = FixedLayout.CreateFont("Segoe UI Semibold", 8.0F, FontStyle.Bold)
            If featured Then
                TextRenderer.DrawText(graphics, "MOST PLAYED THIS WEEK", badgeFont, New Rectangle(textLeft, 20, card.Width - 340, 18), muted, TextFormatFlags.NoPadding)
            End If
            Dim titleBounds As New Rectangle(textLeft, If(featured, 42, 18), card.Width - textLeft - If(featured, 250, 20), If(featured, 38, 44))
            TextRenderer.DrawText(graphics, title, titleFont, titleBounds, foreground,
                TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis Or If(featured, TextFormatFlags.SingleLine, TextFormatFlags.WordBreak))

            Dim platformBounds As New Rectangle(textLeft, If(featured, 91, 78), TextRenderer.MeasureText(platform, badgeFont).Width + 14, 22)
            Using pill = PopularCardOutline(platformBounds, 6), fill As New SolidBrush(If(featured, Color.FromArgb(38, Color.White), Color.FromArgb(237, 240, 250)))
                graphics.FillPath(fill, pill)
            End Using
            TextRenderer.DrawText(graphics, platform, badgeFont, platformBounds, If(featured, Color.White, CompactUiTheme.Primary),
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
            If featured Then
                TextRenderer.DrawText(graphics, plays.ToString("N0"), countFont, New Rectangle(card.Width - 226, 34, 178, 48), Color.White,
                    TextFormatFlags.Right Or TextFormatFlags.NoPadding)
                TextRenderer.DrawText(graphics, If(plays = 1, "play this week", "plays this week"), smallFont, New Rectangle(card.Width - 226, 86, 178, 24), muted,
                    TextFormatFlags.Right Or TextFormatFlags.NoPadding)
            Else
                TextRenderer.DrawText(graphics, $"{plays:N0} {If(plays = 1, "play", "plays")}", countFont, New Rectangle(card.Width - 154, 78, 132, 24), foreground,
                    TextFormatFlags.Right Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
            End If
        End Using
    End Sub

    Private Shared Function PopularCardOutline(bounds As Rectangle, radius As Integer) As GraphicsPath
        Dim path As New GraphicsPath()
        Dim diameter = radius * 2
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    Private Function CreateActivityStatCard(
        title As String,
        initialValue As String,
        hint As String,
        accentColor As Color,
        ByRef valueLabel As Label,
        ByRef hintLabel As Label
    ) As Panel
        Dim border As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(1)
        }
        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill
        }
        Dim accent As New Panel With {
            .BackColor = accentColor,
            .Dock = DockStyle.Left,
            .Width = 4
        }
        Dim content As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(15, 10, 12, 8),
            .RowCount = 3
        }
        content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        content.RowStyles.Add(New RowStyle(SizeType.Absolute, 18.0F))
        content.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        content.RowStyles.Add(New RowStyle(SizeType.Absolute, 18.0F))

        Dim titleLabel As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = title,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        valueLabel = New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 17.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = initialValue,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        hintLabel = New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.5F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = hint,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        content.Controls.Add(titleLabel, 0, 0)
        content.Controls.Add(valueLabel, 0, 1)
        content.Controls.Add(hintLabel, 0, 2)
        surface.Controls.Add(content)
        surface.Controls.Add(accent)
        accent.BringToFront()
        border.Controls.Add(surface)
        Return border
    End Function

    Private Sub ActivityRefresh_Click(sender As Object, e As EventArgs)
        LoadPlaytimesToListView()
    End Sub

    Private Sub UpdateActivitySummary(entries As IEnumerable(Of PlaytimeEntry))
        Dim activityEntries = If(entries, Enumerable.Empty(Of PlaytimeEntry)()).ToList()
        Dim totalTime = activityEntries.Aggregate(TimeSpan.Zero, Function(total, entry) total.Add(entry.PlayTime))
        Dim totalSessions = activityEntries.Sum(Function(entry) entry.Sessions)
        Dim mostPlayed = activityEntries.OrderByDescending(Function(entry) entry.PlayTime).FirstOrDefault()

        _lblActivityTotalTime.Text = FormatActivityDuration(totalTime)
        _lblActivitySessions.Text = totalSessions.ToString("N0")
        _lblActivityApps.Text = activityEntries.Count.ToString("N0")
        _lblActivityMostPlayed.Text = If(mostPlayed Is Nothing, ChrW(&H2014), mostPlayed.AppName.Replace("_", " "))
        _lblActivityMostPlayedHint.Text = If(
            mostPlayed Is Nothing,
            "No playtime recorded",
            $"{FormatActivityDuration(mostPlayed.PlayTime)}  {ChrW(&H2022)}  {mostPlayed.Sessions} session{If(mostPlayed.Sessions = 1, String.Empty, "s")}")

        _lblActivityHistoryCount.Text = $"{activityEntries.Count:N0} app{If(activityEntries.Count = 1, String.Empty, "s")}"
        UpdateActivityAccessibility()
        Dim hasActivity = activityEntries.Count > 0
        lvwPlaytimes.Visible = hasActivity
        _activityEmptyState.Visible = Not hasActivity
        If Not hasActivity Then _activityEmptyState.BringToFront()
    End Sub

    Private Function FormatActivityDuration(duration As TimeSpan) As String
        If duration <= TimeSpan.Zero Then Return "0m"
        If duration.TotalHours >= 1 Then Return $"{Math.Floor(duration.TotalHours):0}h {duration.Minutes}m"
        If duration.TotalMinutes >= 1 Then Return $"{Math.Floor(duration.TotalMinutes):0}m {duration.Seconds}s"
        Return $"{Math.Max(1, duration.Seconds)}s"
    End Function

    Private Sub ActivityList_SizeChanged(sender As Object, e As EventArgs)
        ResizeActivityColumns()
    End Sub

    Private Sub ResizeActivityColumns()
        If lvwPlaytimes Is Nothing OrElse lvwPlaytimes.Columns.Count < 3 Then Return
        Dim available = Math.Max(420, lvwPlaytimes.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4)
        Dim sessionsWidth = 104
        Dim timeWidth = Math.Max(160, CInt(available * 0.2F))
        lvwPlaytimes.Columns(0).Width = Math.Max(180, available - timeWidth - sessionsWidth)
        lvwPlaytimes.Columns(1).Width = timeWidth
        lvwPlaytimes.Columns(2).Width = sessionsWidth
    End Sub

    Private Sub StyleSettingsView()
        tpConfig.SuspendLayout()
        tpConfig.Controls.Clear()
        tpConfig.BackColor = CompactUiTheme.AppBackground
        tpConfig.Padding = New Padding(16, 14, 16, 16)

        Dim root As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 2
        }
        root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        root.RowStyles.Add(New RowStyle(SizeType.Absolute, 58.0F))
        root.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim header As New Panel With {
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim titleLabel As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 17.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Location = New Point(0, 0),
            .Size = New Size(340, 31),
            .Text = "Settings",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim subtitleLabel As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Location = New Point(2, 32),
            .Size = New Size(560, 20),
            .Text = "Configure the launcher, emulators, and connected services.",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        header.Controls.AddRange(New Control() {titleLabel, subtitleLabel})

        Dim shellBorder As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(1)
        }
        Dim shell As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 3,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 1
        }
        shell.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 210.0F))
        shell.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 1.0F))
        shell.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        shell.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        shellBorder.Controls.Add(shell)

        Dim navigationSurface As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(12, 14, 12, 12),
            .RowCount = 2
        }
        navigationSurface.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        navigationSurface.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))
        navigationSurface.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        Dim navigationTitle As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "CATEGORIES",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        _settingsNavigation = New ListBox With {
            .BackColor = CompactUiTheme.Surface,
            .BorderStyle = BorderStyle.None,
            .Dock = DockStyle.Fill,
            .DrawMode = DrawMode.OwnerDrawFixed,
            .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
            .ForeColor = CompactUiTheme.TextPrimary,
            .IntegralHeight = False,
            .ItemHeight = 44,
            .Margin = New Padding(0),
            .Name = "SettingsNavigation"
        }
        _settingsNavigation.Items.AddRange(New Object() {
            "General",
            "SDKs",
            "Emulators",
            "Display",
            "Network",
            "Help & About"
        })
        AddHandler _settingsNavigation.DrawItem, AddressOf SettingsNavigation_DrawItem
        AddHandler _settingsNavigation.SelectedIndexChanged, AddressOf SettingsNavigation_SelectedIndexChanged
        navigationSurface.Controls.Add(navigationTitle, 0, 0)
        navigationSurface.Controls.Add(_settingsNavigation, 0, 1)

        Dim separator As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim pagesHost As New Panel With {
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }

        Dim generalPage = BuildGeneralSettingsPage()
        Dim sdkPage = BuildSdkSettingsPage()
        Dim emulatorPage = BuildEmulatorSettingsPage()
        Dim displayPage = BuildDisplaySettingsPage()
        Dim networkPage = BuildNetworkSettingsPage()
        Dim helpPage = BuildHelpSettingsPage()
        _settingsPages = New List(Of Panel) From {
            generalPage,
            sdkPage,
            emulatorPage,
            displayPage,
            networkPage,
            helpPage
        }
        For Each page In _settingsPages
            page.Visible = False
            pagesHost.Controls.Add(page)
        Next

        shell.Controls.Add(navigationSurface, 0, 0)
        shell.Controls.Add(separator, 1, 0)
        shell.Controls.Add(pagesHost, 2, 0)
        root.Controls.Add(header, 0, 0)
        root.Controls.Add(shellBorder, 0, 1)
        tpConfig.Controls.Add(root)

        _settingsNavigation.SelectedIndex = 0
        tpConfig.ResumeLayout(True)
    End Sub

    Private Sub SettingsNavigation_DrawItem(sender As Object, e As DrawItemEventArgs)
        If e.Index < 0 Then Return

        Dim selected = (e.State And DrawItemState.Selected) = DrawItemState.Selected
        Dim background = If(selected, Color.FromArgb(235, 238, 251), CompactUiTheme.Surface)
        Dim foreground = If(selected, CompactUiTheme.Primary, CompactUiTheme.TextPrimary)
        Using backgroundBrush As New SolidBrush(background)
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds)
        End Using
        If selected Then
            Using accentBrush As New SolidBrush(CompactUiTheme.Primary)
                e.Graphics.FillRectangle(accentBrush, New Rectangle(e.Bounds.Left, e.Bounds.Top, 4, e.Bounds.Height))
            End Using
        End If

        Dim textBounds = New Rectangle(e.Bounds.Left + 16, e.Bounds.Top, e.Bounds.Width - 22, e.Bounds.Height)
        Using navigationFont = FixedLayout.CreateFont("Segoe UI", 9.5F, If(selected, FontStyle.Bold, FontStyle.Regular))
            TextRenderer.DrawText(
                e.Graphics,
                _settingsNavigation.Items(e.Index).ToString(),
                navigationFont,
                textBounds,
                foreground,
                TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        End Using
        If (e.State And DrawItemState.Focus) = DrawItemState.Focus Then
            e.DrawFocusRectangle()
        End If
    End Sub

    Private Sub SettingsNavigation_SelectedIndexChanged(sender As Object, e As EventArgs)
        If _settingsPages Is Nothing Then Return
        For index = 0 To _settingsPages.Count - 1
            Dim selected = index = _settingsNavigation.SelectedIndex
            _settingsPages(index).Visible = selected
            If selected Then _settingsPages(index).BringToFront()
        Next
    End Sub

    Private Function CreateSettingsPage(title As String, subtitle As String, ByRef content As FlowLayoutPanel) As Panel
        Dim page As New Panel With {
            .AccessibleName = $"{title} settings",
            .AccessibleDescription = subtitle,
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim layout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(18, 14, 10, 10),
            .RowCount = 2
        }
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 62.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim pageHeader As New Panel With {
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim pageTitle As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 15.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Location = New Point(0, 0),
            .Size = New Size(440, 28),
            .Text = title,
            .TextAlign = ContentAlignment.MiddleLeft,
            .UseMnemonic = False
        }
        Dim pageSubtitle As New Label With {
            .AutoSize = False,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Location = New Point(1, 30),
            .Size = New Size(760, 22),
            .Text = subtitle,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        pageHeader.Controls.AddRange(New Control() {pageTitle, pageSubtitle})

        content = New FlowLayoutPanel With {
            .AutoScroll = True,
            .BackColor = CompactUiTheme.AppBackground,
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.LeftToRight,
            .Margin = New Padding(0),
            .Padding = New Padding(0, 0, 0, 12),
            .WrapContents = True
        }
        AddHandler content.Resize, AddressOf SettingsFlow_Resize
        layout.Controls.Add(pageHeader, 0, 0)
        layout.Controls.Add(content, 0, 1)
        page.Controls.Add(layout)
        Return page
    End Function

    Private Function CreateSettingsCard(
        title As String,
        subtitle As String,
        height As Integer,
        widthMode As String,
        ByRef content As Panel
    ) As Panel
        Dim border As New Panel With {
            .BackColor = CompactUiTheme.Border,
            .Margin = New Padding(0, 0, 12, 12),
            .Padding = New Padding(1),
            .Size = New Size(640, height),
            .Tag = widthMode
        }
        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0)
        }
        Dim cardLayout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(16, 11, 16, 14),
            .RowCount = 3
        }
        cardLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        cardLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 27.0F))
        cardLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 23.0F))
        cardLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        Dim cardTitle As New Label With {
            .AccessibleName = title,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 11.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = title,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim cardSubtitle As New Label With {
            .AccessibleDescription = subtitle,
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.8F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = subtitle,
            .TextAlign = ContentAlignment.MiddleLeft
        }
        content = New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0, 4, 0, 0)
        }
        cardLayout.Controls.Add(cardTitle, 0, 0)
        cardLayout.Controls.Add(cardSubtitle, 0, 1)
        cardLayout.Controls.Add(content, 0, 2)
        surface.Controls.Add(cardLayout)
        border.Controls.Add(surface)
        Return border
    End Function

    Private Sub SettingsFlow_Resize(sender As Object, e As EventArgs)
        ResizeSettingsCards(TryCast(sender, FlowLayoutPanel))
    End Sub

    Private Sub ResizeSettingsCards(flow As FlowLayoutPanel)
        If flow Is Nothing Then Return
        Dim innerWidth = Math.Max(360, flow.ClientSize.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4)
        Dim fullWidth = Math.Max(360, innerWidth - 12)
        Dim halfWidth = If(innerWidth >= 780, Math.Max(360, (innerWidth - 24) \ 2), fullWidth)

        For Each card As Control In flow.Controls
            card.Width = If(String.Equals(TryCast(card.Tag, String), "half", StringComparison.OrdinalIgnoreCase), halfWidth, fullWidth)
        Next
    End Sub

    Private Function CreateSettingsForm(Optional labelPercent As Single = 42.0F) As TableLayoutPanel
        Dim form As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 2,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 0
        }
        form.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, labelPercent))
        form.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F - labelPercent))
        Return form
    End Function

    Private Sub EnsureSettingsRow(table As TableLayoutPanel, row As Integer, Optional height As Single = 34.0F)
        table.RowCount = Math.Max(table.RowCount, row + 1)
        While table.RowStyles.Count <= row
            table.RowStyles.Add(New RowStyle(SizeType.Absolute, height))
        End While
    End Sub

    Private Function CreateSettingsFieldLabel(text As String) As Label
        Return New Label With {
            .AccessibleName = text,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Margin = New Padding(4, 0, 8, 0),
            .Text = text,
            .TextAlign = ContentAlignment.MiddleLeft,
            .UseMnemonic = False
        }
    End Function

    Private Sub AddSettingsField(table As TableLayoutPanel, row As Integer, labelText As String, control As Control)
        EnsureSettingsRow(table, row)
        PrepareSettingsInput(control)
        control.AccessibleName = labelText
        control.TabIndex = row
        table.Controls.Add(CreateSettingsFieldLabel(labelText), 0, row)
        table.Controls.Add(control, 1, row)
    End Sub

    Private Sub AddSettingsCheck(table As TableLayoutPanel, row As Integer, checkBox As CheckBox)
        EnsureSettingsRow(table, row, 32.0F)
        PrepareSettingsInput(checkBox)
        checkBox.TabIndex = row
        table.Controls.Add(checkBox, 0, row)
        table.SetColumnSpan(checkBox, table.ColumnCount)
    End Sub

    Private Sub PrepareSettingsInput(control As Control)
        control.Font = FixedLayout.CreateFont("Segoe UI", 9.0F)
        control.ForeColor = CompactUiTheme.TextPrimary
        If TypeOf control Is ComboBox Then
            Dim combo = DirectCast(control, ComboBox)
            combo.BackColor = Color.FromArgb(246, 247, 250)
            combo.Dock = DockStyle.Fill
            combo.FlatStyle = FlatStyle.Flat
            combo.Margin = New Padding(4, 5, 4, 5)
        ElseIf TypeOf control Is TextBox Then
            Dim textBox = DirectCast(control, TextBox)
            textBox.BackColor = Color.FromArgb(249, 250, 252)
            textBox.BorderStyle = BorderStyle.FixedSingle
            textBox.Dock = DockStyle.Fill
            textBox.Margin = New Padding(4, 5, 4, 5)
        ElseIf TypeOf control Is CheckBox Then
            Dim checkBox = DirectCast(control, CheckBox)
            checkBox.AutoSize = False
            checkBox.BackColor = CompactUiTheme.Surface
            checkBox.Dock = DockStyle.Fill
            checkBox.FlatStyle = FlatStyle.Flat
            checkBox.Margin = New Padding(4, 2, 4, 2)
            checkBox.UseVisualStyleBackColor = False
        End If
    End Sub

    Private Sub StyleSettingsButton(button As Button, Optional primary As Boolean = False)
        button.AutoSize = False
        button.FlatStyle = FlatStyle.Flat
        button.FlatAppearance.BorderSize = 1
        button.Font = FixedLayout.CreateFont("Segoe UI", 9.0F, If(primary, FontStyle.Bold, FontStyle.Regular))
        button.Height = 36
        button.Margin = New Padding(4, 4, 8, 4)
        button.Padding = New Padding(10, 0, 10, 0)
        button.UseVisualStyleBackColor = False
        If primary Then
            CompactUiTheme.StylePrimaryButton(button)
        Else
            CompactUiTheme.StyleSecondaryButton(button)
        End If
    End Sub

    Private Function BuildGeneralSettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "General",
            "Common launcher tools and library management shortcuts.",
            flow)

        Dim cardContent As Panel = Nothing
        Dim actionsCard = CreateSettingsCard(
            "Launcher tools",
            "Open frequently used management tools",
            154,
            "full",
            cardContent)
        Dim actions As New FlowLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.LeftToRight,
            .Margin = New Padding(0),
            .Padding = New Padding(0, 5, 0, 0),
            .WrapContents = True
        }
        btnSaveDataManagement.Text = "Manage save data"
        btnLaunchKey2Pad.Text = "Controller mapping"
        btnAddCustomApps.Text = "Add custom apps"
        For Each button In New Button() {btnSaveDataManagement, btnLaunchKey2Pad, btnAddCustomApps}
            StyleSettingsButton(button)
            button.Width = 210
            actions.Controls.Add(button)
        Next
        cardContent.Controls.Add(actions)
        flow.Controls.Add(actionsCard)

        Dim libraryContent As Panel = Nothing
        Dim libraryCard = CreateSettingsCard(
            "Game list",
            "Choose how game titles and app variants appear.",
            160,
            "full",
            libraryContent)
        Dim libraryForm = CreateSettingsForm()
        _cbxGameTitleLanguage = New ComboBox With {
            .Name = "GameTitleLanguage",
            .DropDownStyle = ComboBoxStyle.DropDownList
        }
        _cbxGameTitleLanguage.Items.AddRange(New Object() {"English", "Japanese"})
        _cbxGameTitleLanguage.SelectedItem = GameTitleLanguage
        AddSettingsField(libraryForm, 0, "Game title language", _cbxGameTitleLanguage)
        _chkHideOriginalApps = New CheckBox With {
            .Name = "HideOriginalApps",
            .AccessibleName = "Hide Non Working Apps",
            .AccessibleDescription = "Hide variants whose where they do not work",
            .Text = "Hide Non Working Apps",
            .Checked = HideOriginalApps
        }
        AddSettingsCheck(libraryForm, 1, _chkHideOriginalApps)
        libraryContent.Controls.Add(libraryForm)
        flow.Controls.Add(libraryCard)
        AddHandler _cbxGameTitleLanguage.SelectedIndexChanged, AddressOf GameTitleLanguage_SelectedIndexChanged
        AddHandler _chkHideOriginalApps.CheckedChanged, AddressOf HideOriginalApps_CheckedChanged

        Dim wikiContent As Panel = Nothing
        Dim wikiCard = CreateSettingsCard(
            "Online app details",
            "Enrich selected apps with information from KeitaiWiki.",
            156,
            "full",
            wikiContent)
        Dim wikiLayout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .RowCount = 2
        }
        wikiLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        wikiLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34.0F))
        wikiLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        _chkEnableKeitaiWiki = New CheckBox With {
            .AccessibleName = "Show KeitaiWiki information",
            .AccessibleDescription = "When enabled, selecting an app may contact KeitaiWiki to retrieve additional app information.",
            .Text = "Show KeitaiWiki information in app details"
        }
        PrepareSettingsInput(_chkEnableKeitaiWiki)
        Dim wikiNote As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.8F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Padding = New Padding(4, 2, 4, 0),
            .Text = "This is a WIP, as we finetune the integration.",
            .TextAlign = ContentAlignment.TopLeft
        }
        wikiLayout.Controls.Add(_chkEnableKeitaiWiki, 0, 0)
        wikiLayout.Controls.Add(wikiNote, 0, 1)
        wikiContent.Controls.Add(wikiLayout)
        flow.Controls.Add(wikiCard)
        AddHandler _chkEnableKeitaiWiki.CheckedChanged, AddressOf EnableKeitaiWiki_CheckedChanged

        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Function GetGameDisplayTitle(game As Game) As String
        If String.Equals(GameTitleLanguage, "Japanese", StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.IsNullOrWhiteSpace(game.JPTitle) Then
            Return game.JPTitle
        End If
        Return game.ENTitle
    End Function

    Private Sub ApplyGameTitleLanguageSettingFromConfig()
        If _cbxGameTitleLanguage Is Nothing Then Return
        _applyingGameTitleLanguageSetting = True
        Try
            _cbxGameTitleLanguage.SelectedItem = GameTitleLanguage
        Finally
            _applyingGameTitleLanguageSetting = False
        End Try
    End Sub

    Private Sub GameTitleLanguage_SelectedIndexChanged(sender As Object, e As EventArgs)
        If _applyingGameTitleLanguageSetting OrElse _cbxGameTitleLanguage?.SelectedItem Is Nothing Then Return
        GameTitleLanguage = _cbxGameTitleLanguage.SelectedItem.ToString()
        configManager.UpdateSetting("GameTitleLanguage", GameTitleLanguage)

        ' Update labels in place to retain the current selection, variants, filters, and scroll position.
        ListViewGames.BeginUpdate()
        Try
            For Each item As ListViewItem In ListViewGames.Items
                Dim game = TryCast(item.Tag, Game)
                If game IsNot Nothing Then item.Text = GetGameDisplayTitle(game)
            Next
        Finally
            ListViewGames.EndUpdate()
        End Try
        RenderPopularApps()
    End Sub

    Private Sub ApplyHideOriginalAppsSettingFromConfig()
        If _chkHideOriginalApps Is Nothing Then Return
        _applyingHideOriginalAppsSetting = True
        Try
            _chkHideOriginalApps.Checked = HideOriginalApps
        Finally
            _applyingHideOriginalAppsSetting = False
        End Try
    End Sub

    Private Async Sub HideOriginalApps_CheckedChanged(sender As Object, e As EventArgs)
        If _applyingHideOriginalAppsSetting OrElse _chkHideOriginalApps Is Nothing Then Return
        HideOriginalApps = _chkHideOriginalApps.Checked
        configManager.UpdateSetting("HideOriginalApps", HideOriginalApps.ToString().ToLowerInvariant())

        If ListViewGames.SelectedItems.Count <> 1 Then Return
        Dim selectedGame = TryCast(ListViewGames.SelectedItems(0).Tag, Game)
        Await PrepareSelectedGameAsync(selectedGame)
    End Sub

    Public Sub ApplyKeitaiWikiSettingFromConfig()
        If _chkEnableKeitaiWiki Is Nothing Then Return
        _applyingKeitaiWikiSetting = True
        Try
            _chkEnableKeitaiWiki.Checked = EnableKeitaiWiki
        Finally
            _applyingKeitaiWikiSetting = False
        End Try
    End Sub

    Private Sub EnableKeitaiWiki_CheckedChanged(sender As Object, e As EventArgs)
        If _applyingKeitaiWikiSetting OrElse _chkEnableKeitaiWiki Is Nothing Then Return
        EnableKeitaiWiki = _chkEnableKeitaiWiki.Checked
        configManager.UpdateSetting("EnableKeitaiWiki", EnableKeitaiWiki.ToString().ToLowerInvariant())

        If ListViewGames.SelectedItems.Count > 0 Then
            Dim selectedGame = TryCast(ListViewGames.SelectedItems(0).Tag, Game)
            If selectedGame Is Nothing Then Return

            Dim installed = IsGameInstalled(selectedGame)
            CancelKeitaiWikiLookup(True)
            If installed AndAlso File.Exists(CurrentSelectedGameJAM) Then
                ShowInstalledGameDetails(selectedGame)
            Else
                ShowSelectedGameSummary(selectedGame, installed, Not isOnline)
            End If
        Else
            CancelKeitaiWikiLookup(True)
        End If
    End Sub

    Private Function BuildSdkSettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "SDKs",
            "Choose the default runtime used for each supported mobile platform.",
            flow)

        Dim cardContent As Panel = Nothing
        Dim sdkCard = CreateSettingsCard(
            "Default SDKs",
            "These defaults are used when launching apps from the Library.",
            280,
            "full",
            cardContent)
        Dim sdkGrid As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 4,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 5
        }
        sdkGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 19.0F))
        sdkGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 31.0F))
        sdkGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 19.0F))
        sdkGrid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 31.0F))
        For row = 0 To 4
            sdkGrid.RowStyles.Add(New RowStyle(SizeType.Percent, 20.0F))
        Next
        AddSdkSettingsField(sdkGrid, 0, 0, "DoJa", cbxDojaSDK)
        AddSdkSettingsField(sdkGrid, 0, 2, "Star", cbxStarSDK)
        AddSdkSettingsField(sdkGrid, 1, 0, "SoftBank", cbxSoftbankSDK)
        AddSdkSettingsField(sdkGrid, 1, 2, "J-Sky", cbxJSKYSDK)
        AddSdkSettingsField(sdkGrid, 2, 0, "Vodafone", cbxVodafoneSDK)
        AddSdkSettingsField(sdkGrid, 2, 2, "AirEdge", cbxAirEdgeSDK)
        AddSdkSettingsField(sdkGrid, 3, 0, "EZWeb EZPlus", cbxEZWebEZPlusSDK)
        AddSdkSettingsField(sdkGrid, 3, 2, "Flash", cbxFlashSDK)
        AddSdkSettingsField(sdkGrid, 4, 0, "EZWeb BREW", cbxEZWebBREWSDK)
        cardContent.Controls.Add(sdkGrid)
        flow.Controls.Add(sdkCard)
        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Sub AddSdkSettingsField(table As TableLayoutPanel, row As Integer, column As Integer, labelText As String, combo As ComboBox)
        PrepareSettingsInput(combo)
        combo.AccessibleName = $"{labelText} default SDK"
        combo.AccessibleDescription = $"Choose the default SDK used for {labelText} apps."
        combo.TabIndex = (row * 2) + (column \ 2)
        table.Controls.Add(CreateSettingsFieldLabel(labelText), column, row)
        table.Controls.Add(combo, column + 1, row)
    End Sub

    Private Function BuildEmulatorSettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "Emulators",
            "Fine-tune runtime behavior for the emulators used by the launcher.",
            flow)

        Dim runtimeContent As Panel = Nothing
        Dim runtimeCard = CreateSettingsCard(
            "DoJa / Star runtime",
            "Audio, interface, and rendering behavior.",
            282,
            "half",
            runtimeContent)
        Dim runtimeForm = CreateSettingsForm(43.0F)
        Dim audioPanel As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 2,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .RowCount = 1
        }
        audioPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 112.0F))
        audioPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        audioPanel.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        PrepareSettingsInput(cbxAudioType)
        cbxAudioType.Margin = New Padding(4, 5, 6, 5)
        lblAudioWarning.AutoSize = False
        lblAudioWarning.Dock = DockStyle.Fill
        lblAudioWarning.Font = FixedLayout.CreateFont("Segoe UI", 7.8F)
        lblAudioWarning.ForeColor = CompactUiTheme.Danger
        lblAudioWarning.Margin = New Padding(0)
        lblAudioWarning.TextAlign = ContentAlignment.MiddleLeft
        audioPanel.Controls.Add(cbxAudioType, 0, 0)
        audioPanel.Controls.Add(lblAudioWarning, 1, 0)
        AddSettingsField(runtimeForm, 0, "Audio type", audioPanel)
        AddSettingsCheck(runtimeForm, 1, chkbxHidePhoneUI)
        AddSettingsCheck(runtimeForm, 2, chkbxModifyJamFiles)
        AddSettingsCheck(runtimeForm, 3, chkbxEnableHighPerformanceEmulator)
        AddSettingsCheck(runtimeForm, 4, chkboxEnforceHardwareRendering)
        AddSettingsField(runtimeForm, 5, "Rendering resolution", cbxInternalRenderingResolution)
        runtimeContent.Controls.Add(runtimeForm)

        Dim openDojaContent As Panel = Nothing
        Dim guiSettingsHint = "For keybinds, controllers, graphics, and other settings, launch the GUI and configure them there."
        Dim openDojaCard = CreateSettingsCard(
            "OpenDoJa",
            "Configure scaling, audio, fonts, and launch behavior.",
            330,
            "half",
            openDojaContent)
        Dim openDojaForm = CreateSettingsForm(43.0F)
        AddSettingsField(openDojaForm, 0, "Host scale", cbxOpenDojaHostScale)
        AddSettingsField(openDojaForm, 1, "Audio type", cbxOpenDojaAudioType)
        AddSettingsField(openDojaForm, 2, "Font type", cbxOpenDojaFontType)
        AddSettingsField(openDojaForm, 3, "Launch type", cbxOpenDojaLaunchType)
        EnsureSettingsRow(openDojaForm, 4, 44.0F)
        btnOpenDojaLaunchGUI.Text = "Launch OpenDoJa GUI"
        StyleSettingsButton(btnOpenDojaLaunchGUI, True)
        btnOpenDojaLaunchGUI.Width = 180
        btnOpenDojaLaunchGUI.TabIndex = 4
        openDojaForm.Controls.Add(btnOpenDojaLaunchGUI, 0, 4)
        openDojaForm.SetColumnSpan(btnOpenDojaLaunchGUI, 2)
        EnsureSettingsRow(openDojaForm, 5, 64.0F)
        Dim openDojaHint = CreateSettingsFieldLabel(guiSettingsHint)
        openDojaHint.ForeColor = CompactUiTheme.TextSecondary
        openDojaForm.Controls.Add(openDojaHint, 0, 5)
        openDojaForm.SetColumnSpan(openDojaHint, 2)
        openDojaContent.Controls.Add(openDojaForm)

        Dim sjmeContent As Panel = Nothing
        Dim sjmeCard = CreateSettingsCard(
            "SquirrelJME",
            "Configure launch mode, display scaling, and updates.",
            190,
            "half",
            sjmeContent)
        Dim sjmeForm = CreateSettingsForm(43.0F)
        AddSettingsField(sjmeForm, 0, "Launch option", cbxSJMELaunchOption)
        AddSettingsField(sjmeForm, 1, "Scaling", cbxSJMEScaling)
        EnsureSettingsRow(sjmeForm, 2, 40.0F)
        StyleSettingsButton(btnSJMEUpdate)
        btnSJMEUpdate.Dock = DockStyle.Fill
        btnSJMEUpdate.Margin = New Padding(4, 3, 4, 3)
        sjmeForm.Controls.Add(btnSJMEUpdate, 0, 2)
        sjmeForm.SetColumnSpan(btnSJMEUpdate, 2)
        sjmeContent.Controls.Add(sjmeForm)

        Dim remexaContent As Panel = Nothing
        Dim remexaCard = CreateSettingsCard(
            "ReMEXA",
            "Open the ReMEXA interface for advanced options not yet exposed here.",
            190,
            "half",
            remexaContent)
        Dim remexaActions = CreateSettingsForm()
        EnsureSettingsRow(remexaActions, 0, 44.0F)
        btnReMEXALaunchGUI.Text = "Launch ReMEXA GUI"
        StyleSettingsButton(btnReMEXALaunchGUI, True)
        btnReMEXALaunchGUI.Width = 180
        btnReMEXALaunchGUI.TabIndex = 0
        remexaActions.Controls.Add(btnReMEXALaunchGUI, 0, 0)
        remexaActions.SetColumnSpan(btnReMEXALaunchGUI, 2)
        EnsureSettingsRow(remexaActions, 1, 64.0F)
        Dim remexaHint = CreateSettingsFieldLabel(guiSettingsHint)
        remexaHint.ForeColor = CompactUiTheme.TextSecondary
        remexaActions.Controls.Add(remexaHint, 0, 1)
        remexaActions.SetColumnSpan(remexaHint, 2)
        remexaContent.Controls.Add(remexaActions)

        Dim ruffleContent As Panel = Nothing
        Dim ruffleCard = CreateSettingsCard(
            "Ruffle",
            "Set the initial window size for Flash apps.",
            120,
            "half",
            ruffleContent)
        Dim ruffleForm = CreateSettingsForm(43.0F)
        _cbxFlashWindowScale = New ComboBox With {
            .Name = "FlashWindowScale",
            .DropDownStyle = ComboBoxStyle.DropDownList
        }
        _cbxFlashWindowScale.Items.AddRange(New Object() {"1", "2", "3", "4"})
        AddSettingsField(ruffleForm, 0, "Flash scale", _cbxFlashWindowScale)
        AddHandler _cbxFlashWindowScale.SelectionChangeCommitted,
            Sub() configManager.UpdateSetting("FlashWindowScale", _cbxFlashWindowScale.SelectedItem.ToString())
        ruffleContent.Controls.Add(ruffleForm)

        flow.Controls.Add(runtimeCard)
        flow.Controls.Add(openDojaCard)
        flow.Controls.Add(sjmeCard)
        flow.Controls.Add(remexaCard)
        flow.Controls.Add(ruffleCard)
        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Function BuildDisplaySettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "Display",
            "Manage visual enhancement and shader preferences.",
            flow)

        Dim shaderContent As Panel = Nothing
        Dim shaderCard = CreateSettingsCard(
            "ShaderGlass",
            "Select the shader applied when ShaderGlass is enabled in Play Options.",
            160,
            "full",
            shaderContent)
        Dim shaderForm = CreateSettingsForm(24.0F)
        shaderForm.Dock = DockStyle.Top
        shaderForm.Height = 34
        AddSettingsField(shaderForm, 0, "Default shader", cbxShaderGlass_Shader)
        cbxShaderGlass_Shader.DropDownStyle = ComboBoxStyle.DropDownList
        cbxShaderGlass_Shader.Dock = DockStyle.None
        cbxShaderGlass_Shader.Anchor = AnchorStyles.Left Or AnchorStyles.Right
        shaderContent.Controls.Add(shaderForm)
        flow.Controls.Add(shaderCard)
        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Function BuildNetworkSettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "Network",
            "Manage the identifiers and URL handling used by supported online apps.",
            flow)

        Dim networkContent As Panel = Nothing
        Dim networkCard = CreateSettingsCard(
            "Network identity",
            "A Network UID and Terminal ID are required for supported online features.",
            320,
            "full",
            networkContent)
        Dim networkForm As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 3,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 5
        }
        networkForm.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 130.0F))
        networkForm.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 310.0F))
        networkForm.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        networkForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 44.0F))
        networkForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 38.0F))
        networkForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 38.0F))
        networkForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 34.0F))
        networkForm.RowStyles.Add(New RowStyle(SizeType.Absolute, 44.0F))

        Dim identityHelp As New LinkLabel With {
            .AccessibleName = "Request a Network UID and Terminal ID on the Keitai World Discord",
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .LinkColor = CompactUiTheme.Primary,
            .Text = "Join the Keitai World Discord and visit #butler-sheep to request a UID/TID.",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        identityHelp.Links.Clear()
        identityHelp.Links.Add(identityHelp.Text.IndexOf("Keitai World Discord", StringComparison.Ordinal), "Keitai World Discord".Length, "https://discord.com/invite/tWUYbF3N9F")
        AddHandler identityHelp.LinkClicked,
            Async Sub(sender, e)
                Await UtilManager.OpenURLAsync(CStr(e.Link.LinkData))
            End Sub
        networkForm.Controls.Add(identityHelp, 0, 0)
        networkForm.SetColumnSpan(identityHelp, 3)

        PrepareSettingsInput(txtCurrentUID)
        PrepareSettingsInput(txtCurrentTID)
        txtCurrentUID.AccessibleName = "Network UID"
        txtCurrentUID.AccessibleDescription = "The Network UID used by supported online apps."
        txtCurrentTID.AccessibleName = "Terminal ID"
        txtCurrentTID.AccessibleDescription = "The Terminal ID used by supported online apps."
        For Each warning In New Label() {lblInvalidUID, lblInvalidTID}
            warning.AutoSize = False
            warning.Dock = DockStyle.Fill
            warning.Font = FixedLayout.CreateFont("Segoe UI", 8.5F, FontStyle.Bold)
            warning.ForeColor = CompactUiTheme.Danger
            warning.Margin = New Padding(10, 0, 4, 0)
            warning.TextAlign = ContentAlignment.MiddleLeft
        Next
        networkForm.Controls.Add(CreateSettingsFieldLabel("Network UID"), 0, 1)
        networkForm.Controls.Add(txtCurrentUID, 1, 1)
        networkForm.Controls.Add(lblInvalidUID, 2, 1)
        networkForm.Controls.Add(CreateSettingsFieldLabel("Terminal ID"), 0, 2)
        networkForm.Controls.Add(txtCurrentTID, 1, 2)
        networkForm.Controls.Add(lblInvalidTID, 2, 2)
        PrepareSettingsInput(chkboxNetworkModifyURLS)
        networkForm.Controls.Add(chkboxNetworkModifyURLS, 0, 3)
        networkForm.SetColumnSpan(chkboxNetworkModifyURLS, 3)
        btnUpdateNetworkUID.Text = "Update network identity"
        StyleSettingsButton(btnUpdateNetworkUID, True)
        btnUpdateNetworkUID.Width = 220
        btnUpdateNetworkUID.Margin = New Padding(4, 4, 4, 4)
        networkForm.Controls.Add(btnUpdateNetworkUID, 1, 4)
        networkContent.Controls.Add(networkForm)
        flow.Controls.Add(networkCard)
        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Function BuildHelpSettingsPage() As Panel
        Dim flow As FlowLayoutPanel = Nothing
        Dim page = CreateSettingsPage(
            "Help & About",
            "Version information, useful links, and first-line troubleshooting.",
            flow)

        Dim aboutContent As Panel = Nothing
        Dim aboutCard = CreateSettingsCard(
            "About Keitai World Launcher",
            "Project information and useful links.",
            280,
            "half",
            aboutContent)
        Dim aboutLayout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .RowCount = 2
        }
        aboutLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        aboutLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        aboutLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 48.0F))
        lblHelp_AppVer.Dock = DockStyle.Fill
        lblHelp_AppVer.Font = FixedLayout.CreateFont("Segoe UI", 10.0F)
        lblHelp_AppVer.ForeColor = CompactUiTheme.TextPrimary
        lblHelp_AppVer.TextAlign = ContentAlignment.MiddleCenter
        btnVisitKeitaiArchive.Text = "Visit Keitai Archive"
        StyleSettingsButton(btnVisitKeitaiArchive)
        btnVisitKeitaiArchive.Dock = DockStyle.Fill
        btnVisitKeitaiArchive.Margin = New Padding(0, 4, 0, 4)
        aboutLayout.Controls.Add(lblHelp_AppVer, 0, 0)
        aboutLayout.Controls.Add(btnVisitKeitaiArchive, 0, 1)
        aboutContent.Controls.Add(aboutLayout)

        Dim troubleshootingContent As Panel = Nothing
        Dim troubleshootingCard = CreateSettingsCard(
            "Troubleshooting",
            "Try these checks before requesting support.",
            410,
            "half",
            troubleshootingContent)
        lblHelp_troubleshooting.Dock = DockStyle.Fill
        lblHelp_troubleshooting.Font = FixedLayout.CreateFont("Segoe UI", 9.0F)
        lblHelp_troubleshooting.ForeColor = CompactUiTheme.TextPrimary
        lblHelp_troubleshooting.Padding = New Padding(4, 4, 4, 4)
        lblHelp_troubleshooting.TextAlign = ContentAlignment.TopLeft
        troubleshootingContent.Controls.Add(lblHelp_troubleshooting)

        flow.Controls.Add(aboutCard)
        flow.Controls.Add(troubleshootingCard)
        ResizeSettingsCards(flow)
        Return page
    End Function

    Private Sub BuildUnifiedLibraryTabs()
        Dim appsPage As New TabPage("Apps") With {.BackColor = CompactUiTheme.AppBackground, .Padding = New Padding(4)}
        Dim machiPage As New TabPage("Machi-Chara") With {.BackColor = CompactUiTheme.AppBackground, .Padding = New Padding(4)}
        Dim charaPage As New TabPage("Chara-Den") With {.BackColor = CompactUiTheme.AppBackground, .Padding = New Padding(4)}

        _libraryCategoryTabs = New TabControl With {
            .AccessibleName = "Library categories",
            .AccessibleDescription = "Choose Apps, Machi-Chara, or Chara-Den. Use the arrow keys to change categories.",
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
            .ItemSize = New Size(128, 28),
            .Padding = New Point(14, 4),
            .SizeMode = TabSizeMode.Fixed
        }
        _libraryCategoryTabs.TabPages.AddRange(New TabPage() {appsPage, machiPage, charaPage})

        _libraryRoot = New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 2
        }
        _libraryRoot.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        _libraryRoot.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        _libraryRoot.RowStyles.Add(New RowStyle(SizeType.Absolute, 0.0F))
        _libraryRoot.Controls.Add(_libraryCategoryTabs, 0, 0)

        tpAppli.Controls.Clear()
        tpAppli.Controls.Add(_libraryRoot)

        ' Keep the original controls and event wiring, but present the three
        ' content types as compact sub-tabs inside one top-level Library.
        MaterialTabControl1.TabPages.Remove(tpMachiChara)
        MaterialTabControl1.TabPages.Remove(tpCharaDen)

        _appLibraryGrid = CreateLibraryGrid()
        _machiLibraryGrid = CreateLibraryGrid()
        _charaLibraryGrid = CreateLibraryGrid()
        appsPage.Controls.Add(_appLibraryGrid)
        machiPage.Controls.Add(_machiLibraryGrid)
        charaPage.Controls.Add(_charaLibraryGrid)

        AddHandler appsPage.Resize, AddressOf LibraryPage_Resize
        AddHandler machiPage.Resize, AddressOf LibraryPage_Resize
        AddHandler charaPage.Resize, AddressOf LibraryPage_Resize
    End Sub

    Private Function CreateLibraryGrid() As TableLayoutPanel
        Dim grid As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.AppBackground,
            .ColumnCount = 2,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 1
        }
        grid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 39.0F))
        grid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 61.0F))
        grid.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        Return grid
    End Function

    Private Sub BuildCompactAppLayout()
        GroupBox1.Text = "Apps"
        GroupBox1.Dock = DockStyle.Fill
        GroupBox1.Margin = New Padding(0)
        gbxGameInfo.Text = "App details"
        gbxGameInfo.Dock = DockStyle.Fill
        gbxGameInfo.Margin = New Padding(0, 0, 0, 4)
        GroupBox3.Text = "Play options"
        GroupBox3.Dock = DockStyle.Bottom
        GroupBox3.Height = 174
        GroupBox3.Margin = New Padding(0)

        Dim rightPanel As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(6, 0, 0, 0)}
        _appLibraryGrid.Controls.Add(GroupBox1, 0, 0)
        rightPanel.Controls.Add(gbxGameInfo)
        rightPanel.Controls.Add(GroupBox3)
        GroupBox3.BringToFront()
        _appLibraryGrid.Controls.Add(rightPanel, 1, 0)

        BuildGameActionBar()
        BuildAppGachaButton()
        BuildDownloadQueueBar()
        RepositionCompactLaunchOptions()

        AddHandler GroupBox1.Resize, AddressOf GroupBox1_Resize
        AddHandler GroupBox3.Resize, AddressOf PlayOptions_Resize
        AddHandler ListViewGamesVariants.VisibleChanged, AddressOf Variants_VisibleChanged
        txtLVSearch.PlaceholderText = "Search titles"
        cbxFilterType.AccessibleName = "Library filter"
        ListViewGames.MultiSelect = True
        ListViewGames.HideSelection = False
    End Sub

    Private Sub BuildAppGachaButton()
        If _btnAppGacha IsNot Nothing Then Return

        _btnAppGacha = CompactUiTheme.CreateCompactButton("App Gacha")
        _btnAppGacha.Name = "btnAppGacha"
        _btnAppGacha.Size = New Size(106, 25)
        _btnAppGacha.Padding = New Padding(4, 0, 4, 0)
        _btnAppGacha.Margin = New Padding(0)
        GroupBox1.Controls.Add(_btnAppGacha)
        _btnAppGacha.BringToFront()

        AddHandler _btnAppGacha.Click, AddressOf AppGacha_Click
    End Sub

    Private Sub BuildDownloadQueueBar()
        If _libraryRoot Is Nothing OrElse _downloadQueueBorder IsNot Nothing Then Return

        _downloadQueueBorder = New Panel With {
            .AccessibleName = "Download status",
            .AccessibleDescription = "Shows the current download and the number of queued downloads.",
            .BackColor = CompactUiTheme.Border,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(4, 6, 4, 4),
            .Padding = New Padding(1)
        }
        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(14, 8, 14, 7)
        }
        Dim accent As New Panel With {
            .BackColor = CompactUiTheme.Primary,
            .Dock = DockStyle.Left,
            .Width = 4
        }
        Dim statusGlyph As New Label With {
            .BackColor = Color.FromArgb(235, 239, 252),
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 12.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.Primary,
            .Location = New Point(16, 10),
            .Size = New Size(36, 36),
            .Text = ChrW(&H2193),
            .TextAlign = ContentAlignment.MiddleCenter
        }
        _downloadQueueTitle = New Label With {
            .AutoEllipsis = True,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Location = New Point(66, 7),
            .Size = New Size(520, 22),
            .Text = "Preparing download",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        _downloadQueueStatus = New Label With {
            .AutoEllipsis = True,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.7F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Location = New Point(66, 28),
            .Size = New Size(620, 20),
            .Text = "Starting...",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        _downloadQueueCount = New Label With {
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.7F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Size = New Size(130, 34),
            .Text = "Current download",
            .TextAlign = ContentAlignment.MiddleRight
        }

        If pbGameDL.Parent IsNot Nothing Then pbGameDL.Parent.Controls.Remove(pbGameDL)
        pbGameDL.Anchor = AnchorStyles.Left Or AnchorStyles.Right Or AnchorStyles.Bottom
        pbGameDL.Height = 5
        pbGameDL.Minimum = 0
        pbGameDL.Maximum = 100
        pbGameDL.MarqueeAnimationSpeed = 24
        pbGameDL.Style = ProgressBarStyle.Marquee
        pbGameDL.Visible = True

        surface.Controls.AddRange(New Control() {pbGameDL, _downloadQueueCount, _downloadQueueStatus, _downloadQueueTitle, statusGlyph, accent})
        AddHandler surface.Resize,
            Sub()
                _downloadQueueCount.Location = New Point(Math.Max(690, surface.ClientSize.Width - _downloadQueueCount.Width - 12), 11)
                Dim textRight = Math.Max(160, _downloadQueueCount.Left - 76)
                _downloadQueueTitle.Width = Math.Max(100, textRight)
                _downloadQueueStatus.Width = Math.Max(100, textRight)
                pbGameDL.SetBounds(66, surface.ClientSize.Height - 10, Math.Max(100, surface.ClientSize.Width - 82), 5)
            End Sub

        _downloadQueueBorder.Controls.Add(surface)
        _libraryRoot.Controls.Add(_downloadQueueBorder, 0, 1)
        _downloadQueueBorder.Visible = False
    End Sub

    Private Sub UpdateDownloadQueuePanel(title As String, status As String, percentage As Integer, queuedCount As Integer)
        If _downloadQueueBorder Is Nothing OrElse _libraryRoot Is Nothing Then Return

        _downloadQueueTitle.Text = title
        _downloadQueueStatus.Text = If(String.IsNullOrWhiteSpace(status), "Working...", status)
        _downloadQueueCount.Text = If(queuedCount > 0, $"{queuedCount} queued", "Current download")
        _downloadQueueTitle.AccessibleName = title
        _downloadQueueStatus.AccessibleName = $"Download status: {_downloadQueueStatus.Text}"
        _downloadQueueCount.AccessibleName = _downloadQueueCount.Text
        If percentage >= 0 Then
            pbGameDL.Style = ProgressBarStyle.Continuous
            pbGameDL.Value = Math.Max(pbGameDL.Minimum, Math.Min(pbGameDL.Maximum, percentage))
        Else
            pbGameDL.Style = ProgressBarStyle.Marquee
            pbGameDL.MarqueeAnimationSpeed = 24
        End If

        _libraryRoot.RowStyles(1).Height = 74.0F
        _downloadQueueBorder.Visible = True
        _downloadQueueBorder.BringToFront()
    End Sub

    Private Sub HideDownloadQueuePanel()
        If _downloadQueueBorder Is Nothing OrElse _libraryRoot Is Nothing Then Return
        _downloadQueueBorder.Visible = False
        _libraryRoot.RowStyles(1).Height = 0.0F
        pbGameDL.Style = ProgressBarStyle.Continuous
        pbGameDL.Value = 0
    End Sub

    Private Sub BuildGameActionBar()
        btnLaunchGame.Text = "Play / Download"
        btnLaunchGame.Size = New Size(200, 46)
        btnLaunchGame.Margin = New Padding(3)
        btnLaunchGame.FlatStyle = FlatStyle.Flat
        btnLaunchGame.UseVisualStyleBackColor = False
        CompactUiTheme.StylePrimaryButton(btnLaunchGame)

        _btnGameActions = CompactUiTheme.CreateCompactButton("Actions  ▾")
        _btnGameActions.Name = "btnGameActions"
        _btnGameActions.Size = New Size(200, 32)

        _actionRedownload = New ToolStripMenuItem("Redownload")
        _actionBackupSave = New ToolStripMenuItem("Back up save")
        _actionFavorite = New ToolStripMenuItem("Favorite")
        _actionOpenFolder = New ToolStripMenuItem("Open folder")
        _actionDelete = New ToolStripMenuItem("Delete")
        _actionDelete.ForeColor = CompactUiTheme.Danger

        _gameActionsMenu = New ContextMenuStrip With {.Font = FixedLayout.CreateFont("Segoe UI", 9.0F)}
        _gameActionsMenu.Items.AddRange(New ToolStripItem() {
            _actionRedownload,
            _actionBackupSave,
            New ToolStripSeparator(),
            _actionFavorite,
            _actionOpenFolder,
            New ToolStripSeparator(),
            _actionDelete
        })

        _gameActionBar = New FlowLayoutPanel With {
            .AutoScroll = False,
            .BackColor = Color.Transparent,
            .Dock = DockStyle.Left,
            .FlowDirection = FlowDirection.TopDown,
            .Padding = New Padding(8, 8, 8, 6),
            .Width = 224,
            .WrapContents = False
        }
        _gameActionBar.Controls.AddRange(New Control() {
            btnLaunchGame,
            _btnGameActions
        })
        GroupBox3.Controls.Add(_gameActionBar)
        _gameActionBar.BringToFront()

        AddHandler _btnGameActions.Click, AddressOf GameActions_Click
        AddHandler _actionRedownload.Click, AddressOf DownloadGame_Click
        AddHandler _actionBackupSave.Click, AddressOf BackupSaveToolStripMenuItem_Click
        AddHandler _actionFavorite.Click, AddressOf FavoriteGame_Click
        AddHandler _actionOpenFolder.Click, AddressOf OpenGameFolder_Click
        AddHandler _actionDelete.Click, AddressOf DeleteGame_Click
        ' ItemActivate is the ListView's semantic double-click/default action.
        ' It also keeps the behavior available to keyboard and accessibility users.
        AddHandler ListViewGames.ItemActivate, AddressOf ListViewGames_Activate
        AddHandler ListViewGames.KeyDown, AddressOf AppList_KeyDown
    End Sub

    Private Sub RepositionCompactLaunchOptions()
        Const optionsLeft As Integer = 232
        Const outerRightMargin As Integer = 10
        Const columnGap As Integer = 8

        ' Use the fixed pixel font's preferred widths. The old 120/194/322
        ' offsets could overlap even at 96 DPI after a font/theme change.
        For Each optionBox In New CheckBox() {chkbxLocalEmulator, chkbxShaderGlass,
            chkbxDialpadNumpad, chkbxDialpadRotated, chkbxEnableController, chkboxControllerVibration}
            optionBox.AutoSize = True
            optionBox.Size = optionBox.GetPreferredSize(Size.Empty)
        Next

        chkbxLocalEmulator.Location = New Point(optionsLeft, 29)
        chkbxShaderGlass.Location = New Point(chkbxLocalEmulator.Right + columnGap, 29)
        Label2.Location = New Point(chkbxShaderGlass.Right + columnGap, 25)
        Label2.Size = New Size(54, 23)
        Label2.Text = "Scaling"
        cbxShaderGlassScaling.Location = New Point(Label2.Right + columnGap, 26)
        cbxShaderGlassScaling.Width = Math.Max(64, Math.Min(85, GroupBox3.ClientSize.Width - cbxShaderGlassScaling.Left - outerRightMargin))

        chkbxDialpadNumpad.Location = New Point(optionsLeft, 61)
        chkbxDialpadRotated.Location = New Point(chkbxDialpadNumpad.Right + columnGap, 61)
        chkbxEnableController.Location = New Point(chkbxDialpadRotated.Right + columnGap, 61)
        chkboxControllerVibration.Location = New Point(chkbxEnableController.Right + columnGap, 61)

        Dim availableWidth = Math.Max(250, GroupBox3.ClientSize.Width - optionsLeft - outerRightMargin)
        Dim comboWidth = Math.Max(120, CInt(Math.Floor((availableWidth - columnGap) / 2.0)))
        cbxGameControllers.Location = New Point(optionsLeft, 91)
        cbxGameControllers.Width = comboWidth
        cbxControllerProfile.Location = New Point(optionsLeft + comboWidth + columnGap, 91)
        cbxControllerProfile.Width = Math.Max(120, GroupBox3.ClientSize.Width - cbxControllerProfile.Left - outerRightMargin)
    End Sub

    Private Sub PlayOptions_Resize(sender As Object, e As EventArgs)
        RepositionCompactLaunchOptions()
    End Sub

    Private Sub BuildCompactMachiCharaLayout()
        GroupBox2.Text = "Machi-Chara"
        GroupBox2.Dock = DockStyle.Fill
        _machiLibraryGrid.Controls.Add(GroupBox2, 0, 0)
        BuildCharacterListHost(GroupBox2, ListViewMachiChara, lblMachiCharaTotalCount, _txtMachiSearch, "Search Machi-Chara")

        chkboxMachiCharaLocalEmulator.Text = "Use Locale Emulator (official SDK only)"
        Dim launcherSelector = BuildMachiCharaLauncherSelector()
        Dim detailPanel = BuildCharacterDetailPanel(
            _lblMachiTitle,
            _lblMachiMetadata,
            _lblMachiStatus,
            btnMachiCharaLaunch,
            _btnMachiActions,
            chkboxMachiCharaLocalEmulator,
            "Machi-Chara details",
            launcherSelector)
        detailPanel.Margin = New Padding(6, 0, 0, 0)
        _machiLibraryGrid.Controls.Add(detailPanel, 1, 0)
        BuildMachiActionsMenu()

        AddHandler _txtMachiSearch.TextChanged, AddressOf MachiSearch_TextChanged
        AddHandler ListViewMachiChara.ItemActivate, AddressOf MachiList_Activate
    End Sub

    Private Function BuildMachiCharaLauncherSelector() As Control
        Dim launcherLabel As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "OPEN WITH",
            .TextAlign = ContentAlignment.BottomLeft
        }

        _cbxMachiCharaLauncher = New ComboBox With {
            .AccessibleName = "Open Machi-Chara with",
            .AccessibleDescription = "Choose which emulator or companion app opens installed Machi-Chara files.",
            .Dock = DockStyle.Fill,
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
            .IntegralHeight = False,
            .MaxDropDownItems = 4
        }
        _cbxMachiCharaLauncher.Items.AddRange(New Object() {
            "Official SDK emulator",
            "MachiChara Desktop companion"
        })
        AddHandler _cbxMachiCharaLauncher.SelectedIndexChanged, AddressOf MachiCharaLauncher_SelectedIndexChanged

        Dim selector As New TableLayoutPanel With {
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 2
        }
        selector.RowStyles.Add(New RowStyle(SizeType.Absolute, 22.0F))
        selector.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))
        selector.Controls.Add(launcherLabel, 0, 0)
        selector.Controls.Add(_cbxMachiCharaLauncher, 0, 1)
        Return selector
    End Function

    Private Sub ConfigureMachiCharaLauncherSelection()
        If _cbxMachiCharaLauncher Is Nothing Then Return

        If String.Equals(DefaultMachiCharaLauncher, MachiCharaDesktopLauncherKey, StringComparison.OrdinalIgnoreCase) Then
            _cbxMachiCharaLauncher.SelectedIndex = 1
        Else
            DefaultMachiCharaLauncher = MachiCharaOfficialLauncherKey
            _cbxMachiCharaLauncher.SelectedIndex = 0
        End If

        UpdateMachiCharaLauncherOptions()
    End Sub

    Private Sub MachiCharaLauncher_SelectedIndexChanged(sender As Object, e As EventArgs)
        DefaultMachiCharaLauncher = If(
            _cbxMachiCharaLauncher.SelectedIndex = 1,
            MachiCharaDesktopLauncherKey,
            MachiCharaOfficialLauncherKey)
        UpdateMachiCharaLauncherOptions()

        If Not CompletedBootSequence Then Return

        configManager.UpdateSetting("DefaultMachiCharaLauncher", DefaultMachiCharaLauncher)
        Logger.LogInfo($"Machi-Chara launcher changed to: {DefaultMachiCharaLauncher}")
    End Sub

    Private Sub UpdateMachiCharaLauncherOptions()
        Dim usingOfficialSdk = String.Equals(
            DefaultMachiCharaLauncher,
            MachiCharaOfficialLauncherKey,
            StringComparison.OrdinalIgnoreCase)

        chkboxMachiCharaLocalEmulator.Enabled = usingOfficialSdk
        chkboxMachiCharaLocalEmulator.AccessibleDescription = If(
            usingOfficialSdk,
            "Run the official SDK through Locale Emulator.",
            "Available only when Official SDK emulator is selected above.")
        If Not usingOfficialSdk Then
            chkboxMachiCharaLocalEmulator.Checked = False
        End If
    End Sub

    Private Sub BuildCompactCharaDenLayout()
        GroupBox10.Text = "Chara-Den"
        GroupBox10.Dock = DockStyle.Fill
        _charaLibraryGrid.Controls.Add(GroupBox10, 0, 0)
        BuildCharacterListHost(GroupBox10, ListViewCharaDen, lblCharadenTotalCount, _txtCharaSearch, "Search Chara-Den")

        Dim detailPanel = BuildCharacterDetailPanel(
            _lblCharaTitle,
            _lblCharaMetadata,
            _lblCharaStatus,
            btnCharaDenLaunch,
            _btnCharaActions,
            chkboxCharadenLocalEmulator,
            "Chara-Den details")
        detailPanel.Margin = New Padding(6, 0, 0, 0)
        _charaLibraryGrid.Controls.Add(detailPanel, 1, 0)
        BuildCharaActionsMenu()

        AddHandler _txtCharaSearch.TextChanged, AddressOf CharaSearch_TextChanged
        AddHandler ListViewCharaDen.ItemActivate, AddressOf CharaList_Activate
    End Sub

    Private Sub BuildCharacterListHost(
        host As GroupBox,
        list As ListView,
        countLabel As Label,
        ByRef searchBox As TextBox,
        placeholder As String)

        searchBox = New TextBox With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .Margin = New Padding(0),
            .PlaceholderText = placeholder
        }

        list.MultiSelect = False
        list.HideSelection = False
        Dim searchHost As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(4, 3, 4, 3)}
        searchHost.Controls.Add(searchBox)

        Dim layout As New TableLayoutPanel With {
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .RowCount = 3
        }
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 28))

        list.Dock = DockStyle.Fill
        countLabel.Dock = DockStyle.Fill
        countLabel.Height = 28
        host.Controls.Clear()
        layout.Controls.Add(searchHost, 0, 0)
        layout.Controls.Add(list, 0, 1)
        layout.Controls.Add(countLabel, 0, 2)
        host.Controls.Add(layout)
    End Sub

    Private Function BuildCharacterDetailPanel(
        ByRef titleLabel As Label,
        ByRef metadataLabel As Label,
        ByRef statusLabel As Label,
        launchButton As Button,
        ByRef actionsButton As Button,
        localeCheckbox As CheckBox,
        heading As String,
        Optional launcherSelector As Control = Nothing) As Control

        titleLabel = New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 16.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = heading,
            .TextAlign = ContentAlignment.BottomLeft
        }
        metadataLabel = New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .TextAlign = ContentAlignment.TopLeft
        }
        statusLabel = New Label With {.Anchor = AnchorStyles.Left, .Size = New Size(112, 28)}
        CompactUiTheme.SetStatusBadge(statusLabel, "No selection", False)

        launchButton.Text = "Play / Download"
        launchButton.Size = New Size(220, 46)
        launchButton.Margin = New Padding(0, 0, 0, 4)
        launchButton.FlatStyle = FlatStyle.Flat
        launchButton.UseVisualStyleBackColor = False
        CompactUiTheme.StylePrimaryButton(launchButton)

        actionsButton = CompactUiTheme.CreateCompactButton("Actions  ▾")
        actionsButton.Size = New Size(220, 32)
        actionsButton.Margin = New Padding(0)

        Dim actions As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.TopDown,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .WrapContents = False
        }
        actions.Controls.AddRange(New Control() {launchButton, actionsButton})

        localeCheckbox.AutoSize = True
        localeCheckbox.Anchor = AnchorStyles.Left

        Dim hasLauncherSelector = launcherSelector IsNot Nothing
        Dim layout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(24),
            .RowCount = If(hasLauncherSelector, 7, 6)
        }
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 48))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 60))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 90))
        If hasLauncherSelector Then
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 60))
        End If
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 40))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        layout.Controls.Add(titleLabel, 0, 0)
        layout.Controls.Add(metadataLabel, 0, 1)
        layout.Controls.Add(statusLabel, 0, 2)
        layout.Controls.Add(actions, 0, 3)
        If hasLauncherSelector Then
            layout.Controls.Add(launcherSelector, 0, 4)
            layout.Controls.Add(localeCheckbox, 0, 5)
        Else
            layout.Controls.Add(localeCheckbox, 0, 4)
        End If
        Return layout
    End Function

    Private Sub BuildMachiActionsMenu()
        _actionMachiRedownload = New ToolStripMenuItem("Redownload")
        _actionMachiDelete = New ToolStripMenuItem("Delete") With {.ForeColor = CompactUiTheme.Danger}
        _machiActionsMenu = New ContextMenuStrip With {.Font = FixedLayout.CreateFont("Segoe UI", 9.0F)}
        _machiActionsMenu.Items.AddRange(New ToolStripItem() {
            _actionMachiRedownload,
            New ToolStripSeparator(),
            _actionMachiDelete
        })

        AddHandler _btnMachiActions.Click, AddressOf MachiActions_Click
        AddHandler _actionMachiRedownload.Click, AddressOf MachiRedownload_Click
        AddHandler _actionMachiDelete.Click, AddressOf MachiDelete_Click
    End Sub

    Private Sub BuildCharaActionsMenu()
        _actionCharaRedownload = New ToolStripMenuItem("Redownload")
        _actionCharaDelete = New ToolStripMenuItem("Delete") With {.ForeColor = CompactUiTheme.Danger}
        _charaActionsMenu = New ContextMenuStrip With {.Font = FixedLayout.CreateFont("Segoe UI", 9.0F)}
        _charaActionsMenu.Items.AddRange(New ToolStripItem() {
            _actionCharaRedownload,
            New ToolStripSeparator(),
            _actionCharaDelete
        })

        AddHandler _btnCharaActions.Click, AddressOf CharaActions_Click
        AddHandler _actionCharaRedownload.Click, AddressOf CharaRedownload_Click
        AddHandler _actionCharaDelete.Click, AddressOf CharaDelete_Click
    End Sub

    Private Sub MainForm_ResponsiveResize(sender As Object, e As EventArgs)
        UpdateResponsiveShellLayout()
    End Sub

    Private Sub LibraryPage_Resize(sender As Object, e As EventArgs)
        RefreshCompactLibraryLayout()
    End Sub

    Private Sub GroupBox1_Resize(sender As Object, e As EventArgs)
        RefreshCompactLibraryLayout()
    End Sub

    Private Sub Variants_VisibleChanged(sender As Object, e As EventArgs)
        RefreshCompactLibraryLayout()
    End Sub

    Private Sub LibraryList_SizeChanged(sender As Object, e As EventArgs)
        ResizeLibraryColumns()
    End Sub

    Public Sub UpdateResponsiveShellLayout()
        If MaterialTabControl1 Is Nothing OrElse MaterialTabSelector1 Is Nothing Then Return
        Dim contentTop = MaterialTabSelector1.Bottom + 5
        MaterialTabControl1.SetBounds(0, contentTop, ClientSize.Width, Math.Max(0, ClientSize.Height - contentTop - 3))
        RefreshCompactLibraryLayout()
        ResizeActivityColumns()
    End Sub

    Public Sub RefreshCompactLibraryLayout()
        If Not _compactLibraryInitialized OrElse GroupBox1 Is Nothing Then Return

        Dim contentWidth = Math.Max(160, GroupBox1.ClientSize.Width - 4)
        cbxFilterType.Width = Math.Min(136, Math.Max(110, contentWidth \ 3))
        cbxFilterType.Left = GroupBox1.ClientSize.Width - cbxFilterType.Width - 4
        txtLVSearch.Left = 5
        If _btnAppGacha IsNot Nothing Then
            Const headerGap As Integer = 5
            Const minimumSearchWidth As Integer = 120
            Dim preferredButtonWidth = If(GroupBox1.ClientSize.Width >= 440, 106, 96)
            Dim availableButtonWidth = cbxFilterType.Left - txtLVSearch.Left - (headerGap * 2) - minimumSearchWidth
            Dim showGachaButton = availableButtonWidth >= 82
            _btnAppGacha.Visible = showGachaButton
            If showGachaButton Then
                _btnAppGacha.Width = Math.Min(preferredButtonWidth, availableButtonWidth)
                _btnAppGacha.SetBounds(
                    cbxFilterType.Left - _btnAppGacha.Width - headerGap,
                    txtLVSearch.Top - 1,
                    _btnAppGacha.Width,
                    txtLVSearch.Height + 2)
                txtLVSearch.Width = Math.Max(minimumSearchWidth, _btnAppGacha.Left - txtLVSearch.Left - headerGap)
            Else
                txtLVSearch.Width = Math.Max(minimumSearchWidth, cbxFilterType.Left - txtLVSearch.Left - headerGap)
            End If
        Else
            txtLVSearch.Width = Math.Max(120, cbxFilterType.Left - txtLVSearch.Left - 5)
        End If

        Dim footerTop = Panel1.Top
        If footerTop <= 0 Then footerTop = GroupBox1.ClientSize.Height - Panel1.Height - 2
        Dim listTop = 47
        If ListViewGamesVariants.Visible Then
            Dim variantHeight = Math.Min(116, Math.Max(80, GroupBox1.ClientSize.Height \ 5))
            ListViewGamesVariants.SetBounds(2, footerTop - variantHeight - 4, contentWidth, variantHeight)
            ListViewGames.SetBounds(2, listTop, contentWidth, Math.Max(80, ListViewGamesVariants.Top - listTop - 3))
        Else
            ListViewGames.SetBounds(2, listTop, contentWidth, Math.Max(80, footerTop - listTop - 3))
        End If

        ResizeLibraryColumns()
    End Sub

    Private Sub ResizeLibraryColumns()
        ResizeGameColumns()
        ResizeCharacterColumns(ListViewMachiChara)
        ResizeCharacterColumns(ListViewCharaDen)

        If ListViewGamesVariants IsNot Nothing AndAlso ListViewGamesVariants.Columns.Count > 0 Then
            ListViewGamesVariants.Columns(0).Width = Math.Max(120, ListViewGamesVariants.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4)
        End If
    End Sub

    Private Sub ResizeGameColumns()
        If ListViewGames Is Nothing OrElse ListViewGames.Columns.Count < 3 Then Return
        Dim available = Math.Max(300, ListViewGames.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4)
        Dim platformWidth = 76
        Dim statusWidth = Math.Min(128, Math.Max(104, available \ 4))
        ListViewGames.Columns(0).Width = Math.Max(140, available - statusWidth - platformWidth)
        ListViewGames.Columns(1).Width = statusWidth
        ListViewGames.Columns(2).Width = platformWidth
    End Sub

    Private Sub ResizeCharacterColumns(list As ListView)
        If list Is Nothing OrElse list.Columns.Count < 2 Then Return
        Dim available = Math.Max(240, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4)
        Dim statusWidth = 96
        list.Columns(0).Width = Math.Max(140, available - statusWidth)
        list.Columns(1).Width = statusWidth
    End Sub

    Public Function GetGameKey(game As Game) As String
        If game Is Nothing OrElse String.IsNullOrWhiteSpace(game.ZIPName) Then Return String.Empty
        Return $"{Path.GetFileNameWithoutExtension(game.ZIPName)}_{game.Emulator}"
    End Function

    Public Function IsGameInstalled(game As Game) As Boolean
        If game Is Nothing OrElse String.IsNullOrWhiteSpace(game.ZIPName) Then Return False
        Try
            Dim paths = pathResolver.Resolve(game, String.Empty, DownloadsFolder)
            Return Not String.IsNullOrWhiteSpace(paths.JAM) AndAlso
                   Not String.IsNullOrWhiteSpace(paths.JAR) AndAlso
                   File.Exists(paths.JAM) AndAlso
                   File.Exists(paths.JAR)
        Catch
            Return False
        End Try
    End Function

    Public Sub ApplyGameListItemStatus(
        item As ListViewItem,
        game As Game,
        isInstalled As Boolean,
        isFavorited As Boolean,
        isCustom As Boolean)

        While item.SubItems.Count < 3
            item.SubItems.Add(String.Empty)
        End While

        Dim downloadStatus = GetGameDownloadStatus(game)
        Dim states As New List(Of String)
        If downloadStatus Is Nothing Then
            If isInstalled Then states.Add("Installed")
            If isFavorited Then states.Add("Favorite")
            If isCustom Then states.Add("Custom")
            If states.Count = 0 Then states.Add("Available")
        ElseIf downloadStatus.State = LibraryDownloadState.Failed AndAlso isInstalled Then
            states.Add("Installed + Update failed")
        Else
            states.Add(DownloadStateText(downloadStatus))
        End If

        item.UseItemStyleForSubItems = False
        item.BackColor = Color.White
        item.ForeColor = CompactUiTheme.TextPrimary
        item.SubItems(0).BackColor = Color.White
        item.SubItems(1).Text = String.Join(" + ", states)
        If downloadStatus IsNot Nothing AndAlso downloadStatus.State = LibraryDownloadState.Failed Then
            item.SubItems(1).ForeColor = CompactUiTheme.Danger
        ElseIf downloadStatus IsNot Nothing Then
            item.SubItems(1).ForeColor = CompactUiTheme.Accent
        Else
            item.SubItems(1).ForeColor = If(isInstalled, CompactUiTheme.Success, CompactUiTheme.TextSecondary)
        End If
        item.SubItems(1).BackColor = Color.White
        item.SubItems(2).Text = If(game?.Emulator, String.Empty)
        item.SubItems(2).ForeColor = CompactUiTheme.TextSecondary
        item.SubItems(2).BackColor = Color.White
    End Sub

    Public Sub ApplyCharacterListItemStatus(item As ListViewItem, isInstalled As Boolean)
        While item.SubItems.Count < 2
            item.SubItems.Add(String.Empty)
        End While
        item.UseItemStyleForSubItems = False
        item.BackColor = Color.White
        item.ForeColor = CompactUiTheme.TextPrimary
        item.SubItems(0).BackColor = Color.White
        Dim downloadStatus As LibraryDownloadStatus = Nothing
        If TypeOf item.Tag Is MachiChara Then
            downloadStatus = GetMachiDownloadStatus(DirectCast(item.Tag, MachiChara))
        ElseIf TypeOf item.Tag Is CharaDen Then
            downloadStatus = GetCharaDownloadStatus(DirectCast(item.Tag, CharaDen))
        End If

        item.SubItems(1).Text = If(downloadStatus Is Nothing, If(isInstalled, "Installed", "Available"), DownloadStateText(downloadStatus))
        If downloadStatus IsNot Nothing AndAlso downloadStatus.State = LibraryDownloadState.Failed Then
            item.SubItems(1).ForeColor = CompactUiTheme.Danger
        ElseIf downloadStatus IsNot Nothing Then
            item.SubItems(1).ForeColor = CompactUiTheme.Accent
        Else
            item.SubItems(1).ForeColor = If(isInstalled, CompactUiTheme.Success, CompactUiTheme.TextSecondary)
        End If
        item.SubItems(1).BackColor = Color.White
    End Sub

    Public Sub ShowNoGameSelected()
        If panelDynamic Is Nothing Then Return
        CancelKeitaiWikiLookup(True)
        panelDynamic.Controls.Clear()
        panelDynamic.AutoScrollPosition = Point.Empty
        gbxGameInfo.Text = "App details"
        panelDynamic.Controls.Add(CreateEmptyStateLabel("Select an app to see details and available actions."))
        SetGameActionAvailability(False, False)
        SetActionGuidance(btnLaunchGame, "Select an app before choosing Play or Download.")
        SetActionGuidance(_btnGameActions, "Select an app to see its additional actions.")
    End Sub

    Public Sub ShowSelectedGameSummary(game As Game, installed As Boolean, offline As Boolean)
        If game Is Nothing Then
            ShowNoGameSelected()
            Return
        End If

        CancelKeitaiWikiLookup(True)
        panelDynamic.Controls.Clear()
        panelDynamic.AutoScrollPosition = Point.Empty
        gbxGameInfo.Text = $"App details — {game.ENTitle}"

        Dim title As New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 17.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = game.ENTitle,
            .TextAlign = ContentAlignment.BottomLeft
        }
        Dim duplicateSubtitle =
            Not String.IsNullOrWhiteSpace(game.JPTitle) AndAlso
            String.Equals(game.ENTitle?.Trim(), game.JPTitle.Trim(), StringComparison.OrdinalIgnoreCase)
        Dim subtitleText = If(String.IsNullOrWhiteSpace(game.JPTitle), "No Japanese title available", game.JPTitle)
        Dim subtitle As New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = subtitleText,
            .TextAlign = ContentAlignment.TopLeft,
            .Visible = Not duplicateSubtitle
        }
        Dim facts As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = $"Platform: {game.Emulator}{Environment.NewLine}Status: {If(installed, "Installed", "Available to download")}",
            .TextAlign = ContentAlignment.TopLeft
        }
        Dim guidance As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = If(offline AndAlso Not installed,
                       "This app is not installed. Connect to the internet to download it.",
                       "Select Download to install this app."),
            .TextAlign = ContentAlignment.TopLeft
        }

        Dim layout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = If(EnableKeitaiWiki, DockStyle.Top, DockStyle.Fill),
            .Height = If(EnableKeitaiWiki, SelectedGameSummaryHeightWithWiki, panelDynamic.ClientSize.Height),
            .Padding = New Padding(24),
            .RowCount = 5
        }
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 52))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, If(duplicateSubtitle, 0, 32)))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 54))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 44))
        layout.RowStyles.Add(New RowStyle(
            If(EnableKeitaiWiki, SizeType.Absolute, SizeType.Percent),
            If(EnableKeitaiWiki, CSng(KeitaiWikiCardHeight), 100.0F)))
        layout.Controls.Add(title, 0, 0)
        layout.Controls.Add(subtitle, 0, 1)
        layout.Controls.Add(facts, 0, 2)
        layout.Controls.Add(guidance, 0, 3)
        If EnableKeitaiWiki Then
            Dim wikiHost = CreateKeitaiWikiDetailsHost(DockStyle.Fill)
            layout.Controls.Add(wikiHost, 0, 4)
            BeginKeitaiWikiLookup(game, wikiHost)
        End If
        panelDynamic.Controls.Add(layout)
    End Sub

    Private Sub ShowInstalledGameDetails(game As Game)
        If game Is Nothing OrElse panelDynamic Is Nothing Then Return
        CancelKeitaiWikiLookup(True)

        panelDynamic.SuspendLayout()
        Try
            Global.KeitaiWorldLauncher.My.Managers.UtilManager.GenerateDynamicControlsFromLines(CurrentSelectedGameJAM, panelDynamic, game.ENTitle)
            Dim metadataControls = panelDynamic.Controls.Cast(Of Control)().ToArray()
            For Each metadataControl In metadataControls
                panelDynamic.Controls.Remove(metadataControl)
            Next
            panelDynamic.AutoScrollPosition = Point.Empty

            Dim root As New TableLayoutPanel With {
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .BackColor = CompactUiTheme.Surface,
                .ColumnCount = 1,
                .Dock = DockStyle.Top,
                .Margin = New Padding(0),
                .Name = "InstalledAppDetailsLayout",
                .RowCount = 4
            }
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 0.0F))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, If(EnableKeitaiWiki, InstalledKeitaiWikiCardHeight + 8, 220.0F)))

            Dim gameInformation = CreateGameInformationSection(game)
            If gameInformation IsNot Nothing Then root.Controls.Add(gameInformation, 0, 0)

            Dim header As New TableLayoutPanel With {
                .AccessibleName = "Advanced app metadata controls",
                .BackColor = CompactUiTheme.NeutralBackground,
                .ColumnCount = 2,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0, 0, 0, 1),
                .Padding = New Padding(12, 5, 8, 5),
                .RowCount = 1
            }
            header.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            header.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 112.0F))
            header.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            Dim headerLabel As New Label With {
                .AccessibleName = "Advanced JAM or JAD app metadata",
                .AutoEllipsis = True,
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 9.2F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Text = "Advanced JAM/JAD metadata",
                .TextAlign = ContentAlignment.MiddleLeft
            }
            Dim toggleButton = CompactUiTheme.CreateCompactButton("Show details")
            toggleButton.AccessibleName = "Show advanced JAM or JAD metadata"
            toggleButton.AccessibleDescription = "Shows the technical metadata stored in this app's JAM or JAD file."
            toggleButton.Dock = DockStyle.Fill
            toggleButton.Margin = New Padding(0)
            toggleButton.Enabled = metadataControls.Length > 0
            If Not toggleButton.Enabled Then toggleButton.Text = "Unavailable"
            header.Controls.Add(headerLabel, 0, 0)
            header.Controls.Add(toggleButton, 1, 0)

            Dim metadataHost As New Panel With {
                .AccessibleName = "JAM or JAD metadata",
                .BackColor = CompactUiTheme.Surface,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .Name = "InstalledAppMetadataHost",
                .Visible = False
            }
            For Each metadataControl In metadataControls
                metadataControl.Dock = DockStyle.Fill
                metadataHost.Controls.Add(metadataControl)
            Next

            Dim primaryDetails As New Panel With {
                .BackColor = CompactUiTheme.Surface,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .Padding = New Padding(0, 8, 0, 0)
            }

            Dim wikiHost As Panel = Nothing
            If EnableKeitaiWiki Then
                wikiHost = CreateKeitaiWikiDetailsHost(DockStyle.Top)
                wikiHost.Height = InstalledKeitaiWikiCardHeight
                primaryDetails.Controls.Add(wikiHost)
            Else
                primaryDetails.Controls.Add(CreateInstalledAppOverview(game))
            End If

            Dim metadataExpanded = False
            AddHandler toggleButton.Click,
                Sub()
                    metadataExpanded = Not metadataExpanded
                    root.SuspendLayout()
                    metadataHost.Visible = metadataExpanded
                    If metadataExpanded Then
                        root.RowStyles(2).Height = 260.0F
                        toggleButton.Text = "Hide details"
                        toggleButton.AccessibleName = "Hide advanced JAM or JAD metadata"
                    Else
                        root.RowStyles(2).Height = 0.0F
                        toggleButton.Text = "Show details"
                        toggleButton.AccessibleName = "Show advanced JAM or JAD metadata"
                    End If
                    root.ResumeLayout(True)
                End Sub

            root.Controls.Add(header, 0, 1)
            root.Controls.Add(metadataHost, 0, 2)
            root.Controls.Add(primaryDetails, 0, 3)
            panelDynamic.Controls.Add(root)

            If wikiHost IsNot Nothing Then BeginKeitaiWikiLookup(game, wikiHost)
        Finally
            panelDynamic.ResumeLayout(True)
        End Try
    End Sub

    Private Function CreateInstalledAppOverview(game As Game) As Control
        Dim overview As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(24, 20, 24, 20),
            .RowCount = 3
        }
        overview.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        overview.RowStyles.Add(New RowStyle(SizeType.Absolute, 42.0F))
        overview.RowStyles.Add(New RowStyle(SizeType.Absolute, 30.0F))
        overview.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        overview.Controls.Add(New Label With {
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 15.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = game.ENTitle,
            .TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0)
        overview.Controls.Add(New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 9.2F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.Success,
            .Text = "Installed",
            .TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1)
        overview.Controls.Add(New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.8F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "Technical JAM/JAD metadata is hidden by default. Choose Show details above if you need to inspect or edit it.",
            .TextAlign = ContentAlignment.TopLeft
        }, 0, 2)
        Return overview
    End Function

    Private Function CreateKeitaiWikiDetailsHost(dockStyle As DockStyle) As Panel
        Return New Panel With {
            .AccessibleName = "KeitaiWiki app information",
            .AccessibleDescription = "Additional information loaded from KeitaiWiki.",
            .BackColor = CompactUiTheme.Border,
            .Dock = dockStyle,
            .Margin = New Padding(0, 8, 0, 0),
            .Name = "KeitaiWikiDetailsHost",
            .Padding = New Padding(1)
        }
    End Function

    Private Async Sub BeginKeitaiWikiLookup(game As Game, host As Panel)
        If Not EnableKeitaiWiki OrElse game Is Nothing OrElse host Is Nothing Then Return

        CancelKeitaiWikiLookup()
        _keitaiWikiDetailsHost = host
        _keitaiWikiLookupSequence += 1
        Dim sequence = _keitaiWikiLookupSequence
        _keitaiWikiLookupCts = New CancellationTokenSource()
        Dim cancellationToken = _keitaiWikiLookupCts.Token
        ShowKeitaiWikiLoadingState(host)

        Try
            Dim result = Await keitaiWikiManager.LookupAsync(game.ENTitle, isOnline, cancellationToken)
            If Not IsCurrentKeitaiWikiLookup(game, host, sequence, cancellationToken) Then Return

            Select Case result.Kind
                Case KeitaiWikiLookupKind.Match
                    Await ShowKeitaiWikiMetadataAsync(game, host, result.Metadata, sequence, cancellationToken)
                Case KeitaiWikiLookupKind.NeedsConfirmation
                    ShowKeitaiWikiMatchChoice(game, host, result.Candidates, sequence, cancellationToken)
                Case Else
                    host.Visible = False
            End Select
        Catch ex As OperationCanceledException
            ' Selection changes intentionally cancel the previous lookup.
        Catch ex As Exception
            Logger.LogWarning($"Unable to display KeitaiWiki data for '{game.ENTitle}': {ex.Message}")
            If Not host.IsDisposed Then host.Visible = False
        End Try
    End Sub

    Private Sub ShowKeitaiWikiLoadingState(host As Panel)
        ClearAndDisposeKeitaiWikiControls(host)
        host.Visible = True
        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(14, 8, 14, 8)
        }
        surface.Controls.Add(New Label With {
            .AccessibleName = "Checking KeitaiWiki",
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.8F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "Checking KeitaiWiki...",
            .TextAlign = ContentAlignment.MiddleLeft
        })
        host.Controls.Add(surface)
    End Sub

    Private Async Function ShowKeitaiWikiMetadataAsync(
        game As Game,
        host As Panel,
        metadata As KeitaiWikiMetadata,
        sequence As Integer,
        cancellationToken As CancellationToken
    ) As Task

        If metadata Is Nothing OrElse host.IsDisposed Then Return
        host.SuspendLayout()
        ClearAndDisposeKeitaiWikiControls(host)
        host.Visible = True

        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12)
        }
        Dim layout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 2,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .RowCount = 3
        }
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 142.0F))
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 31.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 27.0F))

        Dim imageSurface As New Panel With {
            .AccessibleName = $"KeitaiWiki image for {metadata.CanonicalTitle}",
            .BackColor = CompactUiTheme.NeutralBackground,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0, 0, 12, 0)
        }
        Dim imagePlaceholder As New Label With {
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.2F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = "Loading image...",
            .TextAlign = ContentAlignment.MiddleCenter
        }
        imageSurface.Controls.Add(imagePlaceholder)

        Dim titleLink As New LinkLabel With {
            .AccessibleName = $"Open {metadata.CanonicalTitle} on KeitaiWiki",
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 11.0F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .LinkBehavior = LinkBehavior.HoverUnderline,
            .LinkColor = CompactUiTheme.Primary,
            .Text = metadata.CanonicalTitle,
            .TextAlign = ContentAlignment.MiddleLeft,
            .VisitedLinkColor = CompactUiTheme.PrimaryHover
        }
        titleLink.Links.Clear()
        titleLink.Links.Add(0, titleLink.Text.Length, metadata.PageUrl)
        AddHandler titleLink.LinkClicked, AddressOf KeitaiWikiTitle_LinkClicked

        Dim extractLabel As New Label With {
            .AccessibleName = "KeitaiWiki introduction",
            .AccessibleDescription = metadata.Extract,
            .AutoEllipsis = True,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.9F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Padding = New Padding(0, 4, 4, 0),
            .Text = TruncateKeitaiWikiExtract(metadata.Extract),
            .TextAlign = ContentAlignment.TopLeft
        }
        Dim updatedText = If(
            metadata.RevisionTimestamp.HasValue,
            metadata.RevisionTimestamp.Value.LocalDateTime.ToString("MMM d, yyyy"),
            "date unavailable")
        Dim footerLabel As New Label With {
            .AccessibleName = "KeitaiWiki source details",
            .AccessibleDescription = $"KeitaiWiki page {metadata.PageId}, revision {metadata.RevisionId}, updated {updatedText}.",
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 8.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Text = $"KeitaiWiki · Page {metadata.PageId} · Updated {updatedText}",
            .TextAlign = ContentAlignment.BottomLeft
        }

        layout.Controls.Add(imageSurface, 0, 0)
        layout.SetRowSpan(imageSurface, 3)
        layout.Controls.Add(titleLink, 1, 0)
        layout.Controls.Add(extractLabel, 1, 1)
        layout.Controls.Add(footerLabel, 1, 2)
        surface.Controls.Add(layout)
        host.Controls.Add(surface)
        host.ResumeLayout(True)

        If String.IsNullOrWhiteSpace(metadata.ThumbnailUrl) Then
            imagePlaceholder.Text = "No image available"
            Return
        End If

        Try
            Dim wikiImage = Await keitaiWikiManager.LoadThumbnailAsync(metadata, cancellationToken)
            If wikiImage Is Nothing Then
                imagePlaceholder.Text = "No image available"
                Return
            End If
            If Not IsCurrentKeitaiWikiLookup(game, host, sequence, cancellationToken) Then
                wikiImage.Dispose()
                Return
            End If

            Dim picture As New PictureBox With {
                .AccessibleName = $"Thumbnail for {metadata.CanonicalTitle}",
                .Dock = DockStyle.Fill,
                .Image = wikiImage,
                .SizeMode = PictureBoxSizeMode.Zoom
            }
            AddHandler picture.Disposed, Sub() wikiImage.Dispose()
            ClearAndDisposeKeitaiWikiControls(imageSurface)
            imageSurface.Controls.Add(picture)
        Catch ex As OperationCanceledException
            Throw
        Catch ex As Exception
            Logger.LogWarning($"KeitaiWiki thumbnail failed for page {metadata.PageId}: {ex.Message}")
            If Not imagePlaceholder.IsDisposed Then imagePlaceholder.Text = "Image unavailable"
        End Try
    End Function

    Private Sub ShowKeitaiWikiMatchChoice(
        game As Game,
        host As Panel,
        candidates As List(Of KeitaiWikiMetadata),
        sequence As Integer,
        cancellationToken As CancellationToken)

        If candidates Is Nothing OrElse candidates.Count = 0 Then
            host.Visible = False
            Return
        End If

        ClearAndDisposeKeitaiWikiControls(host)
        host.Visible = True
        Dim surface As New Panel With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Padding = New Padding(14, 9, 14, 9)
        }
        Dim layout As New TableLayoutPanel With {
            .BackColor = CompactUiTheme.Surface,
            .ColumnCount = 1,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(0),
            .RowCount = 3
        }
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 28.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 38.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        Dim prompt As New Label With {
            .AccessibleName = "Confirm KeitaiWiki match",
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            .ForeColor = CompactUiTheme.TextPrimary,
            .Text = "Is this the right KeitaiWiki page?",
            .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim choices As New ComboBox With {
            .AccessibleName = "Possible KeitaiWiki pages",
            .BackColor = Color.FromArgb(246, 247, 250),
            .Dock = DockStyle.Fill,
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .FlatStyle = FlatStyle.Flat,
            .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
            .Margin = New Padding(0, 4, 0, 4)
        }
        choices.Items.AddRange(candidates.Cast(Of Object)().ToArray())
        choices.SelectedIndex = 0

        Dim actions As New FlowLayoutPanel With {
            .AutoSize = False,
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.LeftToRight,
            .Margin = New Padding(0, 3, 0, 0),
            .WrapContents = False
        }
        Dim useButton = CompactUiTheme.CreateCompactButton("Use this page", True)
        useButton.AccessibleDescription = "Use the selected KeitaiWiki page for this app and remember the choice."
        useButton.Size = New Size(132, 32)
        Dim rejectButton = CompactUiTheme.CreateCompactButton("No match")
        rejectButton.AccessibleDescription = "Do not use any of these pages for this app."
        rejectButton.Size = New Size(106, 32)
        actions.Controls.AddRange(New Control() {useButton, rejectButton})

        AddHandler useButton.Click,
            Async Sub()
                If Not IsCurrentKeitaiWikiLookup(game, host, sequence, cancellationToken) Then Return
                Dim selectedMetadata = TryCast(choices.SelectedItem, KeitaiWikiMetadata)
                If selectedMetadata Is Nothing Then Return
                keitaiWikiManager.AcceptMatch(game.ENTitle, selectedMetadata)
                Await ShowKeitaiWikiMetadataAsync(game, host, selectedMetadata, sequence, cancellationToken)
            End Sub
        AddHandler rejectButton.Click,
            Sub()
                If Not IsCurrentKeitaiWikiLookup(game, host, sequence, cancellationToken) Then Return
                keitaiWikiManager.RejectMatch(game.ENTitle)
                host.Visible = False
            End Sub

        layout.Controls.Add(prompt, 0, 0)
        layout.Controls.Add(choices, 0, 1)
        layout.Controls.Add(actions, 0, 2)
        surface.Controls.Add(layout)
        host.Controls.Add(surface)
    End Sub

    Private Sub KeitaiWikiTitle_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)
        Dim url = TryCast(e.Link.LinkData, String)
        If String.IsNullOrWhiteSpace(url) Then Return
        Try
            System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo(url) With {.UseShellExecute = True})
            DirectCast(sender, LinkLabel).LinkVisited = True
        Catch ex As Exception
            NotificationManager.ShowFailure(Me, "Could not open KeitaiWiki", ex.Message)
        End Try
    End Sub

    Private Function IsCurrentKeitaiWikiLookup(
        game As Game,
        host As Panel,
        sequence As Integer,
        cancellationToken As CancellationToken
    ) As Boolean

        If cancellationToken.IsCancellationRequested OrElse sequence <> _keitaiWikiLookupSequence Then Return False
        If host Is Nothing OrElse host.IsDisposed OrElse Not Object.ReferenceEquals(host, _keitaiWikiDetailsHost) Then Return False
        If ListViewGames.SelectedItems.Count <> 1 Then Return False
        Return Object.ReferenceEquals(ListViewGames.SelectedItems(0).Tag, game)
    End Function

    Private Sub CancelKeitaiWikiLookup(Optional removeHost As Boolean = False)
        _keitaiWikiLookupSequence += 1
        If _keitaiWikiLookupCts IsNot Nothing Then
            _keitaiWikiLookupCts.Cancel()
            _keitaiWikiLookupCts.Dispose()
            _keitaiWikiLookupCts = Nothing
        End If

        If removeHost AndAlso _keitaiWikiDetailsHost IsNot Nothing AndAlso Not _keitaiWikiDetailsHost.IsDisposed Then
            Dim parent = _keitaiWikiDetailsHost.Parent
            If parent IsNot Nothing Then parent.Controls.Remove(_keitaiWikiDetailsHost)
            _keitaiWikiDetailsHost.Dispose()
        End If
        _keitaiWikiDetailsHost = Nothing
    End Sub

    Private Shared Sub ClearAndDisposeKeitaiWikiControls(parent As Control)
        If parent Is Nothing OrElse parent.IsDisposed Then Return
        Dim children = parent.Controls.Cast(Of Control)().ToArray()
        parent.Controls.Clear()
        For Each child In children
            child.Dispose()
        Next
    End Sub

    Private Shared Function TruncateKeitaiWikiExtract(extract As String) As String
        If String.IsNullOrWhiteSpace(extract) Then Return "KeitaiWiki does not currently provide an introduction for this page."
        Dim normalized = extract.Replace(vbCr, " ").Replace(vbLf, " ").Trim()
        While normalized.Contains("  ")
            normalized = normalized.Replace("  ", " ")
        End While
        If normalized.Length <= 620 Then Return normalized
        Return normalized.Substring(0, 617).TrimEnd() & "..."
    End Function

    Private Function CreateEmptyStateLabel(text As String) As Label
        Return New Label With {
            .BackColor = CompactUiTheme.Surface,
            .Dock = DockStyle.Fill,
            .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
            .ForeColor = CompactUiTheme.TextSecondary,
            .Padding = New Padding(24),
            .Text = text,
            .TextAlign = ContentAlignment.MiddleCenter
        }
    End Function

    Public Sub UpdateGameSelectionState(game As Game)
        If ListViewGames.SelectedItems.Count > 1 Then
            ShowMultipleGamesSelected()
            Return
        End If
        If ListViewGames.SelectedItems.Count = 0 Then
            ShowNoGameSelected()
            Return
        End If
        If game Is Nothing Then
            ShowNoGameSelected()
            Return
        End If
        If Not IsCurrentlySelectedGame(game) Then Return

        Dim installed = IsGameInstalled(game)
        Dim gameKey = GetGameKey(game)
        Dim favorited = Not String.IsNullOrWhiteSpace(gameKey) AndAlso favoritesManager.IsGameFavorited(gameKey)
        Dim canDownload = isOnline AndAlso Not String.IsNullOrWhiteSpace(game.ZIPName)
        Dim downloadStatus = GetGameDownloadStatus(game)

        If downloadStatus IsNot Nothing AndAlso downloadStatus.State <> LibraryDownloadState.Failed Then
            btnLaunchGame.Text = DownloadStateText(downloadStatus)
            btnLaunchGame.Enabled = False
            If _btnGameActions IsNot Nothing Then _btnGameActions.Enabled = True
            _actionRedownload.Visible = installed
            _actionRedownload.Enabled = False
            _actionBackupSave.Enabled = False
            _actionFavorite.Text = If(favorited, "Unfavorite", "Favorite")
            _actionFavorite.Enabled = True
            _actionOpenFolder.Enabled = False
            _actionDelete.Enabled = False
            cmsGameLV_Launch.Enabled = False
            cmsGameLV_Download.Enabled = False
            cmsGameLV_Delete.Enabled = False
            BackupSaveToolStripMenuItem.Enabled = False
            OpenGameFolderToolStripMenuItem.Enabled = False
            SetActionGuidance(btnLaunchGame, $"{game.ENTitle} is still downloading or installing. Wait for it to finish before opening it.")
            SetActionGuidance(_btnGameActions, "Open additional actions. Actions that need installed files remain unavailable until the download finishes.")
            Return
        End If

        SetGameActionAvailability(True, installed, canDownload)
        btnLaunchGame.Text = If(installed, "Play", "Download")
        _actionRedownload.Visible = installed
        _actionRedownload.Enabled = canDownload
        _actionBackupSave.Enabled = installed
        _actionFavorite.Text = If(favorited, "Unfavorite", "Favorite")
        _actionFavorite.Enabled = True
        _actionOpenFolder.Enabled = installed
        _actionDelete.Enabled = CanDeleteGame(game) AndAlso Not _appDeletionInProgress
        cmsGameLV_Launch.Enabled = installed
        cmsGameLV_Download.Enabled = canDownload
        cmsGameLV_Download.Text = If(installed, "Redownload", "Download")
        cmsGameLV_Delete.Enabled = _actionDelete.Enabled
        OpenGameFolderToolStripMenuItem.Enabled = installed
        If installed Then
            SetActionGuidance(btnLaunchGame, $"Play {game.ENTitle}.")
            SetActionGuidance(_btnGameActions, "Open additional actions for the selected app.")
        ElseIf canDownload Then
            SetActionGuidance(btnLaunchGame, $"Download and install {game.ENTitle}.")
            SetActionGuidance(_btnGameActions, "Open additional actions. Install the app to enable file and save-data actions.")
        Else
            SetActionGuidance(btnLaunchGame, $"{game.ENTitle} is not installed. Connect to the internet to download it.")
            SetActionGuidance(_btnGameActions, "Open additional actions. Install the app to enable file and save-data actions.")
        End If
    End Sub

    Private Sub SetGameActionAvailability(hasSelection As Boolean, installed As Boolean, Optional canDownload As Boolean = False)
        btnLaunchGame.Enabled = hasSelection AndAlso (installed OrElse canDownload)
        If Not hasSelection Then btnLaunchGame.Text = "Play / Download"
        If _btnGameActions IsNot Nothing Then _btnGameActions.Enabled = hasSelection
        If _actionRedownload IsNot Nothing Then _actionRedownload.Enabled = hasSelection AndAlso installed AndAlso canDownload
        If _actionBackupSave IsNot Nothing Then _actionBackupSave.Enabled = hasSelection AndAlso installed
        If _actionFavorite IsNot Nothing Then _actionFavorite.Enabled = hasSelection
        If _actionOpenFolder IsNot Nothing Then _actionOpenFolder.Enabled = hasSelection AndAlso installed
        If _actionDelete IsNot Nothing Then _actionDelete.Enabled = hasSelection AndAlso installed
        If _actionDelete IsNot Nothing Then _actionDelete.Text = "Delete"
        cmsGameLV_Launch.Enabled = hasSelection AndAlso installed
        cmsGameLV_Download.Enabled = hasSelection AndAlso canDownload
        cmsGameLV_Delete.Enabled = hasSelection AndAlso installed
        cmsGameLV_Delete.Text = "Delete"
        cmsGameLV_Favorite.Enabled = hasSelection
        BackupSaveToolStripMenuItem.Enabled = hasSelection AndAlso installed
        OpenGameFolderToolStripMenuItem.Enabled = hasSelection AndAlso installed
        cmsBombermanPuzzle.Visible = False
    End Sub

    Private Sub GameActions_Click(sender As Object, e As EventArgs)
        If _btnGameActions Is Nothing OrElse _gameActionsMenu Is Nothing OrElse Not _btnGameActions.Enabled Then Return
        _gameActionsMenu.Show(_btnGameActions, New Point(0, _btnGameActions.Height))
    End Sub

    Private Async Sub DownloadGame_Click(sender As Object, e As EventArgs)
        Await DownloadGames(True, True)
        If ListViewGames.SelectedItems.Count > 0 Then
            UpdateGameSelectionState(TryCast(ListViewGames.SelectedItems(0).Tag, Game))
            RefreshGameHighlighting()
        End If
    End Sub

    Private Sub FavoriteGame_Click(sender As Object, e As EventArgs)
        cmsGameLV_Favorite.PerformClick()
        If ListViewGames.SelectedItems.Count > 0 Then
            UpdateGameSelectionState(TryCast(ListViewGames.SelectedItems(0).Tag, Game))
        End If
    End Sub

    Private Sub OpenGameFolder_Click(sender As Object, e As EventArgs)
        OpenGameFolderToolStripMenuItem.PerformClick()
    End Sub

    Private Async Sub DeleteGame_Click(sender As Object, e As EventArgs)
        Await DeleteGamesAsync()
        If ListViewGames.SelectedItems.Count > 0 Then
            UpdateGameSelectionState(TryCast(ListViewGames.SelectedItems(0).Tag, Game))
        Else
            ShowNoGameSelected()
        End If
    End Sub

    Private Async Sub ListViewGames_Activate(sender As Object, e As EventArgs)
        If ListViewGames.SelectedItems.Count <> 1 Then Return
        Dim game = TryCast(ListViewGames.SelectedItems(0).Tag, Game)
        If game Is Nothing Then Return

        If IsGameDownloadBusy(game) Then
            NotificationManager.ShowInformation(Me, "Download in progress", $"'{game.ENTitle}' must finish installing before it can be opened.")
            Return
        End If

        If IsGameInstalled(game) Then
            btnLaunchGame.PerformClick()
        Else
            Await DownloadGames(True, True)
            If ListViewGames.SelectedItems.Count > 0 Then
                UpdateGameSelectionState(TryCast(ListViewGames.SelectedItems(0).Tag, Game))
                RefreshGameHighlighting()
            End If
        End If
    End Sub

    Private Async Sub AppGacha_Click(sender As Object, e As EventArgs)
        Dim candidates As New List(Of ListViewItem)()
        Dim currentItem As ListViewItem = If(
            ListViewGames.SelectedItems.Count > 0,
            ListViewGames.SelectedItems(0),
            Nothing)

        For Each item As ListViewItem In ListViewGames.Items
            Dim game = TryCast(item.Tag, Game)
            If game IsNot Nothing AndAlso Not IsGameDownloadBusy(game) Then
                candidates.Add(item)
            End If
        Next

        If candidates.Count = 0 Then
            NotificationManager.ShowInformation(
                Me,
                "No apps in this gacha pool",
                "Try clearing the current search or filter. Apps already downloading are skipped.")
            Return
        End If

        ' Avoid immediately choosing the same app when another visible result exists.
        If candidates.Count > 1 AndAlso currentItem IsNot Nothing Then
            candidates.Remove(currentItem)
        End If

        Dim selectedItem = candidates(Random.Shared.Next(candidates.Count))
        Dim selectedGame = TryCast(selectedItem.Tag, Game)
        If selectedGame Is Nothing Then Return

        Dim installed = IsGameInstalled(selectedGame)
        Dim result = UIDialogManager.ShowGachaReveal(
            Me,
            selectedGame.ENTitle,
            selectedGame.Emulator,
            installed,
            isOnline)

        ' Keep the result hidden in the Library until the capsule has opened.
        ' Once the reveal closes, leave that app selected even when it is skipped
        ' or cannot be downloaded while offline.
        ListViewGames.BeginUpdate()
        Try
            While ListViewGames.SelectedItems.Count > 0
                ListViewGames.SelectedItems(0).Selected = False
            End While
            selectedItem.Selected = True
            selectedItem.Focused = True
            selectedItem.EnsureVisible()
        Finally
            ListViewGames.EndUpdate()
        End Try
        ListViewGames.Focus()

        selectionTimer.Stop()
        If Not Await PrepareSelectedGameAsync(selectedGame) Then Return

        If result <> DialogResult.Yes Then Return

        If installed Then
            btnLaunchGame.PerformClick()
        Else
            ' The gacha result's Download button is the explicit confirmation,
            ' so queue the app without presenting a second confirmation dialog.
            Await DownloadGames(True, True, True)
            If ListViewGames.SelectedItems.Count > 0 Then
                UpdateGameSelectionState(TryCast(ListViewGames.SelectedItems(0).Tag, Game))
                RefreshGameHighlighting()
            End If
        End If
    End Sub

    Public Sub ShowNoMachiCharaSelected()
        If _lblMachiTitle Is Nothing Then Return
        _lblMachiTitle.Text = "Machi-Chara details"
        _lblMachiMetadata.Text = "Select an item to see its file and availability."
        CompactUiTheme.SetStatusBadge(_lblMachiStatus, "No selection", False)
        btnMachiCharaLaunch.Text = "Play / Download"
        btnMachiCharaLaunch.Enabled = False
        _btnMachiActions.Enabled = False
        _actionMachiRedownload.Enabled = False
        _actionMachiDelete.Enabled = False
        SetStatusGuidance(_lblMachiStatus, "Select a Machi-Chara to enable its actions.")
        SetActionGuidance(btnMachiCharaLaunch, "Select a Machi-Chara before choosing Play or Download.")
        SetActionGuidance(_btnMachiActions, "Select a Machi-Chara to see its additional actions.")
    End Sub

    Public Sub UpdateMachiCharaSelectionState(item As MachiChara)
        If item Is Nothing Then
            ShowNoMachiCharaSelected()
            Return
        End If
        Dim installed = File.Exists(Path.Combine(DownloadsFolder, item.CFDName))
        Dim downloadStatus = GetMachiDownloadStatus(item)
        _lblMachiTitle.Text = item.ENTitle
        _lblMachiMetadata.Text = BuildCharacterMetadata(item.JPTitle, item.CFDName)
        If downloadStatus IsNot Nothing AndAlso downloadStatus.State <> LibraryDownloadState.Failed Then
            CompactUiTheme.SetStatusBadge(_lblMachiStatus, DownloadStateText(downloadStatus), False)
            _lblMachiStatus.ForeColor = CompactUiTheme.Accent
            btnMachiCharaLaunch.Text = DownloadStateText(downloadStatus)
            btnMachiCharaLaunch.Enabled = False
            _btnMachiActions.Enabled = False
            _actionMachiRedownload.Enabled = False
            _actionMachiDelete.Enabled = False
            DownloadCMS_MachiChara.Enabled = False
            DeleteCMS_MachiChara.Enabled = False
            SetStatusGuidance(_lblMachiStatus, "Wait for this download and installation to finish before opening the item or using file actions.")
            SetActionGuidance(btnMachiCharaLaunch, $"{item.ENTitle} is still downloading or installing. Wait for it to finish before opening it.")
            SetActionGuidance(_btnMachiActions, "Additional file actions become available after installation finishes.")
            Return
        End If

        Dim downloadFailed = downloadStatus IsNot Nothing
        CompactUiTheme.SetStatusBadge(
            _lblMachiStatus,
            If(downloadFailed, "Download failed", If(installed, "Installed", If(isOnline, "Available", "Offline"))),
            installed AndAlso Not downloadFailed)
        If downloadFailed Then _lblMachiStatus.ForeColor = CompactUiTheme.Danger

        btnMachiCharaLaunch.Text = If(installed, "Play", If(downloadFailed, "Try again", "Download"))
        btnMachiCharaLaunch.Enabled = installed OrElse isOnline
        _btnMachiActions.Enabled = installed
        _actionMachiRedownload.Enabled = installed AndAlso isOnline
        _actionMachiDelete.Enabled = installed
        DownloadCMS_MachiChara.Text = If(installed, "Redownload", If(downloadFailed, "Try again", "Download"))
        DownloadCMS_MachiChara.Enabled = isOnline
        DeleteCMS_MachiChara.Enabled = installed
        If installed Then
            SetStatusGuidance(_lblMachiStatus, "Installed and ready to play. Additional actions are available.")
            SetActionGuidance(btnMachiCharaLaunch, $"Play {item.ENTitle}.")
            SetActionGuidance(_btnMachiActions, "Open additional actions for the selected Machi-Chara.")
        ElseIf isOnline Then
            SetStatusGuidance(_lblMachiStatus, "Download this Machi-Chara to enable Play and additional file actions.")
            SetActionGuidance(btnMachiCharaLaunch, $"Download and install {item.ENTitle}.")
            SetActionGuidance(_btnMachiActions, "Install this Machi-Chara to enable additional actions.")
        Else
            SetStatusGuidance(_lblMachiStatus, "Connect to the internet to download this Machi-Chara. Installed items remain playable offline.")
            SetActionGuidance(btnMachiCharaLaunch, $"{item.ENTitle} is not installed. Connect to the internet to download it.")
            SetActionGuidance(_btnMachiActions, "Install this Machi-Chara to enable additional actions.")
        End If
    End Sub

    Public Sub ShowNoCharaDenSelected()
        If _lblCharaTitle Is Nothing Then Return
        _lblCharaTitle.Text = "Chara-Den details"
        _lblCharaMetadata.Text = "Select an item to see its file and availability."
        CompactUiTheme.SetStatusBadge(_lblCharaStatus, "No selection", False)
        btnCharaDenLaunch.Text = "Play / Download"
        btnCharaDenLaunch.Enabled = False
        _btnCharaActions.Enabled = False
        _actionCharaRedownload.Enabled = False
        _actionCharaDelete.Enabled = False
        SetStatusGuidance(_lblCharaStatus, "Select a Chara-Den to enable its actions.")
        SetActionGuidance(btnCharaDenLaunch, "Select a Chara-Den before choosing Play or Download.")
        SetActionGuidance(_btnCharaActions, "Select a Chara-Den to see its additional actions.")
    End Sub

    Public Sub UpdateCharaDenSelectionState(item As CharaDen)
        If item Is Nothing Then
            ShowNoCharaDenSelected()
            Return
        End If
        Dim installed = File.Exists(Path.Combine(DownloadsFolder, item.AFDName))
        Dim downloadStatus = GetCharaDownloadStatus(item)
        _lblCharaTitle.Text = item.ENTitle
        _lblCharaMetadata.Text = BuildCharacterMetadata(item.JPTitle, item.AFDName)
        If downloadStatus IsNot Nothing AndAlso downloadStatus.State <> LibraryDownloadState.Failed Then
            CompactUiTheme.SetStatusBadge(_lblCharaStatus, DownloadStateText(downloadStatus), False)
            _lblCharaStatus.ForeColor = CompactUiTheme.Accent
            btnCharaDenLaunch.Text = DownloadStateText(downloadStatus)
            btnCharaDenLaunch.Enabled = False
            _btnCharaActions.Enabled = False
            _actionCharaRedownload.Enabled = False
            _actionCharaDelete.Enabled = False
            DownloadCMS_CharaDen.Enabled = False
            DeleteCMS_CharaDen.Enabled = False
            SetStatusGuidance(_lblCharaStatus, "Wait for this download and installation to finish before opening the item or using file actions.")
            SetActionGuidance(btnCharaDenLaunch, $"{item.ENTitle} is still downloading or installing. Wait for it to finish before opening it.")
            SetActionGuidance(_btnCharaActions, "Additional file actions become available after installation finishes.")
            Return
        End If

        Dim downloadFailed = downloadStatus IsNot Nothing
        CompactUiTheme.SetStatusBadge(
            _lblCharaStatus,
            If(downloadFailed, "Download failed", If(installed, "Installed", If(isOnline, "Available", "Offline"))),
            installed AndAlso Not downloadFailed)
        If downloadFailed Then _lblCharaStatus.ForeColor = CompactUiTheme.Danger

        btnCharaDenLaunch.Text = If(installed, "Play", If(downloadFailed, "Try again", "Download"))
        btnCharaDenLaunch.Enabled = installed OrElse isOnline
        _btnCharaActions.Enabled = installed
        _actionCharaRedownload.Enabled = installed AndAlso isOnline
        _actionCharaDelete.Enabled = installed
        DownloadCMS_CharaDen.Text = If(installed, "Redownload", If(downloadFailed, "Try again", "Download"))
        DownloadCMS_CharaDen.Enabled = isOnline
        DeleteCMS_CharaDen.Enabled = installed
        If installed Then
            SetStatusGuidance(_lblCharaStatus, "Installed and ready to play. Additional actions are available.")
            SetActionGuidance(btnCharaDenLaunch, $"Play {item.ENTitle}.")
            SetActionGuidance(_btnCharaActions, "Open additional actions for the selected Chara-Den.")
        ElseIf isOnline Then
            SetStatusGuidance(_lblCharaStatus, "Download this Chara-Den to enable Play and additional file actions.")
            SetActionGuidance(btnCharaDenLaunch, $"Download and install {item.ENTitle}.")
            SetActionGuidance(_btnCharaActions, "Install this Chara-Den to enable additional actions.")
        Else
            SetStatusGuidance(_lblCharaStatus, "Connect to the internet to download this Chara-Den. Installed items remain playable offline.")
            SetActionGuidance(btnCharaDenLaunch, $"{item.ENTitle} is not installed. Connect to the internet to download it.")
            SetActionGuidance(_btnCharaActions, "Install this Chara-Den to enable additional actions.")
        End If
    End Sub

    Private Function BuildCharacterMetadata(japaneseTitle As String, fileName As String) As String
        Dim title = If(String.IsNullOrWhiteSpace(japaneseTitle), "No Japanese title available", japaneseTitle)
        Return $"{title}{Environment.NewLine}File: {fileName}"
    End Function

    Private Sub MachiActions_Click(sender As Object, e As EventArgs)
        If Not _btnMachiActions.Enabled Then Return
        _machiActionsMenu.Show(_btnMachiActions, New Point(0, _btnMachiActions.Height))
    End Sub

    Private Sub MachiRedownload_Click(sender As Object, e As EventArgs)
        If ListViewMachiChara.SelectedItems.Count = 0 Then Return
        DownloadMachiChara(TryCast(ListViewMachiChara.SelectedItems(0).Tag, MachiChara), True)
    End Sub

    Private Async Sub MachiDelete_Click(sender As Object, e As EventArgs)
        Await DeleteMachiCharaAsync()
        If ListViewMachiChara.SelectedItems.Count > 0 Then
            UpdateMachiCharaSelectionState(TryCast(ListViewMachiChara.SelectedItems(0).Tag, MachiChara))
        End If
    End Sub

    Private Sub CharaActions_Click(sender As Object, e As EventArgs)
        If Not _btnCharaActions.Enabled Then Return
        _charaActionsMenu.Show(_btnCharaActions, New Point(0, _btnCharaActions.Height))
    End Sub

    Private Sub CharaRedownload_Click(sender As Object, e As EventArgs)
        If ListViewCharaDen.SelectedItems.Count = 0 Then Return
        DownloadCharaDen(TryCast(ListViewCharaDen.SelectedItems(0).Tag, CharaDen), True)
    End Sub

    Private Async Sub CharaDelete_Click(sender As Object, e As EventArgs)
        Await DeleteCharadenAsync()
        If ListViewCharaDen.SelectedItems.Count > 0 Then
            UpdateCharaDenSelectionState(TryCast(ListViewCharaDen.SelectedItems(0).Tag, CharaDen))
        End If
    End Sub

    Private Sub MachiList_Activate(sender As Object, e As EventArgs)
        ActivateSelectedMachiChara()
    End Sub

    Private Sub CharaList_Activate(sender As Object, e As EventArgs)
        ActivateSelectedCharaDen()
    End Sub

    Private Sub MachiSearch_TextChanged(sender As Object, e As EventArgs)
        FilterMachiCharaList(_txtMachiSearch.Text)
    End Sub

    Private Sub CharaSearch_TextChanged(sender As Object, e As EventArgs)
        FilterCharaDenList(_txtCharaSearch.Text)
    End Sub

    Private Sub FilterMachiCharaList(searchText As String)
        If machicharas Is Nothing Then Return
        Dim query = searchText.Trim()
        ListViewMachiChara.BeginUpdate()
        Try
            ListViewMachiChara.Items.Clear()
            For Each item In machicharas
                If MatchesCharacterSearch(item.ENTitle, item.JPTitle, query) Then
                    Dim row As New ListViewItem(item.ENTitle) With {.Tag = item}
                    ApplyCharacterListItemStatus(row, File.Exists(Path.Combine(DownloadsFolder, item.CFDName)))
                    ListViewMachiChara.Items.Add(row)
                End If
            Next
            lblMachiCharaTotalCount.Text = $"{ListViewMachiChara.Items.Count:N0} items"
        Finally
            ListViewMachiChara.EndUpdate()
        End Try
    End Sub

    Private Sub FilterCharaDenList(searchText As String)
        If charadens Is Nothing Then Return
        Dim query = searchText.Trim()
        ListViewCharaDen.BeginUpdate()
        Try
            ListViewCharaDen.Items.Clear()
            For Each item In charadens
                If MatchesCharacterSearch(item.ENTitle, item.JPTitle, query) Then
                    Dim row As New ListViewItem(item.ENTitle) With {.Tag = item}
                    ApplyCharacterListItemStatus(row, File.Exists(Path.Combine(DownloadsFolder, item.AFDName)))
                    ListViewCharaDen.Items.Add(row)
                End If
            Next
            lblCharadenTotalCount.Text = $"{ListViewCharaDen.Items.Count:N0} items"
        Finally
            ListViewCharaDen.EndUpdate()
        End Try
    End Sub

    Private Function MatchesCharacterSearch(englishTitle As String, japaneseTitle As String, query As String) As Boolean
        If String.IsNullOrWhiteSpace(query) Then Return True
        Return (Not String.IsNullOrWhiteSpace(englishTitle) AndAlso englishTitle.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
               (Not String.IsNullOrWhiteSpace(japaneseTitle) AndAlso japaneseTitle.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
    End Function
End Class
