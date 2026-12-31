Namespace My
    ' The following events are available for MyApplication:
    ' Startup: Raised when the application starts, before the startup form is created.
    ' Shutdown: Raised after all application forms are closed.  This event is not raised if the application terminates abnormally.
    ' UnhandledException: Raised if the application encounters an unhandled exception.
    ' StartupNextInstance: Raised when launching a single-instance application and the application is already active. 
    ' NetworkAvailabilityChanged: Raised when the network connection is connected or disconnected.

    ' **NEW** ApplyApplicationDefaults: Raised when the application queries default values to be set for the application.

    ' Example:
    ' Private Sub MyApplication_ApplyApplicationDefaults(sender As Object, e As ApplyApplicationDefaultsEventArgs) Handles Me.ApplyApplicationDefaults
    '
    '   ' Setting the application-wide default Font:
    '   e.Font = New Font(FontFamily.GenericSansSerif, 12, FontStyle.Regular)
    '
    '   ' Setting the HighDpiMode for the Application:
    '   e.HighDpiMode = HighDpiMode.PerMonitorV2
    '
    '   ' If a splash dialog is used, this sets the minimum display time:
    '   e.MinimumSplashScreenDisplayTime = 4000
    ' End Sub

    Partial Friend Class MyApplication
        Private Sub MyApplication_Startup(sender As Object, e As Microsoft.VisualBasic.ApplicationServices.StartupEventArgs) Handles Me.Startup
            If Not String.Equals(e.CommandLine.FirstOrDefault(), "--music-player", StringComparison.OrdinalIgnoreCase) Then Return
            Dim player As New MusicPlayerForm()
            If e.CommandLine.Count > 1 Then AddHandler player.Shown, AddressOf OpenMusicPlayerArguments
            Me.MainForm = player
        End Sub

        Private Async Sub OpenMusicPlayerArguments(sender As Object, e As EventArgs)
            Await DirectCast(sender, MusicPlayerForm).OpenFilesAsync(Me.CommandLineArgs.Skip(1).ToArray())
        End Sub

        Private Sub MyApplication_Shutdown(sender As Object, e As EventArgs) Handles Me.Shutdown
            logger.Logger.LogShutdownSession(DateTimeOffset.Now)
        End Sub

        Private Sub MyApplication_ApplyApplicationDefaults(sender As Object, e As Microsoft.VisualBasic.ApplicationServices.ApplyApplicationDefaultsEventArgs) Handles Me.ApplyApplicationDefaults
            ' Prevent Windows bitmap scaling on every monitor. FixedLayout forms
            ' retain the designer's pixel sizes and cancel WinForms DPI resizing.
            ' Use PerMonitor (v1): v2 also enables automatic native child scaling.
            e.HighDpiMode = HighDpiMode.PerMonitor
        End Sub

    End Class
End Namespace
