Attribute VB_Name = "Calculator"
Option Explicit

Public Function Add(ByVal a As Long, ByVal b As Long) As Long
    Add = a + b
End Function

' divides as \ does: 10 \ 4 is 2, and a division by zero raises error 11.
Public Function Divide(ByVal a As Long, ByVal b As Long) As Long
    Divide = a \ b
End Function
