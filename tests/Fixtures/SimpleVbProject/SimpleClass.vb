Namespace SimpleVbProject

    Public Class SimpleClass

        Private _name As String
        Private _age As Integer

        Public Property Age As Integer
            Get
                Return _age
            End Get
            Set(value As Integer)
                _age = value
            End Set
        End Property

        Public Sub New(name As String)
            _name = name
        End Sub

        Public Function GetName() As String
            Return _name
        End Function

        Public Sub SetName(value As String)
            _name = value
        End Sub

        Private Function CalculateHash() As Integer
            Return _name.GetHashCode()
        End Function

    End Class

End Namespace
