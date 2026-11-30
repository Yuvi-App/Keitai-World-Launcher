Imports System.IO
Imports System.Diagnostics
Imports System.Reflection
Imports System.Runtime.InteropServices

Namespace My.logger
    Public Class Logger
        Private Shared logFilePath As String = "logs\app_log.txt"
        Public Shared ReadOnly SessionId As String = Guid.NewGuid().ToString("N")

        ' Initialize the logger with a custom log file path (optional)
        Public Shared Sub InitializeLogger(Optional filePath As String = "logs\app_log.txt")
            logFilePath = filePath
        End Sub

        Public Shared Sub LogStartupSession(bootTime As DateTimeOffset)
            Dim assembly = GetType(Logger).Assembly
            Dim fileVersion = assembly.GetCustomAttribute(Of AssemblyFileVersionAttribute)()?.Version
            LogInfo($"========== KWL startup | Session={SessionId} ==========")
            LogInfo($"[Startup] BootTime={bootTime:O}; AppVersion={assembly.GetName().Version}; FileVersion={fileVersion}")
            LogInfo($"[Startup] OS={RuntimeInformation.OSDescription}; Runtime={RuntimeInformation.FrameworkDescription}; Architecture={RuntimeInformation.ProcessArchitecture}; PID={Environment.ProcessId}")
        End Sub

        Public Shared Sub LogShutdownSession(closeTime As DateTimeOffset)
            LogInfo($"[Shutdown] CloseTime={closeTime:O}; Session={SessionId}")
        End Sub

        ' Method to log general messages
        Public Shared Sub LogInfo(message As String)
            Log("INFO", message)
        End Sub

        ' Method to log warnings
        Public Shared Sub LogWarning(message As String)
            Log("WARNING", message)
        End Sub

        ' Method to log errors
        Public Shared Sub LogError(message As String, Optional ex As Exception = Nothing)
            If ex IsNot Nothing Then
                Log("ERROR", $"{message}: {ex.Message}{vbCrLf}{ex.StackTrace}")
            Else
                Log("ERROR", message)
            End If
        End Sub

        ' Core logging method
        Private Shared Sub Log(logType As String, message As String)
            Dim logMessage As String = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logType}] {message}"
            Try
                SyncLock GetType(Logger)
                    File.AppendAllText(logFilePath, logMessage & Environment.NewLine)
                End SyncLock
            Catch ioEx As IOException
                Debug.WriteLine($"Failed to write to log: {ioEx.Message}")
            End Try
        End Sub
    End Class
End Namespace

