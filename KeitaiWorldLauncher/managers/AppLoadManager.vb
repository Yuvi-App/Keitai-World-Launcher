Imports System.IO
Imports KeitaiWorldLauncher.My.Models
Imports ReaLTaiizor.Controls
Imports ReaLTaiizor.Forms
Imports ReaLTaiizor.Manager

Namespace My.Managers
    Public Class AppLoadManager
        Public Shared Sub LoadConfigValues(cfg As Dictionary(Of String, String))
            Try
                MainForm.versionCheckUrl = cfg("VersionCheckURL")
                MainForm.updaterVersionCheckUrl = cfg("UpdaterVersionCheckURL")
                MainForm.autoUpdate = Boolean.Parse(cfg("AutoUpdate"))
                MainForm.FirstRun = Boolean.Parse(cfg("FirstRun"))
                MainForm.PolicyAgreement = Boolean.Parse(cfg("PolicyAgreement"))
                MainForm.HomepageURL = cfg("HomepageURL")
                MainForm.gameListUrl = cfg("GamelistURL")
                MainForm.autoUpdateGameList = Boolean.Parse(cfg("AutoUpdateGameList"))
                MainForm.GameTitleLanguage = If(String.Equals(cfg("GameTitleLanguage")?.Trim(), "Japanese", StringComparison.OrdinalIgnoreCase), "Japanese", "English")
                MainForm.HideOriginalApps = Boolean.Parse(cfg("HideOriginalApps"))
                MainForm.machicharaListUrl = cfg("MachiCharalistURL")
                MainForm.autoUpdatemachicharaList = Boolean.Parse(cfg("AutoUpdateMachiCharaList"))
                MainForm.charadenListUrl = cfg("CharaDenlistURL")
                MainForm.autoUpdatecharadenList = Boolean.Parse(cfg("AutoUpdateCharaDenList"))
                MainForm.UseShaderGlass = Boolean.Parse(cfg("UseShaderGlass"))
                MainForm.UseDialPad = Boolean.Parse(cfg("UseDialPad"))
                MainForm.EnableKeitaiWiki = Boolean.Parse(cfg("EnableKeitaiWiki"))
                MainForm.DojaStarHardwareRendering = Boolean.Parse(cfg("DojaStarHardwareRendering"))
                MainForm.DojaStarHighPerformanceEXE = Boolean.Parse(cfg("DojaStarHighPerformanceEXE"))
                MainForm.DefaultDOJASDK = cfg("DefaultDOJASDK")
                MainForm.DefaultSTARSDK = cfg("DefaultSTARSDK")
                MainForm.DefaultJSKYSDK = cfg("DefaultJSKYSDK")
                MainForm.DefaultSOFTBANKSDK = cfg("DefaultSOFTBANKSDK")
                MainForm.DefaultVODAFONESDK = cfg("DefaultVODAFONESDK")
                MainForm.DefaultAIREDGESDK = cfg("DefaultAIREDGESDK")
                MainForm.DefaultEZWEBEZPLUSSDK = cfg("DefaultEZWEBEZPLUSSDK")
                MainForm.DefaultEZWEBEZBREWSDK = cfg("DefaultEZWEBEZBREWSDK")
                MainForm.DefaultFlashSDK = cfg("DefaultFlashSDK")
                MainForm.DOJApath = cfg("DOJAPath")
                MainForm.DOJAEXE = cfg("DOJAEXEPath")
                MainForm.DOJAHideUI = Boolean.Parse(cfg("DOJAHideUI"))
                MainForm.DOJASoundType = cfg("DOJASoundType")
                MainForm.STARpath = cfg("STARPath")
                MainForm.STAREXE = cfg("STAREXEPath")
                MainForm.JSKYpath = cfg("JSKYPath")
                MainForm.JSKYEXE = cfg("JSKYEXEPath")
                MainForm.SOFTBANKpath = cfg("SOFTBANKPath")
                MainForm.SOFTBANKEXE = cfg("SOFTBANKEXEPath")
                MainForm.VODAFONEpath = cfg("VODAFONEPath")
                MainForm.VODAFONEEXE = cfg("VODAFONEEXEPath")
                MainForm.EZWEBEZPLUSpath = cfg("EZWEBEZPLUSpath")
                MainForm.EZWEBEZPLUSEXE = cfg("EZWEBEZPLUSEXEPath")
                MainForm.EZWEBEZBREWpath = cfg("EZWEBEZBREWpath")
                MainForm.EZWEBEZBREWEXE = cfg("EZWEBEZBREWEXEPath")
                MainForm.AIREDGEpath = cfg("AIREDGEPath")
                MainForm.AIREDGEEXE = cfg("AIREDGEEXEPath")
                MainForm.FlashPlayerpath = cfg("FlashPlayerPath")
                MainForm.FlashPlayerEXE = cfg("FlashPlayerEXEPath")
                MainForm.MachiCharapath = cfg("MachiCharaPath")
                MainForm.MachiCharaExe = cfg("MachiCharaEXEPath")
                MainForm.MachiCharaDesktopExe = cfg("MachiCharaDesktopEXEPath")
                MainForm.DefaultMachiCharaLauncher = cfg("DefaultMachiCharaLauncher")
                MainForm.CharaDenpath = cfg("CharaDenPath")
                MainForm.CharaDenExe = cfg("CharaDenEXEPath")
                MainForm.OpenDojapath = cfg("OpenDojaPath")
                MainForm.OpenDojaExe = cfg("OpenDojaEXEPath")
                MainForm.ReMEXApath = cfg("ReMEXAPath")
                MainForm.ReMEXAExe = cfg("ReMEXAEXEPath")
            Catch ex As Exception
                MessageBox.Show("There was an error loading the appconfig.xml values. Please get a new appconfig and try again.")
            End Try
        End Sub
        Public Shared Sub LoadNetworkUIDTerminaID()
            Dim defaultNetworkUID As String = "NULLGWDOCOMO"
            Dim defaultTerminalID As String = "123456789ABCDEF"

            ' Create file if missing
            If Not File.Exists(MainForm.NetworkUIDTxtFile) Then
                File.WriteAllLines(MainForm.NetworkUIDTxtFile, {defaultNetworkUID, defaultTerminalID})
            End If
            Dim lines As New List(Of String)(File.ReadAllLines(MainForm.NetworkUIDTxtFile))
            Dim needsWriteBack As Boolean = False
            ' Ensure at least 2 lines (legacy upgrade)
            While lines.Count < 2
                lines.Add(String.Empty)
                needsWriteBack = True
            End While
            ' Line 1: Network UID
            If Not String.IsNullOrWhiteSpace(lines(0)) Then
                MainForm.NetworkUID = lines(0).Trim()
            Else
                MainForm.NetworkUID = defaultNetworkUID
                lines(0) = defaultNetworkUID
                needsWriteBack = True
            End If
            ' Line 2: Terminal ID
            If Not String.IsNullOrWhiteSpace(lines(1)) Then
                MainForm.TerminalID = lines(1).Trim()
            Else
                MainForm.TerminalID = defaultTerminalID
                lines(1) = defaultTerminalID
                needsWriteBack = True
            End If
            ' Write back only if we fixed something
            If needsWriteBack Then
                File.WriteAllLines(MainForm.NetworkUIDTxtFile, lines)
            End If
        End Sub

        'Migration Script for older AppName
        Public Shared Sub MigrateDownloadsByZipPlusEmulator(
            downloadsFolder As String,
            games As List(Of Game),
            Optional doMove As Boolean = True  ' False = copy instead of move (safer)
        )
            If Not Directory.Exists(downloadsFolder) Then Return

            ' Group by ZipNameNoExt because that's the old folder key
            Dim groups = games.
                Where(Function(g) Not String.IsNullOrWhiteSpace(g.ZIPName)).
                GroupBy(Function(g) Path.GetFileNameWithoutExtension(g.ZIPName), StringComparer.OrdinalIgnoreCase)

            For Each grp In groups
                Dim zipNoExt = grp.Key
                Dim oldFolder = Path.Combine(downloadsFolder, zipNoExt)

                If Not Directory.Exists(oldFolder) Then
                    Continue For
                End If

                ' If only one game uses this ZIPName => unambiguous rename/move
                If grp.Count() = 1 Then
                    Dim g = grp.First()
                    Dim newFolder = Path.Combine(downloadsFolder, $"{zipNoExt}_{g.Emulator}")

                    If Directory.Exists(newFolder) Then
                        ' Already migrated
                        Continue For
                    End If

                    SafeMoveOrCopyFolder(oldFolder, newFolder, doMove)
                    Continue For
                End If

                ' Multiple emulators share the same ZIPName => attempt split by emulator file-type
                For Each g In grp
                    Dim newFolder = Path.Combine(downloadsFolder, $"{zipNoExt}_{g.Emulator}")
                    If Directory.Exists(newFolder) Then Continue For

                    Directory.CreateDirectory(newFolder)

                    ' Move/copy only files relevant to that emulator from the old folder
                    SplitInstallByEmulator(oldFolder, newFolder, g.Emulator, doMove)
                Next

                ' If we moved everything out, old folder may be empty. Leave it, or delete if desired.
            Next
            DeleteEmptyDirectories(downloadsFolder)
        End Sub
        Private Shared Sub SafeMoveOrCopyFolder(src As String, dst As String, doMove As Boolean)
            Directory.CreateDirectory(Path.GetDirectoryName(dst))

            If doMove Then
                Directory.Move(src, dst)
            Else
                CopyDirectoryRecursive(src, dst)
            End If
        End Sub
        Private Shared Sub SplitInstallByEmulator(oldFolder As String, newFolder As String, emulator As String, doMove As Boolean)
            Dim patterns As String() = GetPatternsForEmulator(emulator)
            If patterns.Length = 0 Then Exit Sub

            ' First pass: collect matching files
            Dim matches As New List(Of String)

            For Each pattern In patterns
                matches.AddRange(Directory.EnumerateFiles(oldFolder, pattern, SearchOption.AllDirectories))
            Next

            ' No files for this emulator => do NOT create folder
            If matches.Count = 0 Then Exit Sub

            ' Now we know we need the folder
            Directory.CreateDirectory(newFolder)

            ' Move/copy matches
            For Each filePath In matches.Distinct(StringComparer.OrdinalIgnoreCase)
                Dim rel = Path.GetRelativePath(oldFolder, filePath)
                Dim destPath = Path.Combine(newFolder, rel)
                Directory.CreateDirectory(Path.GetDirectoryName(destPath))

                If doMove Then
                    If File.Exists(destPath) Then Continue For
                    File.Move(filePath, destPath)
                Else
                    If File.Exists(destPath) Then Continue For
                    File.Copy(filePath, destPath)
                End If
            Next
        End Sub
        Private Shared Sub DeleteEmptyDirectories(root As String)
            If Not Directory.Exists(root) Then Exit Sub

            For Each DR In Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).OrderByDescending(Function(d) d.Length)
                Try
                    If Not Directory.EnumerateFileSystemEntries(DR).Any() Then
                        Directory.Delete(DR, recursive:=False)
                    End If
                Catch
                    ' ignore locked/access issues
                End Try
            Next
        End Sub
        Private Shared Function GetPatternsForEmulator(emulator As String) As String()
            Select Case emulator.Trim().ToLowerInvariant()
                Case "doja", "star"
                    Return {"*.jam", "*.jar", "*.sp", "*.scr"}
                Case "jsky", "vodafone", "softbank", "airedge"
                    Return {"*.jad", "*.jar", "*.jam"} ' some packs still include jam
                Case "flash"
                    Return {"*.swf", "*.spl"}
                Case "ezwebbrew"
                    Return {"*.mif", "*.mod", "*.bar", "*.sig"}
                Case Else
                    ' Fallback: move/copy nothing specific
                    Return Array.Empty(Of String)()
            End Select
        End Function
        Private Shared Sub CopyDirectoryRecursive(sourceDir As String, targetDir As String)
            Directory.CreateDirectory(targetDir)

            For Each f In Directory.GetFiles(sourceDir)
                Dim dest = Path.Combine(targetDir, Path.GetFileName(f))
                If Not File.Exists(dest) Then File.Copy(f, dest)
            Next

            For Each d In Directory.GetDirectories(sourceDir)
                CopyDirectoryRecursive(d, Path.Combine(targetDir, Path.GetFileName(d)))
            Next
        End Sub

        'Policy Acknowledgement Load
        Public Function ShowKeitaiWorldLaunchergreement(owner As IWin32Window) As Boolean

            ' --- RealTaiizor Material manager ---
            Dim materialManager As MaterialSkinManager = MaterialSkinManager.Instance
            materialManager.Theme = MaterialSkinManager.Themes.LIGHT

            ' --- Form ---
            Dim frm As New FixedMaterialForm With {
                .Text = "Keitai World Launcher – User Agreement",
                .StartPosition = FormStartPosition.CenterScreen,
                .Sizable = False,
                .TopMost = True,
                .ShowInTaskbar = False,
                .ClientSize = New Size(740, 460) ' wider
            }
            materialManager.AddFormToManage(frm)

            ' Ensure it comes to front even if something else steals focus
            AddHandler frm.Shown,
                Sub()
                    frm.TopMost = True
                    frm.Activate()
                    frm.BringToFront()
                End Sub

            ' --- Background "card" area to help it blend ---
            Dim card As New MaterialCard With {
                .Location = New Point(16, 76),
                .Size = New Size(frm.ClientSize.Width - 32, 320),
                .Padding = New Padding(12)
            }

            ' Use a RichTextBox so it looks like content, not an input box
            Dim rtb As New RichTextBox With {
                .BorderStyle = BorderStyle.None,
                .ReadOnly = True,
                .ScrollBars = RichTextBoxScrollBars.Vertical,
                .DetectUrls = False,
                .BackColor = card.BackColor, ' key: matches the card
                .ForeColor = Color.Black,
                .Font = FixedLayout.CreateFont("Segoe UI", 10.0F),
                .Dock = DockStyle.Fill,
                .Text =
    "By using this software, you acknowledge and agree to the following:

• This software is provided free of use and is offered as-is.
• KeitaiArchive makes no warranties, expressed or implied.
• No personal or identifying information is collected.

For functionality and compatibility purposes, Keitai World Launcher may collect
the following non-personal technical information:

• Java runtime version
• C++ runtime version
• The Appli (application) you load or launch

When connecting to online services, you understand that your IP address
will be transmitted as part of normal network communication. This is
required for server connectivity and is not used for tracking or
identification beyond standard network operation.

Bundled software included with this application (such as emulators,
helpers, or supporting components) may also connect to online services
or transmit your IP address when used, and may collect the same
non-personal technical information described above as part of their
normal operation.

This information is used solely to improve compatibility, debugging,
and preservation efforts.

If you do not agree with these terms, please close the application."
            }

            card.Controls.Add(rtb)

            ' --- Buttons ---
            Dim btnAgree As New MaterialButton With {
                .Text = "I AGREE",
                .Type = MaterialButton.MaterialButtonType.Contained,
                .Size = New Size(120, 36),
                .Location = New Point(frm.ClientSize.Width - 270, frm.ClientSize.Height - 52)
            }

            Dim btnDecline As New MaterialButton With {
                .Text = "DECLINE",
                .Type = MaterialButton.MaterialButtonType.Text,
                .Size = New Size(120, 36),
                .Location = New Point(frm.ClientSize.Width - 140, frm.ClientSize.Height - 52)
            }

            Dim agreed As Boolean = False

            AddHandler btnAgree.Click,
                Sub()
                    agreed = True
                    frm.Close()
                End Sub

            AddHandler btnDecline.Click,
                Sub()
                    agreed = False
                    frm.Close()
                End Sub

            frm.Controls.Add(card)
            frm.Controls.Add(btnAgree)
            frm.Controls.Add(btnDecline)

            frm.ShowDialog(owner)
            frm.Dispose()

            Return agreed
        End Function
    End Class
End Namespace
