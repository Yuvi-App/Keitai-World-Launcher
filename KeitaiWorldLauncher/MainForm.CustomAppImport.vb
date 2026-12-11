Imports System.IO
Imports System.IO.Compression
Imports KeitaiWorldLauncher.My.logger
Imports KeitaiWorldLauncher.My.Managers

Partial Public Class MainForm
    Private Async Sub btnAddCustomApps_Click(sender As Object, e As EventArgs) Handles btnAddCustomApps.Click
        Dim sourceChoice = UIDialogManager.ShowChoice(Me, "Add custom apps",
            "Choose a ZIP archive or a folder containing your apps.",
            {"ZIP archive", "Folder"}, choiceLabel:="Import from")
        If Not sourceChoice.Accepted Then Return

        Dim archivePath As String = Nothing
        Dim source As String
        Dim folderEmulator As String = Nothing
        Dim search = SearchOption.AllDirectories
        Dim extracted As DirectoryInfo = Nothing
        Dim stagingFolder As String = Nothing
        Dim installed As Boolean

        btnAddCustomApps.Enabled = False
        Try
            If sourceChoice.SelectedValue = "ZIP archive" Then
                Using picker As New OpenFileDialog With {
                    .Title = "Select an app archive",
                    .Filter = "ZIP archives (*.zip)|*.zip",
                    .RestoreDirectory = True
                }
                    If picker.ShowDialog(Me) <> DialogResult.OK Then Return
                    archivePath = picker.FileName
                End Using
                extracted = Directory.CreateTempSubdirectory("kwl-app-import-")
                source = extracted.FullName
            Else
                Dim choice = UIDialogManager.ShowChoice(Me, "Import from folder",
                    "Choose the emulator used by the apps you want to import.",
                    {"DoJa", "Star", "JSky", "AirEdge", "SoftBank", "Vodafone", "Flash", "EZPlus", "EZWeb BREW"},
                    "Include apps in subfolders")
                If Not choice.Accepted Then Return
                folderEmulator = choice.SelectedValue.Replace(" ", "").ToLowerInvariant()
                search = If(choice.OptionChecked, SearchOption.AllDirectories, SearchOption.TopDirectoryOnly)

                Using picker As New FolderBrowserDialog With {
                    .Description = "Select the folder containing your apps",
                    .UseDescriptionForTitle = True
                }
                    If picker.ShowDialog(Me) <> DialogResult.OK Then Return
                    source = picker.SelectedPath
                End Using
            End If

            UseWaitCursor = True
            Dim apps = Await Task.Run(
                Function()
                    If archivePath IsNot Nothing Then ZipFile.ExtractToDirectory(archivePath, source)
                    Return CustomAppImportManager.FindApps(source, search, folderEmulator)
                End Function)
            UseWaitCursor = False
            If apps.Count = 0 Then
                UIDialogManager.ShowNotice(Me, "No supported apps found",
                    "Choose a source containing complete app sets. Java apps need a matching JAR and JAM or JAD.")
                Return
            End If

            Dim downloadsRoot = Path.GetFullPath(DownloadsFolder)
            Dim installKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim toInstall As New List(Of CustomAppImport)()
            Dim skipped As New List(Of String)()
            For Each app In apps
                If archivePath IsNot Nothing AndAlso Path.GetExtension(app.EntryFile).Equals(".jad", StringComparison.OrdinalIgnoreCase) Then
                    Dim platforms = {"JSky", "AirEdge", "SoftBank", "Vodafone"}.
                        OrderByDescending(Function(platform) platform.Equals(app.Emulator, StringComparison.OrdinalIgnoreCase)).
                        Append("Skip this app")
                    Dim platformChoice = UIDialogManager.ShowChoice(Me, "Choose JAD platform",
                        $"Choose the platform for {Path.GetRelativePath(source, app.EntryFile)}.", platforms, choiceLabel:="Platform")
                    If Not platformChoice.Accepted Then Return
                    If platformChoice.SelectedValue = "Skip this app" Then
                        skipped.Add(app.Name)
                        Continue For
                    End If
                    app.Emulator = platformChoice.SelectedValue.ToLowerInvariant()
                End If

                Dim destination = Path.Combine(downloadsRoot, app.InstallKey)
                Dim game = GameListManager.CreateCustomGame(app.Name, app.Emulator)
                If Directory.Exists(destination) OrElse File.Exists(destination) OrElse Not installKeys.Add(app.InstallKey) Then
                    skipped.Add($"{app.LibraryEntry} (name already in use)")
                ElseIf IsGameDownloadBusy(game) Then
                    skipped.Add($"{app.LibraryEntry} (download in progress)")
                Else
                    toInstall.Add(app)
                End If
            Next

            Dim details = If(toInstall.Count = 0, "",
                "Apps to import" & vbCrLf & String.Join(vbCrLf, toInstall.Select(Function(app) app.LibraryEntry)))
            If skipped.Count > 0 Then
                If details.Length > 0 Then details &= vbCrLf & vbCrLf
                details &= "Skipped apps" & vbCrLf & String.Join(vbCrLf, skipped)
            End If
            If toInstall.Count = 0 Then
                UIDialogManager.ShowDetailsNotice(Me, "No new apps to import", details)
                Return
            End If
            If UIDialogManager.ShowDetailsConfirmation(Me, "Review custom app import", details, "Import apps") <> DialogResult.Yes Then Return

            stagingFolder = Path.Combine(downloadsRoot, $".kwl-import-{Guid.NewGuid():N}")
            UseWaitCursor = True
            Await Task.Run(Sub() CustomAppImportManager.StageApps(toInstall, stagingFolder))
            UseWaitCursor = False

            Dim importedGames = toInstall.Select(Function(app) GameListManager.CreateCustomGame(app.Name, app.Emulator)).ToList()
            If _appDeletionInProgress OrElse importedGames.Any(AddressOf IsGameDownloadBusy) Then
                UIDialogManager.ShowNotice(Me, "Library update in progress", "Try importing again after the current download or deletion finishes.")
                Return
            End If
            CustomAppImportManager.InstallApps(toInstall, stagingFolder, downloadsRoot, CustomGamesTxtFile)
            installed = True

            Dim existingKeys = games.Select(AddressOf GetGameKey).ToHashSet(StringComparer.OrdinalIgnoreCase)
            Dim newlyAdded = importedGames.Where(Function(game) existingKeys.Add(GetGameKey(game))).ToList()
            games.AddRange(newlyAdded)
            LoadIconsForNewGames(newlyAdded)
            games = games.OrderBy(Function(game) If(game.ENTitle.StartsWith("["), "ZZZZZZZZZ" & game.ENTitle, game.ENTitle)).ToList()
            lblTotalGameCount.Text = $"Total: {games.Count}"
            Await FilterAndHighlightGamesAsync()
            NotificationManager.ShowSuccess(Me, "Import complete",
                If(toInstall.Count = 1, "Imported 1 app.", $"Imported {toInstall.Count} apps."))
        Catch ex As Exception
            UseWaitCursor = False
            Dim title = If(installed, "Apps imported. Library refresh failed.", "Could not import apps")
            Logger.LogError(title, ex)
            UIDialogManager.ShowError(Me, title, ex.Message)
        Finally
            UseWaitCursor = False
            btnAddCustomApps.Enabled = True
            CleanUpImportFolder(stagingFolder)
            CleanUpImportFolder(extracted?.FullName)
        End Try
    End Sub

    Private Shared Sub CleanUpImportFolder(folder As String)
        If folder Is Nothing OrElse Not Directory.Exists(folder) Then Return
        Try
            Directory.Delete(folder, recursive:=True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Logger.LogWarning($"Could not remove temporary import folder '{folder}': {ex.Message}")
        End Try
    End Sub
End Class
