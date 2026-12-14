Imports System.IO
Imports System.Net.Http
Imports System.Net.Http.Json
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading

Namespace My.Managers
    Friend Class CharaDenRoom
        Public Property Room As Integer
        Public Property Participants As Integer = -1
        Public Property Capacity As Integer
        Public Property Full As Boolean

        Public ReadOnly Property IsFull As Boolean
            Get
                Return Full OrElse Participants >= Capacity
            End Get
        End Property
    End Class

    Friend Class CharaDenAsset
        Public Property AfdName As String
    End Class

    Friend Class CharaDenRoomEvent
        Inherits CharaDenRoom
        Public Property Type As String
        Public Property Code As String
        Public Property Required As CharaDenAsset()
        Public Property Missing As CharaDenAsset()
    End Class

    Friend Class CharaDenChat
        Private Const Server As String = "afdchat.keitaiarchive.org"
        Private Const Port As Integer = 42000
        Private Shared ReadOnly Api As New HttpClient(New HttpClientHandler With {.AllowAutoRedirect = False}) With {
            .BaseAddress = New Uri($"https://{Server}:{Port}/"),
            .Timeout = TimeSpan.FromSeconds(15)
        }
        Private Shared ReadOnly JsonOptions As New JsonSerializerOptions(JsonSerializerDefaults.Web)

        Private Class TicketResponse
            Public Property Ticket As String
        End Class

        Public Shared Function IdentityProblem(uid As String, tid As String, nickname As String) As String
            If String.IsNullOrWhiteSpace(uid) OrElse uid.Equals("NULLGWDOCOMO", StringComparison.OrdinalIgnoreCase) OrElse
               Not Regex.IsMatch(uid, "\A[A-Za-z0-9_.-]{1,64}\z") OrElse
               String.IsNullOrWhiteSpace(tid) OrElse tid.Equals("123456789ABCDEF", StringComparison.OrdinalIgnoreCase) OrElse
               Not Regex.IsMatch(tid, "\A[A-Za-z0-9]{15}\z") OrElse String.IsNullOrWhiteSpace(nickname) Then
                Return "Set your Network UID, Terminal ID and nickname in Settings → Network to join a chat room."
            End If
            Dim count = 0
            For Each symbol In nickname.Trim().Normalize().EnumerateRunes()
                count += 1
                If count > 24 OrElse Rune.IsControl(symbol) OrElse symbol.Value = &H2028 OrElse symbol.Value = &H2029 OrElse
                    (symbol.Value <> &H200D AndAlso Rune.GetUnicodeCategory(symbol) = Globalization.UnicodeCategory.Format) Then
                    Return "Choose a nickname of up to 24 characters in Settings → Network."
                End If
            Next
            Return Nothing
        End Function

        Public Shared Async Function RoomsAsync(token As CancellationToken) As Task(Of CharaDenRoom())
            Dim rooms = Await Api.GetFromJsonAsync(Of CharaDenRoom())("v1/rooms", token)
            If rooms Is Nothing OrElse rooms.Any(Function(r) r Is Nothing OrElse r.Room < 1 OrElse r.Room > 100 OrElse
                r.Capacity < 1 OrElse r.Participants < 0) OrElse rooms.Select(Function(r) r.Room).Distinct().Count() <> rooms.Length Then
                Throw New InvalidDataException("The server returned an invalid room list.")
            End If
            Return rooms
        End Function

        Public Shared Async Function RequirementsAsync(room As Integer, avatar As String, token As CancellationToken) As Task(Of CharaDenRoomEvent)
            Dim path = $"v1/rooms/{room}/requirements?avatar={Uri.EscapeDataString(avatar)}"
            Dim snapshot = Await Api.GetFromJsonAsync(Of CharaDenRoomEvent)(path, token)
            If snapshot Is Nothing OrElse snapshot.Room <> room OrElse snapshot.Capacity < 1 OrElse snapshot.Participants < 0 OrElse
                snapshot.Required Is Nothing OrElse
                Not snapshot.Required.Any(Function(a) String.Equals(a?.AfdName, avatar, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidDataException("The server did not return the selected avatar for this room.")
            End If
            Return snapshot
        End Function

        Private Shared Async Function RequestTicketAsync(uid As String, room As Integer, token As CancellationToken) As Task(Of String)
            Using response = Await Api.PostAsJsonAsync("kwl/v1/tickets", New With {.uid = uid, .room = room}, token)
                If Not response.IsSuccessStatusCode Then
                    Throw New InvalidDataException($"The chat ticket service returned HTTP {CInt(response.StatusCode)}. Please try joining again.")
                End If
                Dim grant = Await response.Content.ReadFromJsonAsync(Of TicketResponse)(token)
                Dim ticketId As Guid
                If Not Guid.TryParseExact(grant?.Ticket, "D", ticketId) Then
                    Throw New InvalidDataException("The ticket service did not return a valid join ticket.")
                End If
                Return ticketId.ToString("D")
            End Using
        End Function

        Public Shared Function StartInfo(javaFolder As String, jar As String, room As Integer, avatar As String, nickname As String) As ProcessStartInfo
            Dim info As New ProcessStartInfo With {
                .FileName = Path.Combine(javaFolder, "java.exe"),
                .WorkingDirectory = Path.GetDirectoryName(jar),
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardInput = True,
                .StandardInputEncoding = New UTF8Encoding(False),
                .RedirectStandardOutput = True,
                .StandardOutputEncoding = Encoding.UTF8
            }
            For Each value In {"-jar", jar, "--online", "--server", Server, "--port", Port.ToString(),
                               "--room", room.ToString(), "--avatar", avatar, "--nickname", nickname, "--ticket-stdin"}
                info.ArgumentList.Add(value)
            Next
            Return info
        End Function

        Public Shared Async Function RunAsync(info As ProcessStartInfo, uid As String, room As Integer,
                                              onEvent As Func(Of CharaDenRoomEvent, Task), token As CancellationToken) As Task(Of Integer)
            Dim ticket = Await RequestTicketAsync(uid, room, token)
            token.ThrowIfCancellationRequested()
            Using viewer = Process.Start(info)
                If viewer Is Nothing Then Throw New IOException("Charaden Desktop did not start.")
                Using input = viewer.StandardInput
                    Await input.WriteLineAsync(ticket)
                End Using
                ticket = Nothing
                Do
                    Dim line = Await viewer.StandardOutput.ReadLineAsync(token)
                    If line Is Nothing Then Exit Do
                    Dim message = JsonSerializer.Deserialize(Of CharaDenRoomEvent)(line, JsonOptions)
                    If message Is Nothing OrElse (message.Room <> room AndAlso message.Type <> "error") Then
                        Throw New InvalidDataException("Unexpected response from Charaden Desktop.")
                    End If
                    Await onEvent(message)
                Loop
                Await viewer.WaitForExitAsync(token)
                Return viewer.ExitCode
            End Using
        End Function
    End Class
End Namespace
