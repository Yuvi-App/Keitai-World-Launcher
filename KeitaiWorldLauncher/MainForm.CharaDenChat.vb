Imports System.IO
Imports System.Net.Http
Imports System.Threading
Imports KeitaiWorldLauncher.My.Managers
Imports KeitaiWorldLauncher.My.Models

Partial Public Class MainForm
    Private ReadOnly _chatLifetime As New CancellationTokenSource()
    Private _chatBusy As Boolean

    Private Sub RefreshCharaChatSelection()
        If _btnCharaChat Is Nothing OrElse IsDisposed Then Return
        If ListViewCharaDen.SelectedItems.Count = 1 Then
            UpdateCharaDenSelectionState(TryCast(ListViewCharaDen.SelectedItems(0).Tag, CharaDen))
        Else
            ShowNoCharaDenSelected()
        End If
    End Sub

    Private Async Sub JoinCharaDenChat_Click(sender As Object, e As EventArgs)
        If _chatBusy OrElse Not isOnline OrElse ListViewCharaDen.SelectedItems.Count <> 1 Then Return
        Dim selected = TryCast(ListViewCharaDen.SelectedItems(0).Tag, CharaDen)
        If selected Is Nothing OrElse IsCharaDownloadBusy(selected) Then Return
        Dim problem = CharaDenChat.IdentityProblem(NetworkUID, TerminalID, Nickname)
        If problem IsNot Nothing Then
            NotificationManager.ShowWarning(Me, "Network settings required", problem)
            Return
        End If

        Dim token = _chatLifetime.Token
        _chatBusy = True
        _btnCharaChat.Enabled = False
        Try
            Dim jar = Path.ChangeExtension(UtilManager.CharaDenDesktopPath(CharaDenpath, CharaDenExe), ".jar")
            If Not File.Exists(jar) Then Throw New InvalidDataException("Online chat requires CharadenDesktop.jar in the Charaden Desktop folder.")
            Dim avatar = CharaChatAvatarPath(selected.AFDName)
            Dim description = $"Join as {Nickname} using {selected.ENTitle}."
            Dim notice As String = Nothing
            Do
                Dim room = UIDialogManager.ChooseCharaDenRoom(Me, description, notice)
                If room = 0 Then Return
                _btnCharaChat.Text = "Joining room…"
                If Await JoinCharaRoomAsync(room, jar, avatar, NetworkUID, Nickname.Trim().Normalize(), token) Then Return
                notice = $"Room {room} filled up. Choose another room."
            Loop
        Catch ex As OperationCanceledException When token.IsCancellationRequested
            Return
        Catch ex As Exception
            If token.IsCancellationRequested Then Return
            Dim message As String = "Could not connect to Chara-Den chat. Please try again."
            If TypeOf ex Is InvalidDataException Then message = ex.Message
            If TypeOf ex Is HttpRequestException Then
                Dim status = DirectCast(ex, HttpRequestException).StatusCode
                If status.HasValue Then message = $"The room requirements service returned HTTP {CInt(status.Value)}. Check the room and avatar."
            End If
            UIDialogManager.ShowError(Me, "Chara-Den chat", message)
        Finally
            _chatBusy = False
            If Not token.IsCancellationRequested Then
                _btnCharaChat.Text = "Join chat room"
                RefreshCharaChatSelection()
            End If
        End Try
    End Sub

    ' False returns to a refreshed room picker when the selected room fills up.
    Private Async Function JoinCharaRoomAsync(room As Integer, jar As String, avatar As String,
                                              uid As String, displayName As String, token As CancellationToken) As Task(Of Boolean)
        Dim info = CharaDenChat.StartInfo(Java24PlusBinFolderPath, jar, room, avatar, displayName)
        Dim downloaded As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For attempt = 1 To 3
            Dim snapshot = Await CharaDenChat.RequirementsAsync(room, Path.GetFileName(avatar), token)
            If snapshot.IsFull Then Return False
            Dim previousCount = downloaded.Count
            Await EnsureChatAvatarsAsync(snapshot.Required, downloaded, False, token)
            token.ThrowIfCancellationRequested()
            ' The roster may have changed while files were in the download queue.
            If downloaded.Count <> previousCount Then Continue For
            If uid <> NetworkUID OrElse displayName <> Nickname.Trim().Normalize() OrElse
                CharaDenChat.IdentityProblem(NetworkUID, TerminalID, Nickname) IsNot Nothing Then
                Throw New InvalidDataException("Your network settings changed. Please join again.")
            End If

            Dim joined = False
            Dim errorCode As String = Nothing
            Dim exitCode = Await CharaDenChat.RunAsync(info, uid, room,
                Async Function(message)
                    Select Case message.Type
                        Case "joined"
                            joined = True
                            _btnCharaChat.Text = $"In room {room}"
                        Case "needs_avatars"
                            If Not joined Then
                                Await EnsureChatAvatarsAsync(message.Missing, downloaded, True, token)
                            Else
                                ' A failed avatar must not stop the remaining downloads or disconnect the viewer.
                                For Each asset In If(message.Missing, Array.Empty(Of CharaDenAsset)())
                                    Try
                                        If downloaded.Contains(asset?.AfdName) AndAlso File.Exists(CharaChatAvatarPath(asset.AfdName)) Then Continue For
                                        Await EnsureChatAvatarsAsync({asset}, downloaded, True, token)
                                    Catch ex As InvalidDataException
                                        NotificationManager.ShowWarning(Me, "Chat avatar unavailable", ex.Message)
                                    End Try
                                Next
                            End If
                        Case "error", "room_full"
                            errorCode = If(message.Code, message.Type)
                    End Select
                End Function, token)
            If exitCode = 4 OrElse errorCode = "room_full" Then Return False
            ' A changed roster can require more AFDs before admission. Each retry needs a fresh ticket.
            If exitCode = 3 AndAlso Not joined Then Continue For
            If exitCode = 0 AndAlso errorCode Is Nothing Then Return True
            Select Case errorCode
                Case "already_online"
                    Throw New InvalidDataException("This Network UID is already in a room.")
                Case "invalid_ticket"
                    Throw New InvalidDataException("The join ticket was rejected or expired. Please join again.")
                Case "unknown_avatar", "own_avatar_missing", "invalid_avatar"
                    Throw New InvalidDataException("The avatar could not be loaded. Check the Chara-Den catalog and redownload it.")
                Case "invalid_nickname"
                    Throw New InvalidDataException("Check your nickname in Settings → Network.")
                Case Else
                    Throw New InvalidDataException("Charaden Desktop lost the connection or could not join the room.")
            End Select
        Next
        Throw New InvalidDataException("The room's avatar list kept changing. Please try joining again.")
    End Function

    Private Function CharaChatAvatarPath(name As String) As String
        If String.IsNullOrWhiteSpace(name) OrElse name.StartsWith(".") OrElse name.Length > 204 OrElse
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse
            Not name.EndsWith(".afd", StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidDataException("Invalid avatar filename in the room requirements.")
        End If
        Return Path.Combine(Path.GetFullPath(DownloadsFolder, AppContext.BaseDirectory), name)
    End Function

    Private Async Function EnsureChatAvatarsAsync(assets As CharaDenAsset(), downloaded As HashSet(Of String),
                                                  desktopReportedMissing As Boolean, token As CancellationToken) As Task
        If assets Is Nothing OrElse assets.Length = 0 Then Throw New InvalidDataException("The room returned no avatar names.")
        Dim names As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each asset In assets
            CharaChatAvatarPath(asset?.AfdName)
            names.Add(asset.AfdName)
        Next
        Dim refreshed = False
        For Each name As String In names
            token.ThrowIfCancellationRequested()
            Dim item = charadens.FirstOrDefault(Function(entry) String.Equals(entry.AFDName, name, StringComparison.OrdinalIgnoreCase))
            If item Is Nothing AndAlso Not refreshed Then
                refreshed = True
                Await CharaDenListManager.DownloadCharaDenListAsync(charadenListUrl)
                token.ThrowIfCancellationRequested()
                Dim latest = charadenListManager.LoadCharaden()
                If latest IsNot Nothing AndAlso latest.Count > 0 Then charadens = latest
                item = charadens.FirstOrDefault(Function(entry) String.Equals(entry.AFDName, name, StringComparison.OrdinalIgnoreCase))
            End If
            If item Is Nothing Then Throw New InvalidDataException($"'{name}' is missing from the Chara-Den catalog.")
            Dim destination = CharaChatAvatarPath(item.AFDName)
            If Not desktopReportedMissing AndAlso File.Exists(destination) AndAlso Not IsCharaDownloadBusy(item) Then Continue For
            If downloaded.Contains(name) AndAlso File.Exists(destination) Then
                Throw New InvalidDataException($"Charaden Desktop could not load '{name}' after download.")
            End If
            If Not Await QueueCharaDenDownload(item, destination).WaitAsync(token) OrElse Not File.Exists(destination) Then
                Throw New InvalidDataException($"Could not download '{name}'.")
            End If
            downloaded.Add(name)
        Next
    End Function
End Class
