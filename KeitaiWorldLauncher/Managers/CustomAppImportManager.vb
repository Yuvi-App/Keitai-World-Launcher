Imports System.IO

Namespace My.Managers
    Friend NotInheritable Class CustomAppImport
        Public ReadOnly Property EntryFile As String
        Public ReadOnly Property JarFile As String
        Public ReadOnly Property SaveFile As String
        Public Property Emulator As String

        Public Sub New(entryFile As String, emulator As String, Optional jarFile As String = Nothing, Optional saveFile As String = Nothing)
            Me.EntryFile = entryFile
            Me.Emulator = emulator
            Me.JarFile = jarFile
            Me.SaveFile = saveFile
        End Sub

        Public ReadOnly Property Name As String
            Get
                Return Path.GetFileNameWithoutExtension(If(JarFile, EntryFile))
            End Get
        End Property

        Public ReadOnly Property InstallKey As String
            Get
                Return $"{Name}_{Emulator}"
            End Get
        End Property

        Public ReadOnly Property LibraryEntry As String
            Get
                Return $"{Name} | {Emulator}"
            End Get
        End Property
    End Class

    Friend Module CustomAppImportManager
        Public Function FindApps(source As String, search As SearchOption, folderEmulator As String) As List(Of CustomAppImport)
            Dim files = Directory.GetFiles(source, "*", search)
            Dim filesByPath = files.ToLookup(Function(filePath) filePath, StringComparer.OrdinalIgnoreCase)
            Dim filesByName = files.ToLookup(Function(filePath) Path.GetFileName(filePath), StringComparer.OrdinalIgnoreCase)
            Dim isArchive = folderEmulator Is Nothing
            Dim resolver As New GamePathResolver()
            Dim apps As New List(Of CustomAppImport)()

            For Each entryFile In files.OrderBy(Function(filePath) filePath, StringComparer.OrdinalIgnoreCase)
                Dim name = Path.GetFileNameWithoutExtension(entryFile)
                If String.IsNullOrWhiteSpace(name) Then Continue For
                If isArchive AndAlso (name.StartsWith("._", StringComparison.Ordinal) OrElse
                    Path.GetRelativePath(source, entryFile).Split(Path.DirectorySeparatorChar).Contains("__MACOSX", StringComparer.OrdinalIgnoreCase)) Then Continue For

                Dim emulator As String
                Dim saveExtension As String = Nothing
                Select Case Path.GetExtension(entryFile).ToLowerInvariant()
                    Case ".jam"
                        If Not isArchive AndAlso folderEmulator <> "doja" AndAlso folderEmulator <> "star" Then Continue For
                        emulator = If(folderEmulator, resolver.DetectEmulatorFromJAM(entryFile))
                        If emulator = "unknown" Then Continue For
                        saveExtension = ".sp"
                    Case ".jad"
                        If Not isArchive AndAlso folderEmulator <> "jsky" AndAlso folderEmulator <> "airedge" AndAlso
                            folderEmulator <> "softbank" AndAlso folderEmulator <> "vodafone" Then Continue For
                        emulator = If(folderEmulator, resolver.DetectEmulatorFromJAD(entryFile))
                        If emulator = "unknown" Then emulator = "jsky"
                        saveExtension = ".rms"
                    Case ".swf"
                        emulator = "flash"
                    Case ".kjx"
                        emulator = "ezplus"
                    Case ".mif"
                        emulator = "ezwebbrew"
                    Case Else
                        Continue For
                End Select
                If Not isArchive AndAlso folderEmulator <> emulator Then Continue For

                If saveExtension Is Nothing Then
                    apps.Add(New CustomAppImport(entryFile, emulator))
                    Continue For
                End If

                Dim appFolder = Path.GetDirectoryName(entryFile)
                Dim jarName = name & ".jar"
                Dim jarFile = filesByPath(Path.Combine(appFolder, jarName)).FirstOrDefault()
                If jarFile Is Nothing AndAlso Not isArchive Then jarFile = filesByName(jarName).FirstOrDefault()
                If jarFile Is Nothing Then Continue For

                Dim saveName = name & saveExtension
                Dim saveFile = filesByPath(Path.Combine(appFolder, saveName)).FirstOrDefault()
                If saveFile Is Nothing AndAlso saveExtension = ".sp" AndAlso
                    Path.GetFileName(appFolder).Equals("bin", StringComparison.OrdinalIgnoreCase) Then
                    saveFile = filesByPath(Path.Combine(Path.GetDirectoryName(appFolder), "sp", saveName)).FirstOrDefault()
                End If
                If saveFile Is Nothing AndAlso Not isArchive Then saveFile = filesByName(saveName).FirstOrDefault()

                apps.Add(New CustomAppImport(entryFile, emulator, jarFile, saveFile))
            Next

            Return apps
        End Function

        Public Sub StageApps(apps As IEnumerable(Of CustomAppImport), stagingFolder As String)
            For Each app In apps
                Dim stagedApp = Path.Combine(stagingFolder, app.InstallKey)
                If app.Emulator = "ezwebbrew" Then
                    Dim source = Path.GetDirectoryName(app.EntryFile)
                    Dim sourceRoot = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar) & Path.DirectorySeparatorChar
                    If stagedApp.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase) Then
                        Throw New IOException("Choose a BREW app folder that does not contain the launcher's downloads folder.")
                    End If
                    ' Keep modules, resources, and their relative paths with the MIF.
                    My.Computer.FileSystem.CopyDirectory(source, stagedApp)
                    Continue For
                End If

                Dim usesBinFolder = app.Emulator = "doja" OrElse app.Emulator = "star"
                Dim appFiles = If(usesBinFolder, Path.Combine(stagedApp, "bin"), stagedApp)
                Dim saveFolder = If(usesBinFolder, Path.Combine(stagedApp, "sp"), stagedApp)
                Directory.CreateDirectory(appFiles)
                Directory.CreateDirectory(saveFolder)
                File.Copy(app.EntryFile, Path.Combine(appFiles, Path.GetFileName(app.EntryFile)))
                If app.JarFile IsNot Nothing Then File.Copy(app.JarFile, Path.Combine(appFiles, Path.GetFileName(app.JarFile)))
                If app.SaveFile IsNot Nothing Then File.Copy(app.SaveFile, Path.Combine(saveFolder, Path.GetFileName(app.SaveFile)))
            Next
        End Sub

        Public Sub InstallApps(apps As IEnumerable(Of CustomAppImport), stagingFolder As String, downloadsRoot As String, configFile As String)
            Dim configPath = Path.GetFullPath(configFile)
            Directory.CreateDirectory(Path.GetDirectoryName(configPath))
            Dim entries = If(File.Exists(configPath), File.ReadAllLines(configPath), Array.Empty(Of String)())
            Dim addedEntries = apps.Select(Function(app) app.LibraryEntry)
            Dim updatedConfig = $"{configPath}.{Guid.NewGuid():N}.tmp"
            Dim installed As New List(Of String)()

            Try
                File.WriteAllLines(updatedConfig, entries.Union(addedEntries, StringComparer.OrdinalIgnoreCase))
                For Each app In apps
                    Directory.Move(Path.Combine(stagingFolder, app.InstallKey), Path.Combine(downloadsRoot, app.InstallKey))
                    installed.Add(app.InstallKey)
                Next
                File.Move(updatedConfig, configPath, overwrite:=True)
            Catch
                For Each key In installed
                    Try
                        Directory.Move(Path.Combine(downloadsRoot, key), Path.Combine(stagingFolder, key))
                    Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                        logger.Logger.LogError($"Could not roll back custom app '{key}'.", ex)
                    End Try
                Next
                Throw
            Finally
                If File.Exists(updatedConfig) Then File.Delete(updatedConfig)
            End Try
        End Sub
    End Module
End Namespace
