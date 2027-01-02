#Requires AutoHotkey v2.0
#SingleInstance Force
Persistent
CoordMode "Mouse", "Screen"

global ConfigPath := A_ScriptDir "\claude_timer.ini"
global LogPath := A_ScriptDir "\claude_timer.log"
global ClickX := Number(IniRead(ConfigPath, "Click", "X", 0))
global ClickY := Number(IniRead(ConfigPath, "Click", "Y", 0))
global TargetTime := ""
global IsArmed := false

LogMsg("Script started (AHK v" A_AhkVersion "). Coords=" ClickX "," ClickY)

; Tray menu
tray := A_TrayMenu
tray.Add()
tray.Add("Pick Input Box Coordinates (Click)", (*) => StartCoordPicker())
tray.Add("Show Status", (*) => ShowStatus())
tray.Add("Test Fire Now (Verify Window & Click)", (*) => TestFireNow())
tray.Add("Open Log File", (*) => Run(LogPath))

; First-time setup (if no saved INI coordinates yet)
if (ClickX <= 0 || ClickY <= 0) {
    StartCoordPicker()
}

result := InputBox("Enter your Claude reset time (24-hour HH:MM):", "Claude Reset Timer", "w280 h110")
if (result.Result != "OK" || !RegExMatch(result.Value, "^([01]\d|2[0-3]):([0-5]\d)$", &m)) {
    LogMsg("Cancelled or invalid input: " result.Value)
    MsgBox("Cancelled or invalid time format. Use 24-hour HH:MM (e.g., 09:05 or 18:30).")
    ExitApp
}

target := Format("{:04}{:02}{:02}{:02}{:02}00", A_YYYY, A_MM, A_DD, m[1], m[2])
diffSec := DateDiff(target, A_Now, "Seconds")
if (diffSec <= 0) {
    target := DateAdd(target, 1, "Days")
    diffSec := DateDiff(target, A_Now, "Seconds")
}

TargetTime := target
IsArmed := true
delayMs := (diffSec * 1000) + 5000

SetTimer(SendContinueWork, -delayMs)

statusText := "Armed for " FormatTime(target, "yyyy-MM-dd HH:mm:ss") " at (" ClickX ", " ClickY ")."
LogMsg(statusText)
TrayTip(statusText, "Claude Reset Timer")

StartCoordPicker() {
    global ClickX, ClickY
    ; Give the user a moment to move away from the tray menu
    Sleep 200
    ToolTip("Click directly inside the Claude text box now (Esc cancels)...")

    ; Wait for the next left mouse click anywhere on screen
    if !KeyWait("LButton", "D T15") {
        ToolTip()
        LogMsg("Coordinate picker timed out after 15 seconds.")
        MsgBox("Timed out waiting for a click. Try again from the tray menu.", "Pick Coordinates")
        return
    }

    MouseGetPos(&mx, &my)
    ToolTip()
    ClickX := mx
    ClickY := my
    IniWrite(ClickX, ConfigPath, "Click", "X")
    IniWrite(ClickY, ConfigPath, "Click", "Y")
    LogMsg("Saved coordinates: " ClickX "," ClickY)
    TrayTip("Saved coordinates (" ClickX ", " ClickY ") to claude_timer.ini.", "Claude Reset Timer")
}

SendContinueWork(isTest := false) {
    global IsArmed, ClickX, ClickY
    LogMsg((isTest ? "[TEST] " : "") "Timer fired. Checking for Claude window...")

    if (ClickX <= 0 || ClickY <= 0) {
        LogMsg("ERROR: No coordinates configured.")
        MsgBox("No coordinates saved yet. Use 'Pick Input Box Coordinates (Click)' from the tray menu.")
        return
    }

    hwnd := WinExist("Claude")
    if !hwnd {
        LogMsg("ERROR: Claude window not found.")
        MsgBox("Claude window not found. Check claude_timer.log.")
        if !isTest
            ExitApp
        return
    }

    WinActivate(hwnd)
    if !WinWaitActive(hwnd, , 3) {
        LogMsg("ERROR: Could not activate Claude window (hwnd=" hwnd ").")
        MsgBox("Could not activate Claude window. Check claude_timer.log.")
        if !isTest
            ExitApp
        return
    }

    Click ClickX, ClickY
    Sleep 150
    SendText("continue work")
    Send("{Enter}")

    IsArmed := false
    LogMsg("SUCCESS: Activated hwnd=" hwnd ", clicked " ClickX "," ClickY ", sent 'continue work' + Enter.")
    if !isTest {
        TrayTip("Sent 'continue work' and logged result.", "Claude Reset Timer")
        Sleep 1500
        ExitApp
    }
}

TestFireNow() {
    LogMsg("Manual test triggered from tray.")
    SendContinueWork(true)
}

ShowStatus() {
    msg := "Armed: " (IsArmed ? "Yes" : "No")
        . "`nTarget: " (TargetTime != "" ? FormatTime(TargetTime, "yyyy-MM-dd HH:mm:ss") : "None")
        . "`nCoordinates: " ClickX ", " ClickY
        . "`nConfig: " ConfigPath
        . "`nLog: " LogPath
    MsgBox(msg, "Claude Reset Timer Status")
}

LogMsg(text) {
    line := FormatTime(A_Now, "yyyy-MM-dd HH:mm:ss") " | " text "`n"
    try FileAppend(line, LogPath, "UTF-8")
}

Esc:: {
    LogMsg("Exited via Esc kill switch.")
    ExitApp
}