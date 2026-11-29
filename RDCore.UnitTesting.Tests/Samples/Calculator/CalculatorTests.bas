Attribute VB_Name = "CalculatorTests"
'@TestModule
Option Explicit

Private initialized As Long

'@ModuleInitialize
Private Sub ModuleInitialize()
    initialized = 0
End Sub

'@TestInitialize
Private Sub TestInitialize()
    initialized = initialized + 1
End Sub

'@TestMethod("Arithmetic")
Public Sub Adds()
    Assert.AreEqual 4, Calculator.Add(2, 2)
End Sub

' a failure: Divide drops the fraction.
'@TestMethod("Arithmetic")
Public Sub DividesKeepingTheFraction()
    Assert.AreEqual 2.5, Calculator.Divide(10, 4), "Divide keeps the fraction"
End Sub

' an error the test does not expect, which ends this test only.
'@TestMethod("Arithmetic")
Public Sub DividesByZero()
    Calculator.Divide 1, 0
End Sub

' the module's state is the one the tests before it left: the error ended its test, not the session.
'@TestMethod("Session")
Public Sub RunsAfterAnError()
    Assert.AreEqual 4, initialized
End Sub

'@TestMethod("Arithmetic")
'@ExpectedError(11)
Public Sub DivisionByZeroRaisesError11()
    Calculator.Divide 1, 0
End Sub

'@TestMethod("Arithmetic")
'@TestCase(1, 2, 3)
'@TestCase(-2, 2, 0)
Public Sub AddsEachRow(ByVal a As Long, ByVal b As Long, ByVal sum As Long)
    Assert.AreEqual sum, Calculator.Add(a, b)
End Sub

'@TestMethod
'@IgnoreTest
Public Sub NotYet()
    Assert.Fail
End Sub
