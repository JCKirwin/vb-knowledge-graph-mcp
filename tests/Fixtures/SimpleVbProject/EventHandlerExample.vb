Namespace SimpleVbProject

    Public Class EventSource
        Public Event DataReceived(sender As Object, data As String)

        Public Sub RaiseData(data As String)
            RaiseEvent DataReceived(Me, data)
        End Sub
    End Class

    Public Class EventListener

        Private WithEvents _source As EventSource

        Public Sub New(source As EventSource)
            _source = source
        End Sub

        Private Sub OnDataReceived(sender As Object, data As String) Handles _source.DataReceived
        End Sub

    End Class

End Namespace
