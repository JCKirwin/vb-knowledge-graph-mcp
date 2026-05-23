Imports System.Text
Imports System.Collections.Generic

Namespace SimpleVbProject

    Public Class ImportsUser

        Public Function BuildMessage(parts As List(Of String)) As String
            Dim sb As New StringBuilder()
            For Each part In parts
                sb.Append(part)
            Next
            Return sb.ToString()
        End Function

    End Class

End Namespace
