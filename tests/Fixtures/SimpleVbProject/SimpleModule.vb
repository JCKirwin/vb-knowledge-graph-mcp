Namespace SimpleVbProject

    Public Module SimpleModule

        Public Function Add(a As Integer, b As Integer) As Integer
            Return a + b
        End Function

        Public Sub LogMessage(message As String)
            Console.WriteLine(message)
        End Sub

        Public ReadOnly DefaultTimeout As Integer = 30

    End Module

End Namespace
