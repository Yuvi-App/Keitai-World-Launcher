Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports KeitaiWorldLauncher.My.Managers

Public Enum CompactDialogTone
    Information
    Warning
    [Error]
    Danger
    Success
End Enum

Public NotInheritable Class CompactChoiceDialogResult
    Public Property Accepted As Boolean
    Public Property SelectedValue As String
    Public Property OptionChecked As Boolean
End Class

Public Class UIDialogManager
    Public Function ShowConfirmation(
        owner As Form,
        title As String,
        message As String,
        Optional confirmText As String = "Continue",
        Optional cancelText As String = "Cancel",
        Optional tone As CompactDialogTone = CompactDialogTone.Information,
        Optional defaultToCancel As Boolean = False
    ) As DialogResult
        Dim useSafeDefault = defaultToCancel OrElse tone = CompactDialogTone.Danger
        Using dialog As New CompactDialogForm(title, message, confirmText, cancelText, True, tone, useSafeDefault)
            Return ShowOwnedDialog(dialog, owner)
        End Using
    End Function

    Public Function ShowNotice(
        owner As Form,
        title As String,
        message As String,
        Optional buttonText As String = "OK",
        Optional tone As CompactDialogTone = CompactDialogTone.Information
    ) As DialogResult
        Using dialog As New CompactDialogForm(title, message, buttonText, String.Empty, False, tone)
            Return ShowOwnedDialog(dialog, owner)
        End Using
    End Function

    Public Function ShowGachaReveal(
        owner As Form,
        appTitle As String,
        platform As String,
        isInstalled As Boolean,
        canDownload As Boolean
    ) As DialogResult
        Using dialog As New CompactGachaDialog(appTitle, platform, isInstalled, canDownload)
            Return ShowOwnedDialog(dialog, owner)
        End Using
    End Function

    Public Sub ShowError(owner As Form, title As String, message As String)
        ShowNotice(owner, title, message, "OK", CompactDialogTone.Error)
    End Sub

    ' Preserve the original public helpers while routing them through the compact UI.
    Public Function ShowMaterialDialogOk(
        ownerForm As Form,
        title As String,
        message As String,
        Optional okText As String = "OK",
        Optional useAccent As Boolean = True
    ) As DialogResult
        Return ShowNotice(ownerForm, title, message, okText)
    End Function

    Public Function ShowMaterialDialogYesNo(
        ownerForm As Form,
        title As String,
        message As String,
        Optional yesText As String = "Yes",
        Optional noText As String = "No",
        Optional useAccent As Boolean = True
    ) As DialogResult
        Return ShowConfirmation(ownerForm, title, message, yesText, noText)
    End Function

    Public Sub ShowMaterialError(owner As Form, message As String)
        ShowError(owner, "Something went wrong", message)
    End Sub

    Public Function ShowNetworkIdentityDialog(
        owner As Form,
        ByRef networkUid As String,
        ByRef terminalId As String,
        ByRef nickname As String
    ) As DialogResult
        Using dialog As New CompactNetworkIdentityDialog(networkUid, terminalId, nickname)
            Dim result = ShowOwnedDialog(dialog, owner)
            If result = DialogResult.OK Then
                networkUid = dialog.NetworkUid.Trim().ToUpperInvariant()
                terminalId = dialog.TerminalId.Trim().ToUpperInvariant()
                nickname = dialog.Nickname.ReplaceLineEndings(" ").Trim()
            End If
            Return result
        End Using
    End Function

    Public Function ShowChoice(
        owner As Form,
        title As String,
        message As String,
        options As IEnumerable(Of String),
        Optional optionText As String = "",
        Optional optionChecked As Boolean = False,
        Optional choiceLabel As String = "Emulator"
    ) As CompactChoiceDialogResult
        Using dialog As New CompactChoiceDialog(title, message, options, optionText, optionChecked, choiceLabel)
            Dim result = ShowOwnedDialog(dialog, owner)
            Return New CompactChoiceDialogResult With {
                .Accepted = result = DialogResult.OK,
                .SelectedValue = dialog.SelectedValue,
                .OptionChecked = dialog.OptionChecked
            }
        End Using
    End Function

    Public Function ShowDetailsConfirmation(
        owner As Form,
        title As String,
        details As String,
        Optional confirmText As String = "Continue",
        Optional cancelText As String = "Cancel",
        Optional tone As CompactDialogTone = CompactDialogTone.Information
    ) As DialogResult
        Using dialog As New CompactDetailsDialog(title, details, confirmText, cancelText, True, tone)
            Return ShowOwnedDialog(dialog, owner)
        End Using
    End Function

    Public Function ShowDetailsNotice(
        owner As Form,
        title As String,
        details As String,
        Optional buttonText As String = "Close",
        Optional tone As CompactDialogTone = CompactDialogTone.Information
    ) As DialogResult
        Using dialog As New CompactDetailsDialog(title, details, buttonText, String.Empty, False, tone)
            Return ShowOwnedDialog(dialog, owner)
        End Using
    End Function

    Private Shared Function ShowOwnedDialog(dialog As Form, owner As Form) As DialogResult
        If owner Is Nothing OrElse owner.IsDisposed Then Return dialog.ShowDialog()
        If owner.InvokeRequired Then
            Return CType(owner.Invoke(New Func(Of DialogResult)(Function() ShowOwnedDialog(dialog, owner))), DialogResult)
        End If
        ' Startup dialogs must stay in the same topmost layer as the splash screen.
        dialog.TopMost = owner.TopMost
        Return dialog.ShowDialog(owner)
    End Function

    Private MustInherit Class CompactCustomDialogForm
        Inherits FixedLayoutForm

        Protected ReadOnly ContentHost As Panel
        Protected ReadOnly FooterHost As Panel

        Protected Sub New(title As String, dialogWidth As Integer, dialogHeight As Integer, tone As CompactDialogTone)
            AutoScaleMode = AutoScaleMode.None
            BackColor = CompactUiTheme.Surface
            ClientSize = New Size(dialogWidth, dialogHeight)
            Font = FixedLayout.CreateFont("Segoe UI", 9.0F)
            FormBorderStyle = FormBorderStyle.None
            KeyPreview = True
            MaximizeBox = False
            MinimizeBox = False
            Padding = New Padding(1)
            ShowIcon = False
            ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            Text = title
            AccessibleName = title

            Dim layout As New TableLayoutPanel With {
                .BackColor = CompactUiTheme.Surface,
                .ColumnCount = 1,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .Padding = New Padding(0),
                .RowCount = 4
            }
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 4.0F))
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 54.0F))
            layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 64.0F))

            Dim accentBar As New Panel With {
                .BackColor = ToneColor(tone),
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0)
            }
            Dim header As New Panel With {
                .BackColor = CompactUiTheme.Surface,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0)
            }
            Dim titleLabel As New Label With {
                .AccessibleName = $"Dialog title: {title}",
                .AutoEllipsis = True,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 12.0F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Location = New Point(21, 9),
                .Size = New Size(dialogWidth - 86, 34),
                .Text = title,
                .TextAlign = ContentAlignment.MiddleLeft,
                .UseMnemonic = False
            }
            Dim closeButton As New Button With {
                .AccessibleName = "Close",
                .BackColor = CompactUiTheme.Surface,
                .DialogResult = DialogResult.Cancel,
                .FlatStyle = FlatStyle.Flat,
                .Font = FixedLayout.CreateFont("Segoe UI", 13.0F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .Location = New Point(dialogWidth - 47, 7),
                .Size = New Size(32, 32),
                .TabStop = False,
                .Text = ChrW(&HD7),
                .UseVisualStyleBackColor = False
            }
            closeButton.FlatAppearance.BorderSize = 0
            closeButton.FlatAppearance.MouseOverBackColor = CompactUiTheme.NeutralBackground
            closeButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(229, 232, 238)
            header.Controls.AddRange(New Control() {titleLabel, closeButton})

            ContentHost = New Panel With {
                .BackColor = CompactUiTheme.Surface,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .Padding = New Padding(22, 15, 22, 16)
            }
            FooterHost = New Panel With {
                .BackColor = CompactUiTheme.AppBackground,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0)
            }
            layout.Controls.Add(accentBar, 0, 0)
            layout.Controls.Add(header, 0, 1)
            layout.Controls.Add(ContentHost, 0, 2)
            layout.Controls.Add(FooterHost, 0, 3)
            Controls.Add(layout)
            CancelButton = closeButton
            AddHandler closeButton.Click, Sub() Close()
        End Sub

        Protected Function ConfigureActions(
            primaryText As String,
            primaryResult As DialogResult,
            Optional secondaryText As String = "",
            Optional secondaryResult As DialogResult = DialogResult.Cancel,
            Optional tone As CompactDialogTone = CompactDialogTone.Information
        ) As Button
            Dim primaryButton = CompactUiTheme.CreateCompactButton(primaryText, True)
            primaryButton.AccessibleName = primaryText
            primaryButton.AccessibleDescription = If(
                tone = CompactDialogTone.Danger,
                "Complete the destructive action.",
                "Complete the primary dialog action.")
            primaryButton.DialogResult = primaryResult
            primaryButton.Size = New Size(128, 34)
            primaryButton.Location = New Point(FooterHost.Width - primaryButton.Width - 18, 14)
            primaryButton.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            If tone = CompactDialogTone.Danger Then
                primaryButton.BackColor = CompactUiTheme.Danger
                primaryButton.FlatAppearance.BorderColor = CompactUiTheme.Danger
                primaryButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(150, 38, 38)
                primaryButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(135, 32, 32)
            End If
            FooterHost.Controls.Add(primaryButton)
            AcceptButton = primaryButton

            If Not String.IsNullOrWhiteSpace(secondaryText) Then
                Dim secondaryButton = CompactUiTheme.CreateCompactButton(secondaryText)
                secondaryButton.AccessibleName = secondaryText
                secondaryButton.AccessibleDescription = "Cancel this action and close the dialog."
                secondaryButton.DialogResult = secondaryResult
                secondaryButton.Size = New Size(100, 34)
                secondaryButton.Location = New Point(primaryButton.Left - secondaryButton.Width - 10, 14)
                secondaryButton.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                FooterHost.Controls.Add(secondaryButton)
                CancelButton = secondaryButton
                If tone = CompactDialogTone.Danger Then AcceptButton = secondaryButton
            End If
            Return primaryButton
        End Function

        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            If Owner Is Nothing Then Return
            Dim workingArea = Screen.FromControl(Owner).WorkingArea
            Dim targetX = Owner.Left + ((Owner.Width - Width) \ 2)
            Dim targetY = Owner.Top + ((Owner.Height - Height) \ 2)
            targetX = Math.Max(workingArea.Left, Math.Min(targetX, workingArea.Right - Width))
            targetY = Math.Max(workingArea.Top, Math.Min(targetY, workingArea.Bottom - Height))
            Location = New Point(targetX, targetY)
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Using borderPen As New Pen(CompactUiTheme.Border)
                e.Graphics.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1)
            End Using
        End Sub

        Private Shared Function ToneColor(tone As CompactDialogTone) As Color
            Select Case tone
                Case CompactDialogTone.Warning
                    Return CompactUiTheme.Accent
                Case CompactDialogTone.Error, CompactDialogTone.Danger
                    Return CompactUiTheme.Danger
                Case CompactDialogTone.Success
                    Return CompactUiTheme.Success
                Case Else
                    Return CompactUiTheme.Primary
            End Select
        End Function
    End Class

    Private NotInheritable Class CompactNetworkIdentityDialog
        Inherits CompactCustomDialogForm

        Private ReadOnly _networkUidTextBox As TextBox
        Private ReadOnly _terminalIdTextBox As TextBox
        Private ReadOnly _nicknameTextBox As TextBox
        Private ReadOnly _validationLabel As Label

        Public ReadOnly Property NetworkUid As String
            Get
                Return _networkUidTextBox.Text
            End Get
        End Property

        Public ReadOnly Property TerminalId As String
            Get
                Return _terminalIdTextBox.Text
            End Get
        End Property

        Public ReadOnly Property Nickname As String
            Get
                Return _nicknameTextBox.Text
            End Get
        End Property

        Public Sub New(currentNetworkUid As String, currentTerminalId As String, currentNickname As String)
            MyBase.New("Network identity", 560, 448, CompactDialogTone.Information)

            Dim formLayout As New TableLayoutPanel With {
                .BackColor = CompactUiTheme.Surface,
                .ColumnCount = 1,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .RowCount = 8
            }
            formLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 68.0F))
            For field = 1 To 3
                formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 22.0F))
                formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 36.0F))
            Next
            formLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            Dim instructions As New LinkLabel With {
                .AccessibleName = "Request a Network UID and Terminal ID on the Keitai World Discord",
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .LinkColor = CompactUiTheme.Primary,
                .Text = "Join the Keitai World Discord, then visit" & Environment.NewLine &
                        "#butler-sheep to request a UID/TID.",
                .TextAlign = ContentAlignment.TopLeft
            }
            instructions.Links.Clear()
            instructions.Links.Add(instructions.Text.IndexOf("Keitai World Discord", StringComparison.Ordinal), "Keitai World Discord".Length, "https://discord.com/invite/tWUYbF3N9F")
            AddHandler instructions.LinkClicked,
                Async Sub(sender, e)
                    Await UtilManager.OpenURLAsync(CStr(e.Link.LinkData))
                End Sub
            Dim uidLabel = CreateFieldLabel("Network UID")
            Dim tidLabel = CreateFieldLabel("Terminal ID")
            _networkUidTextBox = CreateTextBox(currentNetworkUid, "Network UID")
            _terminalIdTextBox = CreateTextBox(currentTerminalId, "Terminal ID")
            _nicknameTextBox = CreateTextBox(currentNickname, "Nickname")
            _nicknameTextBox.AccessibleDescription = "Required for Chara-Den chat. Use up to 24 characters."
            _validationLabel = New Label With {
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 8.5F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.Danger,
                .Text = "Network UID and Terminal ID are required.",
                .TextAlign = ContentAlignment.MiddleLeft,
                .Visible = False
            }
            formLayout.Controls.Add(instructions, 0, 0)
            formLayout.Controls.Add(uidLabel, 0, 1)
            formLayout.Controls.Add(_networkUidTextBox, 0, 2)
            formLayout.Controls.Add(tidLabel, 0, 3)
            formLayout.Controls.Add(_terminalIdTextBox, 0, 4)
            formLayout.Controls.Add(CreateFieldLabel("Nickname"), 0, 5)
            formLayout.Controls.Add(_nicknameTextBox, 0, 6)
            formLayout.Controls.Add(_validationLabel, 0, 7)
            ContentHost.Controls.Add(formLayout)

            Dim saveButton = ConfigureActions("Save identity", DialogResult.None, "Cancel")
            AddHandler saveButton.Click, AddressOf SaveIdentity_Click
        End Sub

        Private Sub SaveIdentity_Click(sender As Object, e As EventArgs)
            If String.IsNullOrWhiteSpace(_networkUidTextBox.Text) OrElse String.IsNullOrWhiteSpace(_terminalIdTextBox.Text) Then
                _validationLabel.Visible = True
                Return
            End If
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Shared Function CreateFieldLabel(text As String) As Label
            Return New Label With {
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.7F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Text = text,
                .TextAlign = ContentAlignment.MiddleLeft
            }
        End Function

        Private Shared Function CreateTextBox(value As String, accessibleName As String) As TextBox
            Return New TextBox With {
                .AccessibleName = accessibleName,
                .BackColor = Color.FromArgb(249, 250, 252),
                .BorderStyle = BorderStyle.FixedSingle,
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
                .Margin = New Padding(0, 2, 0, 3),
                .MaxLength = 50,
                .Text = value
            }
        End Function
    End Class

    Friend Function ChooseCharaDenRoom(owner As Form, joinDescription As String, Optional notice As String = Nothing) As Integer
        Using dialog As New CharaDenRoomDialog(joinDescription, notice)
            If ShowOwnedDialog(dialog, owner) = DialogResult.OK Then Return dialog.SelectedRoom.Room
            Return 0
        End Using
    End Function

    Private NotInheritable Class CharaDenRoomDialog
        Inherits CompactCustomDialogForm

        Private ReadOnly rooms As New ListView With {
            .View = View.Details, .FullRowSelect = True, .HideSelection = False, .MultiSelect = False,
            .Dock = DockStyle.Fill, .AccessibleName = "Chat rooms", .HeaderStyle = ColumnHeaderStyle.Nonclickable
        }
        Private ReadOnly status As New Label With {.Dock = DockStyle.Top, .Height = 42, .UseMnemonic = False}
        Private ReadOnly joinButton As Button
        Private ReadOnly refreshButton As Button = CompactUiTheme.CreateCompactButton("Refresh")
        Private ReadOnly lifetime As New Threading.CancellationTokenSource()
        Private ReadOnly caption As String

        Public ReadOnly Property SelectedRoom As CharaDenRoom
            Get
                If rooms.SelectedItems.Count = 0 Then Return Nothing
                Return DirectCast(rooms.SelectedItems(0).Tag, CharaDenRoom)
            End Get
        End Property

        Public Sub New(joinDescription As String, notice As String)
            MyBase.New("Chara-Den chat rooms", 480, 410, CompactDialogTone.Information)
            caption = $"{joinDescription}{Environment.NewLine}Missing avatars will download automatically."
            rooms.Columns.Add("Room", 156)
            rooms.Columns.Add("Participants", 130)
            rooms.Columns.Add("Status", 114)
            ContentHost.Controls.Add(rooms)
            ContentHost.Controls.Add(status)
            joinButton = ConfigureActions("Join room", DialogResult.OK, "Cancel")
            joinButton.Enabled = False
            refreshButton.SetBounds(18, 14, 100, 34)
            FooterHost.Controls.Add(refreshButton)
            AddHandler rooms.SelectedIndexChanged, Sub() joinButton.Enabled = SelectedRoom IsNot Nothing AndAlso Not SelectedRoom.IsFull
            AddHandler rooms.ItemActivate, Sub() joinButton.PerformClick()
            AddHandler refreshButton.Click, Sub() LoadRooms()
            AddHandler Shown, Sub() LoadRooms(notice)
            AddHandler FormClosed, Sub()
                                       lifetime.Cancel()
                                       lifetime.Dispose()
                                   End Sub
        End Sub

        Private Async Sub LoadRooms(Optional notice As String = Nothing)
            Dim previous = SelectedRoom?.Room
            Dim token = lifetime.Token
            refreshButton.Enabled = False
            joinButton.Enabled = False
            rooms.Items.Clear()
            status.Text = "Loading chat rooms…"
            Try
                Dim available = Await CharaDenChat.RoomsAsync(token)
                If token.IsCancellationRequested Then Return
                For Each room In available
                    Dim row As New ListViewItem({$"Room {room.Room}", $"{room.Participants} / {room.Capacity}",
                                                If(room.IsFull, "Full", "Available")}) With {.Tag = room}
                    If room.IsFull Then row.ForeColor = CompactUiTheme.TextSecondary
                    rooms.Items.Add(row)
                    If previous = room.Room Then row.Selected = True
                Next
                status.Text = If(available.Length = 0, "No rooms are currently available.", If(notice, caption))
                rooms.Focus()
            Catch ex As Exception
                If Not token.IsCancellationRequested Then status.Text = "Could not load chat rooms. Check your connection and select Refresh."
            Finally
                If Not token.IsCancellationRequested Then refreshButton.Enabled = True
            End Try
        End Sub
    End Class

    Private NotInheritable Class CompactChoiceDialog
        Inherits CompactCustomDialogForm

        Private ReadOnly _choiceComboBox As ComboBox
        Private ReadOnly _optionCheckBox As CheckBox

        Public ReadOnly Property SelectedValue As String
            Get
                Return If(_choiceComboBox.SelectedItem?.ToString(), String.Empty)
            End Get
        End Property

        Public ReadOnly Property OptionChecked As Boolean
            Get
                Return _optionCheckBox.Checked
            End Get
        End Property

        Public Sub New(title As String, message As String, options As IEnumerable(Of String), optionText As String, optionChecked As Boolean, choiceLabelText As String)
            MyBase.New(title, 480, 300, CompactDialogTone.Information)

            Dim formLayout As New TableLayoutPanel With {
                .BackColor = CompactUiTheme.Surface,
                .ColumnCount = 1,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .RowCount = 4
            }
            formLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 58.0F))
            formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 22.0F))
            formLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 38.0F))
            formLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            Dim messageLabel As New Label With {
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .Text = message,
                .TextAlign = ContentAlignment.TopLeft
            }
            Dim choiceLabel As New Label With {
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.7F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Text = choiceLabelText,
                .TextAlign = ContentAlignment.MiddleLeft
            }
            _choiceComboBox = New ComboBox With {
                .AccessibleName = choiceLabelText,
                .BackColor = Color.FromArgb(246, 247, 250),
                .Dock = DockStyle.Fill,
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .FlatStyle = FlatStyle.Flat,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
                .Margin = New Padding(0, 3, 0, 5)
            }
            For Each optionValue In options
                _choiceComboBox.Items.Add(optionValue)
            Next
            If _choiceComboBox.Items.Count > 0 Then _choiceComboBox.SelectedIndex = 0
            _optionCheckBox = New CheckBox With {
                .AutoSize = False,
                .BackColor = CompactUiTheme.Surface,
                .Checked = optionChecked,
                .Dock = DockStyle.Fill,
                .FlatStyle = FlatStyle.Flat,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
                .Text = optionText,
                .UseVisualStyleBackColor = False,
                .Visible = Not String.IsNullOrWhiteSpace(optionText)
            }
            formLayout.Controls.Add(messageLabel, 0, 0)
            formLayout.Controls.Add(choiceLabel, 0, 1)
            formLayout.Controls.Add(_choiceComboBox, 0, 2)
            formLayout.Controls.Add(_optionCheckBox, 0, 3)
            ContentHost.Controls.Add(formLayout)
            ConfigureActions("Continue", DialogResult.OK, "Cancel")
        End Sub
    End Class

    Private NotInheritable Class CompactDetailsDialog
        Inherits CompactCustomDialogForm

        Public Sub New(
            title As String,
            details As String,
            primaryText As String,
            secondaryText As String,
            showSecondaryAction As Boolean,
            tone As CompactDialogTone
        )
            MyBase.New(title, 560, 430, tone)
            Dim detailsBox As New TextBox With {
                .BackColor = CompactUiTheme.Surface,
                .BorderStyle = BorderStyle.None,
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.5F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .Multiline = True,
                .ReadOnly = True,
                .ScrollBars = ScrollBars.Vertical,
                .TabStop = True,
                .Text = details
            }
            ContentHost.Controls.Add(detailsBox)
            detailsBox.AccessibleName = "Details"
            detailsBox.AccessibleDescription = details
            Dim actionButton As Button
            If showSecondaryAction Then
                actionButton = ConfigureActions(primaryText, DialogResult.Yes, secondaryText, DialogResult.No, tone)
            Else
                actionButton = ConfigureActions(primaryText, DialogResult.OK, String.Empty, DialogResult.Cancel, tone)
            End If
            AddHandler Shown,
                Sub()
                    Dim defaultButton = TryCast(AcceptButton, Button)
                    If defaultButton IsNot Nothing Then defaultButton.Focus() Else actionButton.Focus()
                End Sub
        End Sub
    End Class

    Private NotInheritable Class CompactGachaDialog
        Inherits CompactCustomDialogForm

        Private ReadOnly _capsule As GachaCapsuleControl
        Private ReadOnly _stateLabel As Label
        Private ReadOnly _titleLabel As Label
        Private ReadOnly _detailLabel As Label
        Private ReadOnly _actionButton As Button
        Private ReadOnly _appTitle As String
        Private ReadOnly _platform As String
        Private ReadOnly _isInstalled As Boolean
        Private ReadOnly _canDownload As Boolean

        Public Sub New(appTitle As String, platform As String, isInstalled As Boolean, canDownload As Boolean)
            MyBase.New("App Gacha", 500, 440, CompactDialogTone.Information)

            _appTitle = If(String.IsNullOrWhiteSpace(appTitle), "Mystery app", appTitle.Trim())
            _platform = FormatPlatformName(platform)
            _isInstalled = isInstalled
            _canDownload = canDownload

            Dim revealLayout As New TableLayoutPanel With {
                .BackColor = CompactUiTheme.Surface,
                .ColumnCount = 1,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .RowCount = 4
            }
            revealLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            revealLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 154.0F))
            revealLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 26.0F))
            revealLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 58.0F))
            revealLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            _capsule = New GachaCapsuleControl With {
                .AccessibleName = "App Gacha capsule",
                .AccessibleDescription = "An animated capsule that opens to reveal a random app.",
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0)
            }
            _stateLabel = New Label With {
                .AccessibleName = "Gacha status",
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 8.7F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.Primary,
                .Text = "Rolling the capsule...",
                .TextAlign = ContentAlignment.MiddleCenter
            }
            _titleLabel = New Label With {
                .AccessibleName = "Gacha result",
                .AutoEllipsis = True,
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 15.0F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Text = "???",
                .TextAlign = ContentAlignment.MiddleCenter
            }
            _detailLabel = New Label With {
                .AccessibleName = "Gacha result details",
                .Dock = DockStyle.Fill,
                .Font = FixedLayout.CreateFont("Segoe UI", 9.0F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .Text = "The result comes from your current search and filter.",
                .TextAlign = ContentAlignment.TopCenter
            }

            revealLayout.Controls.Add(_capsule, 0, 0)
            revealLayout.Controls.Add(_stateLabel, 0, 1)
            revealLayout.Controls.Add(_titleLabel, 0, 2)
            revealLayout.Controls.Add(_detailLabel, 0, 3)
            ContentHost.Controls.Add(revealLayout)

            If _isInstalled Then
                _actionButton = ConfigureActions("Play app", DialogResult.Yes, "Skip", DialogResult.No)
            ElseIf _canDownload Then
                _actionButton = ConfigureActions("Download app", DialogResult.Yes, "Skip", DialogResult.No)
            Else
                _actionButton = ConfigureActions("Close", DialogResult.OK)
            End If
            _actionButton.Enabled = False

            AddHandler _capsule.RevealCompleted, AddressOf Capsule_RevealCompleted
            AddHandler Shown, Sub() _capsule.StartAnimation()
        End Sub

        Private Sub Capsule_RevealCompleted(sender As Object, e As EventArgs)
            _stateLabel.Text = $"{_platform} · Gacha result"
            _titleLabel.Text = _appTitle

            If _isInstalled Then
                _detailLabel.Text = "Installed and ready to play. Choose Play app to launch your result."
            ElseIf _canDownload Then
                _detailLabel.Text = "Download required. Choose Download app to add your result to the download queue."
            Else
                _detailLabel.Text = "Download required, but the launcher is offline. The app will remain selected."
            End If

            AccessibleDescription = $"App Gacha revealed {_appTitle}. {_detailLabel.Text}"
            _titleLabel.AccessibleDescription = AccessibleDescription
            _actionButton.Enabled = True
            _actionButton.Focus()
        End Sub

        Private Shared Function FormatPlatformName(platform As String) As String
            If String.IsNullOrWhiteSpace(platform) Then Return "Unknown platform"
            Select Case platform.Trim().ToLowerInvariant()
                Case "doja"
                    Return "DoJa"
                Case "star"
                    Return "Star"
                Case "jsky"
                    Return "J-SKY"
                Case "softbank"
                    Return "SoftBank"
                Case "airedge"
                    Return "AirEdge"
                Case "vodafone"
                    Return "Vodafone"
                Case "ezplus"
                    Return "EZplus"
                Case "ezwebbrew"
                    Return "EZWeb BREW"
                Case "flash"
                    Return "Flash"
                Case Else
                    Return platform.Trim()
            End Select
        End Function
    End Class

    Private NotInheritable Class GachaCapsuleControl
        Inherits Control

        Private Const ShakeFrames As Integer = 20
        Private Const OpenFrames As Integer = 18
        Private ReadOnly _timer As New System.Windows.Forms.Timer With {.Interval = 33}
        Private _frame As Integer
        Private _hasRevealed As Boolean

        Public Event RevealCompleted As EventHandler

        Public Sub New()
            SetStyle(
                ControlStyles.AllPaintingInWmPaint Or
                ControlStyles.OptimizedDoubleBuffer Or
                ControlStyles.ResizeRedraw Or
                ControlStyles.UserPaint,
                True)
            BackColor = CompactUiTheme.Surface
            TabStop = False
            AddHandler _timer.Tick, AddressOf AnimationTimer_Tick
        End Sub

        Public Sub StartAnimation()
            _frame = 0
            _hasRevealed = False
            _timer.Start()
            Invalidate()
        End Sub

        Private Sub AnimationTimer_Tick(sender As Object, e As EventArgs)
            _frame += 1
            If _frame >= ShakeFrames + OpenFrames + 5 Then
                _timer.Stop()
                If Not _hasRevealed Then
                    _hasRevealed = True
                    RaiseEvent RevealCompleted(Me, EventArgs.Empty)
                End If
            End If
            Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim graphics = e.Graphics
            graphics.SmoothingMode = SmoothingMode.AntiAlias

            Dim centerX = ClientSize.Width / 2.0F
            Dim centerY = ClientSize.Height / 2.0F + 5.0F
            Dim diameter = Math.Min(104.0F, Math.Max(72.0F, Math.Min(ClientSize.Width - 36.0F, ClientSize.Height - 28.0F)))
            Dim shakeOffset As Single = 0.0F
            If _frame < ShakeFrames Then
                shakeOffset = CSng(Math.Sin(_frame * 1.9) * Math.Min(7.0, _frame / 2.5))
            End If

            Dim openProgress As Single = 0.0F
            If _frame >= ShakeFrames Then
                openProgress = Math.Min(1.0F, CSng(_frame - ShakeFrames) / OpenFrames)
            End If
            Dim easedProgress = 1.0F - CSng(Math.Pow(1.0F - openProgress, 3.0F))
            Dim separation = 30.0F * easedProgress

            If openProgress > 0.0F Then DrawSparkles(graphics, centerX, centerY, openProgress)

            Dim capsuleBounds As New RectangleF(
                centerX - (diameter / 2.0F) + shakeOffset,
                centerY - (diameter / 2.0F),
                diameter,
                diameter)
            DrawCapsuleHalf(graphics, capsuleBounds, True, -separation)
            DrawCapsuleHalf(graphics, capsuleBounds, False, separation)

            If openProgress < 0.18F Then
                Dim buttonSize = diameter * 0.22F
                Dim buttonBounds As New RectangleF(
                    capsuleBounds.Left + ((diameter - buttonSize) / 2.0F),
                    capsuleBounds.Top + ((diameter - buttonSize) / 2.0F),
                    buttonSize,
                    buttonSize)
                Using buttonBrush As New SolidBrush(CompactUiTheme.Surface),
                      buttonPen As New Pen(CompactUiTheme.Primary, 2.0F)
                    graphics.FillEllipse(buttonBrush, buttonBounds)
                    graphics.DrawEllipse(buttonPen, buttonBounds)
                End Using
            End If
        End Sub

        Private Shared Sub DrawCapsuleHalf(
            graphics As Graphics,
            capsuleBounds As RectangleF,
            topHalf As Boolean,
            verticalOffset As Single)

            Dim bounds = capsuleBounds
            bounds.Y += verticalOffset
            Using path As New GraphicsPath()
                If topHalf Then
                    path.AddArc(bounds, 180.0F, 180.0F)
                    path.AddLine(bounds.Right, bounds.Top + (bounds.Height / 2.0F), bounds.Left, bounds.Top + (bounds.Height / 2.0F))
                Else
                    path.AddArc(bounds, 0.0F, 180.0F)
                    path.AddLine(bounds.Left, bounds.Top + (bounds.Height / 2.0F), bounds.Right, bounds.Top + (bounds.Height / 2.0F))
                End If
                path.CloseFigure()

                Dim fillColor = If(topHalf, CompactUiTheme.Primary, Color.FromArgb(238, 240, 250))
                Using fillBrush As New SolidBrush(fillColor),
                      outlinePen As New Pen(CompactUiTheme.PrimaryHover, 3.0F)
                    graphics.FillPath(fillBrush, path)
                    graphics.DrawPath(outlinePen, path)
                End Using

                If topHalf Then
                    Dim shineBounds As New RectangleF(
                        bounds.Left + (bounds.Width * 0.22F),
                        bounds.Top + (bounds.Height * 0.18F),
                        bounds.Width * 0.18F,
                        bounds.Height * 0.12F)
                    Using shineBrush As New SolidBrush(Color.FromArgb(145, Color.White))
                        graphics.FillEllipse(shineBrush, shineBounds)
                    End Using
                End If
            End Using
        End Sub

        Private Shared Sub DrawSparkles(graphics As Graphics, centerX As Single, centerY As Single, progress As Single)
            Dim alpha = Math.Max(0, Math.Min(210, CInt(230 * (1.0F - Math.Abs(progress - 0.7F)))))
            Using rayPen As New Pen(Color.FromArgb(alpha, CompactUiTheme.Primary), 2.0F),
                  dotBrush As New SolidBrush(Color.FromArgb(alpha, CompactUiTheme.PrimaryHover))
                For index = 0 To 7
                    Dim angle = CSng(index * Math.PI / 4.0)
                    Dim innerRadius = 34.0F + (progress * 7.0F)
                    Dim outerRadius = 46.0F + (progress * 24.0F)
                    graphics.DrawLine(
                        rayPen,
                        centerX + CSng(Math.Cos(angle) * innerRadius),
                        centerY + CSng(Math.Sin(angle) * innerRadius),
                        centerX + CSng(Math.Cos(angle) * outerRadius),
                        centerY + CSng(Math.Sin(angle) * outerRadius))
                Next
                graphics.FillEllipse(dotBrush, centerX - 3.0F, centerY - 3.0F, 6.0F, 6.0F)
            End Using
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then _timer.Dispose()
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Private NotInheritable Class CompactDialogForm
        Inherits FixedLayoutForm

        Private Const DialogWidth As Integer = 460
        Private Const HorizontalPadding As Integer = 22

        Public Sub New(
            title As String,
            message As String,
            primaryText As String,
            secondaryText As String,
            showSecondaryAction As Boolean,
            tone As CompactDialogTone,
            Optional defaultToSecondary As Boolean = False
        )
            AutoScaleMode = AutoScaleMode.None
            BackColor = CompactUiTheme.Surface
            Font = FixedLayout.CreateFont("Segoe UI", 9.0F)
            FormBorderStyle = FormBorderStyle.None
            KeyPreview = True
            MaximizeBox = False
            MinimizeBox = False
            Name = "CompactLauncherDialog"
            Padding = New Padding(1)
            ShowIcon = False
            ShowInTaskbar = False
            StartPosition = FormStartPosition.CenterParent
            Text = title
            AccessibleName = title
            AccessibleDescription = message

            Dim accentColor = GetToneColor(tone)
            Dim messageFont = FixedLayout.CreateFont("Segoe UI", 9.5F)
            Dim availableTextWidth = DialogWidth - (HorizontalPadding * 2)
            Dim measuredMessage = TextRenderer.MeasureText(
                message,
                messageFont,
                New Size(availableTextWidth, 0),
                TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl
            )
            Dim messageHeight = Math.Max(46, Math.Min(220, measuredMessage.Height + 6))
            Dim messageTop = 72
            Dim footerTop = messageTop + messageHeight + 20
            Dim dialogHeight = Math.Max(210, footerTop + 64)
            ClientSize = New Size(DialogWidth, dialogHeight)

            Dim accentBar As New Panel With {
                .BackColor = accentColor,
                .Location = New Point(1, 1),
                .Size = New Size(DialogWidth - 2, 4)
            }

            Dim titleLabel As New Label With {
                .AccessibleName = $"Dialog title: {title}",
                .AutoEllipsis = True,
                .Font = FixedLayout.CreateFont("Segoe UI Semibold", 12.0F, FontStyle.Bold),
                .ForeColor = CompactUiTheme.TextPrimary,
                .Location = New Point(HorizontalPadding, 19),
                .Size = New Size(DialogWidth - 88, 28),
                .Text = title,
                .TextAlign = ContentAlignment.MiddleLeft
            }

            Dim closeButton As New Button With {
                .AccessibleName = "Close",
                .BackColor = CompactUiTheme.Surface,
                .DialogResult = DialogResult.Cancel,
                .FlatStyle = FlatStyle.Flat,
                .Font = FixedLayout.CreateFont("Segoe UI", 13.0F),
                .ForeColor = CompactUiTheme.TextSecondary,
                .Location = New Point(DialogWidth - 47, 12),
                .Size = New Size(32, 32),
                .TabStop = False,
                .Text = ChrW(&HD7),
                .UseVisualStyleBackColor = False
            }
            closeButton.FlatAppearance.BorderSize = 0
            closeButton.FlatAppearance.MouseOverBackColor = CompactUiTheme.NeutralBackground
            closeButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(229, 232, 238)

            Dim divider As New Panel With {
                .BackColor = CompactUiTheme.Border,
                .Location = New Point(1, 57),
                .Size = New Size(DialogWidth - 2, 1)
            }

            Dim messageControl As Control
            If measuredMessage.Height + 6 > 220 Then
                messageControl = New TextBox With {
                    .BackColor = CompactUiTheme.Surface,
                    .BorderStyle = BorderStyle.None,
                    .Font = messageFont,
                    .ForeColor = CompactUiTheme.TextSecondary,
                    .Location = New Point(HorizontalPadding, messageTop),
                    .Multiline = True,
                    .ReadOnly = True,
                    .ScrollBars = ScrollBars.Vertical,
                    .TabStop = True,
                    .Size = New Size(availableTextWidth, messageHeight),
                    .Text = message
                }
            Else
                messageControl = New Label With {
                    .Font = messageFont,
                    .ForeColor = CompactUiTheme.TextSecondary,
                    .Location = New Point(HorizontalPadding, messageTop),
                    .Size = New Size(availableTextWidth, messageHeight),
                    .Text = message,
                    .TextAlign = ContentAlignment.TopLeft
                }
            End If
            messageControl.AccessibleName = "Message"
            messageControl.AccessibleDescription = message

            Dim footer As New Panel With {
                .BackColor = CompactUiTheme.AppBackground,
                .Location = New Point(1, footerTop),
                .Size = New Size(DialogWidth - 2, dialogHeight - footerTop - 1)
            }

            Dim primaryButton = CompactUiTheme.CreateCompactButton(primaryText, True)
            primaryButton.AccessibleName = primaryText
            primaryButton.AccessibleDescription = If(
                tone = CompactDialogTone.Danger,
                "Complete the destructive action.",
                "Complete the primary dialog action.")
            primaryButton.DialogResult = If(showSecondaryAction, DialogResult.Yes, DialogResult.OK)
            primaryButton.Size = New Size(112, 34)
            primaryButton.Location = New Point(footer.Width - primaryButton.Width - 18, 14)
            If tone = CompactDialogTone.Danger Then
                primaryButton.BackColor = CompactUiTheme.Danger
                primaryButton.FlatAppearance.BorderColor = CompactUiTheme.Danger
                primaryButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(150, 38, 38)
                primaryButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(135, 32, 32)
            End If
            footer.Controls.Add(primaryButton)
            AcceptButton = primaryButton

            If showSecondaryAction Then
                Dim secondaryButton = CompactUiTheme.CreateCompactButton(secondaryText)
                secondaryButton.AccessibleName = secondaryText
                secondaryButton.AccessibleDescription = "Cancel this action and close the dialog."
                secondaryButton.DialogResult = DialogResult.No
                secondaryButton.Size = New Size(92, 34)
                secondaryButton.Location = New Point(primaryButton.Left - secondaryButton.Width - 10, 14)
                footer.Controls.Add(secondaryButton)
                CancelButton = secondaryButton
                If defaultToSecondary OrElse tone = CompactDialogTone.Danger Then AcceptButton = secondaryButton
            Else
                CancelButton = closeButton
            End If
            Controls.AddRange(New Control() {
                accentBar,
                titleLabel,
                closeButton,
                divider,
                messageControl,
                footer
            })

            AddHandler closeButton.Click, Sub() Close()
            AddHandler Shown,
                Sub()
                    Dim defaultButton = TryCast(AcceptButton, Button)
                    If defaultButton IsNot Nothing Then defaultButton.Focus()
                End Sub
        End Sub

        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            CenterOverOwner()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Using borderPen As New Pen(CompactUiTheme.Border)
                e.Graphics.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1)
            End Using
        End Sub

        Private Sub CenterOverOwner()
            If Owner Is Nothing Then Return

            Dim workingArea = Screen.FromControl(Owner).WorkingArea
            Dim targetX = Owner.Left + ((Owner.Width - Width) \ 2)
            Dim targetY = Owner.Top + ((Owner.Height - Height) \ 2)
            targetX = Math.Max(workingArea.Left, Math.Min(targetX, workingArea.Right - Width))
            targetY = Math.Max(workingArea.Top, Math.Min(targetY, workingArea.Bottom - Height))
            Location = New Point(targetX, targetY)
        End Sub

        Private Shared Function GetToneColor(tone As CompactDialogTone) As Color
            Select Case tone
                Case CompactDialogTone.Warning
                    Return CompactUiTheme.Accent
                Case CompactDialogTone.Error
                    Return CompactUiTheme.Danger
                Case CompactDialogTone.Danger
                    Return CompactUiTheme.Danger
                Case CompactDialogTone.Success
                    Return CompactUiTheme.Success
                Case Else
                    Return CompactUiTheme.Primary
            End Select
        End Function
    End Class
End Class
