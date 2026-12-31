Imports System.Buffers.Binary
Imports System.IO
Imports System.IO.Compression
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading

Namespace My.Managers
    Friend Class MldTrack
        Public ReadOnly Data As Byte()
        Public ReadOnly Sources As New List(Of String)
        Public ReadOnly Title As String

        Public Sub New(bytes As Byte())
            Data = bytes
            Dim headerEnd = 10 + CInt(BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(8)))
            Dim pos = 13
            While pos <= headerEnd - 6
                Dim size = CInt(BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(pos + 4)))
                If size > headerEnd - pos - 6 Then Exit While
                If BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos)) = &H7469746CUI Then
                    Title = CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(bytes, pos + 6, size).Trim(ChrW(0)).Trim()
                    Exit While
                End If
                pos += size + 6
            End While
        End Sub

        Public Overrides Function ToString() As String
            Return String.Join("  /  ", Sources)
        End Function
    End Class

    Friend Class MldScanResult
        Public ReadOnly Tracks As New List(Of MldTrack)
        Public ReadOnly Warnings As New List(Of String)
        Private ReadOnly byDigest As New Dictionary(Of String, MldTrack)
        Private storedBytes As Long

        Friend Sub Add(data As Byte(), source As String)
            Dim digest = Convert.ToHexString(SHA256.HashData(data))
            Dim track As MldTrack = Nothing
            If Not byDigest.TryGetValue(digest, track) Then
                If storedBytes + data.Length > 128L * 1024 * 1024 Then
                    Throw New InvalidDataException("The track list has reached its 128 MiB memory limit.")
                End If
                track = New MldTrack(data)
                byDigest.Add(digest, track)
                Tracks.Add(track)
                storedBytes += data.Length
            End If
            track.Sources.Add(source)
        End Sub
    End Class

    Friend Module MldScanner
        Private Const BlockSize As Integer = 64 * 1024
        Private Const MaxTrackBytes As Integer = 32 * 1024 * 1024

        Friend Function Scan(files As IEnumerable(Of String), token As CancellationToken) As MldScanResult
            Dim result As New MldScanResult()
            For Each fileName In files
                token.ThrowIfCancellationRequested()
                Dim label = Path.GetFileName(fileName)
                Try
                    Using input As New FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                        Dim signature(3) As Byte
                        Dim count = input.ReadAtLeast(signature, 4, throwOnEndOfStream:=False)
                        input.Position = 0
                        Dim isZip = count = 4 AndAlso signature(0) = &H50 AndAlso signature(1) = &H4B AndAlso
                            ((signature(2) = 3 AndAlso signature(3) = 4) OrElse (signature(2) = 5 AndAlso signature(3) = 6))
                        ' A scratchpad can start with ZIP bytes and still have raw tracks later.
                        If isZip AndAlso Not Path.GetExtension(fileName).Equals(".sp", StringComparison.OrdinalIgnoreCase) Then
                            Using archive As New ZipArchive(input, ZipArchiveMode.Read)
                                For Each entry In archive.Entries
                                    token.ThrowIfCancellationRequested()
                                    If entry.Length < 21 Then Continue For
                                    Try
                                        Using resource = entry.Open()
                                            ScanResource(resource, entry.Length, $"{label} / {entry.FullName}", result, token)
                                        End Using
                                    Catch ex As InvalidDataException
                                        result.Warnings.Add($"{entry.FullName}: {ex.Message}")
                                    End Try
                                Next
                            End Using
                        Else
                            ScanResource(input, input.Length, label, result, token)
                        End If
                    End Using
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is InvalidDataException OrElse TypeOf ex Is UnauthorizedAccessException
                    result.Warnings.Add($"{label}: {ex.Message}")
                End Try
            Next
            Return result
        End Function


        Private Sub ScanResource(input As Stream, length As Long, source As String, result As MldScanResult, token As CancellationToken)
            Dim buffer(CInt(Math.Min(length, BlockSize)) - 1) As Byte
            Dim offset As Long = 0
            Dim count As Integer = 0
            While offset + 8 <= length
                Fill(input, buffer, count, CInt(Math.Min(BlockSize, length - offset)), token)
                Dim cursor = 0
                While cursor <= count - 8
                    token.ThrowIfCancellationRequested()
                    Dim pos = Array.IndexOf(buffer, CByte(&H6D), cursor, count - 7 - cursor)
                    If pos < 0 Then
                        cursor = count - 7
                        Exit While
                    End If
                    cursor = pos + 1
                    If Not IsMelo(buffer, pos) Then Continue While
                    Dim size = 8L + BinaryPrimitives.ReadUInt32BigEndian(buffer.AsSpan(pos + 4))
                    If size < 21 OrElse size > length - offset - pos Then Continue While
                    If size > MaxTrackBytes Then
                        result.Warnings.Add($"{source} @ 0x{offset + pos:X}: candidate exceeds 32 MiB.")
                        Continue While
                    End If
                    ' Compact before reading ahead, including after a false signature.
                    If pos + size > count Then
                        System.Buffer.BlockCopy(buffer, pos, buffer, 0, count - pos)
                        offset += pos
                        count -= pos
                        pos = 0
                        cursor = 1
                        If size > buffer.Length Then Array.Resize(buffer, CInt(size))
                        Fill(input, buffer, count, CInt(size), token)
                    End If
                    If Not HasTrackChunks(buffer, pos, CInt(size)) Then Continue While
                    Dim label = If(pos + offset = 0 AndAlso size = length, source, $"{source} @ 0x{offset + pos:X}")
                    result.Add(buffer.AsSpan(pos, CInt(size)).ToArray(), label)
                    cursor = pos + CInt(size)
                End While
                If cursor = 0 Then Exit While
                count -= cursor
                offset += cursor
                System.Buffer.BlockCopy(buffer, cursor, buffer, 0, count)
            End While
        End Sub

        Private Sub Fill(input As Stream, buffer As Byte(), ByRef count As Integer, target As Integer, token As CancellationToken)
            While count < target
                token.ThrowIfCancellationRequested()
                Dim read = input.Read(buffer, count, Math.Min(target - count, BlockSize))
                If read = 0 Then Throw New EndOfStreamException("The resource ended before its declared length.")
                count += read
            End While
        End Sub

        Private Function IsMelo(data As Byte(), pos As Integer) As Boolean
            Return data(pos) = &H6D AndAlso data(pos + 1) = &H65 AndAlso data(pos + 2) = &H6C AndAlso data(pos + 3) = &H6F
        End Function

        Private Function HasTrackChunks(data As Byte(), start As Integer, size As Integer) As Boolean
            Dim headerSize = CInt(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(start + 8)))
            Dim pos = start + 10 + headerSize
            Dim limit = start + size
            If headerSize < 3 OrElse pos > limit - 8 Then Return False
            Dim expectedTracks = CInt(data(start + 12))
            Dim tracks = 0
            While pos <= limit - 8
                Dim tag = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(pos))
                Select Case tag
                    Case &H74726163UI ' trac
                        tracks += 1
                    Case &H61646174UI ' adat (sample data)
                    Case Else
                        Return False
                End Select
                Dim chunkSize = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(pos + 4))
                If chunkSize > limit - pos - 8 Then Return False
                pos += 8 + CInt(chunkSize)
            End While
            Return pos = limit AndAlso tracks > 0 AndAlso tracks = expectedTracks
        End Function
    End Module
End Namespace
