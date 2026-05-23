Namespace SimpleVbProject

    Public MustInherit Class BaseProcessor
        Public MustOverride Sub Execute()
        Public Overridable Function Validate() As Boolean
            Return True
        End Function
    End Class

    Public Class ConcreteProcessor
        Inherits BaseProcessor
        Implements ISimpleInterface

        Public Overrides Sub Execute()
        End Sub

        Public Function GetValue() As String Implements ISimpleInterface.GetValue
            Return "processed"
        End Function

        Public Sub Process(input As String) Implements ISimpleInterface.Process
        End Sub

        Public ReadOnly Property Status As String Implements ISimpleInterface.Status
            Get
                Return "active"
            End Get
        End Property

    End Class

End Namespace
