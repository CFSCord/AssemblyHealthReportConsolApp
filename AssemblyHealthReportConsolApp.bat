@echo off
SETLOCAL ENABLEDELAYEDEXPANSION

REM ============================================================================
REM Assembly Health Report Launcher - External Batch Mode
REM ============================================================================
REM Sets up NX environment and passes arguments to the application
REM ============================================================================

REM ============================================================================
REM SECTION 1: NX ENVIRONMENT CONFIGURATION
REM ============================================================================

SET NX_VERSION=2406
SET UGII_BASE_DIR=C:\Siemens\NX%NX_VERSION%
SET UGII_ROOT_DIR=%UGII_BASE_DIR%

REM Set application directory (where this batch file is located)
SET APP_DIR=%~dp0
SET APP_NAME=AssemblyHealthReportConsolApp
SET APP_EXE=%APP_DIR%%APP_NAME%.exe

REM ============================================================================
REM SECTION 2: NX PATH AND ENVIRONMENT VARIABLES
REM ============================================================================

REM Add NX directories to PATH
SET PATH=%UGII_BASE_DIR%\NXBIN;%UGII_BASE_DIR%\NXBIN\managed;%PATH%

REM Set NX temporary directory (for syslog, etc.)
IF "%UGII_TMP_DIR%"=="" SET UGII_TMP_DIR=%TEMP%

REM Set user directory
SET UGII_USER_DIR=%APP_DIR%

REM ============================================================================
REM SECTION 3: TEAMCENTER CONFIGURATION (Optional - Managed Mode)
REM ============================================================================
REM Uncomment and configure if using TeamCenter managed mode

REM SET TC_ROOT=C:\Program Files\Siemens\Teamcenter14
REM SET PATH=%TC_ROOT%\bin;%PATH%
REM SET TC_DATA=%USERPROFILE%\Teamcenter

REM ============================================================================
REM SECTION 4: DEFAULT APPLICATION SETTINGS
REM ============================================================================
REM These settings will be passed to the application as default arguments
REM Command-line arguments will override these defaults

REM Part to analyze (can be overridden by first positional argument)
REM SET "DEFAULT_PartToOpen=@DB/2229228/01"

REM Load Options
SET "DEFAULT_LoadOptionsPartLoad=Partially Load Lightweight Display"
REM SET "DEFAULT_LoadOptionsComponents=As Saved"
REM SET "DEFAULT_LoadOptionsSearchDirectories=C:\Parts;D:\Assemblies"

REM Output Paths (supports environment variables like %UGII_TMP_DIR% or ${UGII_TMP_DIR})
REM SET "DEFAULT_ReportPath=%UGII_TMP_DIR%\AssemblyHealthReport_Report.txt"
REM SET "DEFAULT_UsageLogPath=%UGII_TMP_DIR%\AssemblyHealthReport_UsageLog.txt"

REM Configuration Files
REM SET "DEFAULT_ConfigIniPath=%APP_DIR%AssemblyHealthReport.ini"
REM SET "DEFAULT_HelpFilePath=%APP_DIR%AssemblyHealthReportConsolApp.md"

REM Feature Flags
SET "DEFAULT_EnablePartCount=True"
SET "DEFAULT_EnableOpenDiag=False"

REM ============================================================================
REM SECTION 5: BASIC VALIDATION
REM ============================================================================

REM Check if no arguments provided
IF "%~1"=="" (
    ECHO ERROR: Part number is required.
    ECHO.
    ECHO Usage: %~nx0 ^<PartNumber^> [Options]
    ECHO        %~nx0 PartNumber=^<value^> [Options]
    ECHO.
    ECHO Examples:
    ECHO   %~nx0 "C:\Parts\Assembly.prt"
    ECHO   %~nx0 @DB/2229228/02
    ECHO   %~nx0 2229228/02 PartLoadOption="Fully Load"
    ECHO   %~nx0 PartNumber=2229228/02 EnablePartCount=False
    ECHO.
    ECHO For detailed help, run: %~nx0 help
    EXIT /B 1
)

REM Check for help request
IF /I "%~1"=="help" GOTO :ShowHelp
IF /I "%~1"=="/h" GOTO :ShowHelp
IF /I "%~1"=="/?" GOTO :ShowHelp
IF /I "%~1"=="-h" GOTO :ShowHelp
IF /I "%~1"=="--help" GOTO :ShowHelp

REM Check if NX is installed
IF NOT EXIST "%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" (
    ECHO ERROR: NX not found at: %UGII_BASE_DIR%
    ECHO.
    ECHO Please update the NX_VERSION variable in this batch file.
    EXIT /B 1
)

REM Check if application exists
IF NOT EXIST "%APP_EXE%" (
    ECHO ERROR: Application not found at: %APP_EXE%
    ECHO.
    ECHO Please ensure %APP_NAME%.exe is in the same directory as this batch file.
    EXIT /B 1
)

REM ============================================================================
REM SECTION 6: BUILD ARGUMENT LIST
REM ============================================================================
REM Merge default settings with command-line arguments
REM Command-line arguments override defaults

REM Initialize flags to track which settings have been overridden
SET "ARG_PartToOpen="
SET "ARG_PartNumber="
SET "ARG_LoadOptionsPartLoad="
SET "ARG_LoadOptionsComponents="
SET "ARG_LoadOptionsSearchDirectories="
SET "ARG_PartLoadOption="
SET "ARG_EnablePartCount="
SET "ARG_EnableOpenDiag="
SET "ARG_ReportPath="
SET "ARG_UsageLogPath="
SET "ARG_ConfigIniPath="
SET "ARG_IniPath="
SET "ARG_HelpFilePath="

REM Check if first argument is a key-value pair
SET "FIRST_ARG=%~1"
SET "FIRST_IS_KEYVALUE="
ECHO.%FIRST_ARG% | FINDSTR /C:"=" >nul
IF !ERRORLEVEL! EQU 0 (
    SET "FIRST_IS_KEYVALUE=1"
) ELSE (
    REM First argument is positional, mark as provided
    SET "ARG_PartToOpen=1"
)

REM Parse command-line arguments to detect overrides
FOR %%A IN (%*) DO (
    SET "ARG=%%~A"
    
    REM Check if argument contains '='
    ECHO.!ARG! | FINDSTR /C:"=" >nul
    IF !ERRORLEVEL! EQU 0 (
        REM Extract key from key=value
        FOR /F "tokens=1 delims=:=" %%K IN ("!ARG!") DO (
            SET "KEY=%%K"
            IF /I "!KEY!"=="PartToOpen" SET "ARG_PartToOpen=1"
            IF /I "!KEY!"=="PartNumber" SET "ARG_PartNumber=1"
            IF /I "!KEY!"=="LoadOptionsPartLoad" SET "ARG_LoadOptionsPartLoad=1"
            IF /I "!KEY!"=="LoadOptionsComponents" SET "ARG_LoadOptionsComponents=1"
            IF /I "!KEY!"=="LoadOptionsSearchDirectories" SET "ARG_LoadOptionsSearchDirectories=1"
            IF /I "!KEY!"=="PartLoadOption" SET "ARG_PartLoadOption=1"
            IF /I "!KEY!"=="EnablePartCount" SET "ARG_EnablePartCount=1"
            IF /I "!KEY!"=="EnableOpenDiag" SET "ARG_EnableOpenDiag=1"
            IF /I "!KEY!"=="ReportPath" SET "ARG_ReportPath=1"
            IF /I "!KEY!"=="UsageLogPath" SET "ARG_UsageLogPath=1"
            IF /I "!KEY!"=="ConfigIniPath" SET "ARG_ConfigIniPath=1"
            IF /I "!KEY!"=="IniPath" SET "ARG_IniPath=1"
            IF /I "!KEY!"=="HelpFilePath" SET "ARG_HelpFilePath=1"
        )
    )
)

REM Build final argument list by appending defaults
REM Start with empty and add command-line args first
SET "FINAL_ARGS="

REM Add first argument (part to open)
SET "FINAL_ARGS=%~1"

REM Add remaining command-line arguments (shift doesn't work well in batch, so use a counter approach)
SET ARGCOUNT=0
FOR %%A IN (%*) DO (
    SET /A ARGCOUNT+=1
    IF !ARGCOUNT! GTR 1 (
        SET "FINAL_ARGS=!FINAL_ARGS! %%~A"
    )
)

REM Append defaults that weren't overridden
IF NOT DEFINED ARG_PartToOpen (
    IF NOT DEFINED ARG_PartNumber (
        IF DEFINED DEFAULT_PartToOpen (
            SET "FINAL_ARGS=!FINAL_ARGS! PartToOpen="!DEFAULT_PartToOpen!" "
        )
    )
)
IF NOT DEFINED ARG_LoadOptionsPartLoad (
    IF NOT DEFINED ARG_PartLoadOption (
        IF DEFINED DEFAULT_LoadOptionsPartLoad (
            SET "FINAL_ARGS=!FINAL_ARGS! LoadOptionsPartLoad="!DEFAULT_LoadOptionsPartLoad!" "
        )
    )
)
IF NOT DEFINED ARG_LoadOptionsComponents (
    IF DEFINED DEFAULT_LoadOptionsComponents (
        SET "FINAL_ARGS=!FINAL_ARGS! LoadOptionsComponents="!DEFAULT_LoadOptionsComponents!" "
    )
)
IF NOT DEFINED ARG_LoadOptionsSearchDirectories (
    IF DEFINED DEFAULT_LoadOptionsSearchDirectories (
        SET "FINAL_ARGS=!FINAL_ARGS! LoadOptionsSearchDirectories="!DEFAULT_LoadOptionsSearchDirectories!" "
    )
)
IF NOT DEFINED ARG_EnablePartCount (
    IF DEFINED DEFAULT_EnablePartCount (
        SET "FINAL_ARGS=!FINAL_ARGS! EnablePartCount=!DEFAULT_EnablePartCount! "
    )
)
IF NOT DEFINED ARG_EnableOpenDiag (
    IF DEFINED DEFAULT_EnableOpenDiag (
        SET "FINAL_ARGS=!FINAL_ARGS! EnableOpenDiag=!DEFAULT_EnableOpenDiag! "
    )
)
IF NOT DEFINED ARG_ReportPath (
    IF DEFINED DEFAULT_ReportPath (
        SET "FINAL_ARGS=!FINAL_ARGS! ReportPath="!DEFAULT_ReportPath!" "
    )
)
IF NOT DEFINED ARG_UsageLogPath (
    IF DEFINED DEFAULT_UsageLogPath (
        SET "FINAL_ARGS=!FINAL_ARGS! UsageLogPath="!DEFAULT_UsageLogPath!" "
    )
)
IF NOT DEFINED ARG_ConfigIniPath (
    IF NOT DEFINED ARG_IniPath (
        IF DEFINED DEFAULT_ConfigIniPath (
            SET "FINAL_ARGS=!FINAL_ARGS! ConfigIniPath="!DEFAULT_ConfigIniPath!" "
        )
    )
)
IF NOT DEFINED ARG_HelpFilePath (
    IF DEFINED DEFAULT_HelpFilePath (
        SET "FINAL_ARGS=!FINAL_ARGS! HelpFilePath="!DEFAULT_HelpFilePath!" "
    )
)

REM ============================================================================
REM SECTION 7: SIMPLE MODE DETECTION (for display only)
REM ============================================================================

SET PART_ARG=%~1
SET RUN_MODE=Unknown

REM Simple detection for display purposes only
ECHO.%PART_ARG% | FINDSTR /I /C:".prt" >nul
IF !ERRORLEVEL! EQU 0 (
    SET RUN_MODE=Native
)

ECHO.%PART_ARG% | FINDSTR /B /C:"@DB/" >nul
IF !ERRORLEVEL! EQU 0 (
    SET RUN_MODE=Managed
)

ECHO.%PART_ARG% | FINDSTR /C:"/" >nul
IF !ERRORLEVEL! EQU 0 (
    IF "!RUN_MODE!"=="Unknown" SET RUN_MODE=Managed
)

IF "!RUN_MODE!"=="Unknown" SET RUN_MODE=Native

REM ============================================================================
REM SECTION 8: DISPLAY CONFIGURATION
REM ============================================================================

ECHO ============================================================================
ECHO Assembly Health Report - Starting (External Batch Mode)
ECHO ============================================================================
ECHO.
ECHO Configuration:
ECHO   NX Version:     %NX_VERSION%
ECHO   NX Install:     %UGII_BASE_DIR%
ECHO   Part:           %PART_ARG%
ECHO   Detected Mode:  !RUN_MODE!
ECHO   Application:    %APP_EXE%
ECHO.
ECHO Default Settings Applied:
IF DEFINED DEFAULT_PartLoadOption ECHO   PartLoadOption: !DEFAULT_PartLoadOption!
IF DEFINED DEFAULT_EnablePartCount ECHO   EnablePartCount: !DEFAULT_EnablePartCount!
IF DEFINED DEFAULT_EnableOpenDiag ECHO   EnableOpenDiag: !DEFAULT_EnableOpenDiag!
IF DEFINED DEFAULT_ReportPath ECHO   ReportPath: !DEFAULT_ReportPath!
IF DEFINED DEFAULT_UsageLogPath ECHO   UsageLogPath: !DEFAULT_UsageLogPath!
IF DEFINED DEFAULT_IniPath ECHO   IniPath: !DEFAULT_IniPath!
ECHO.

REM ============================================================================
REM SECTION 9: LAUNCH APPLICATION
REM ============================================================================

ECHO Launching application in external batch mode (no NX UI)...
ECHO.

REM Pass merged arguments to the application
"%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" "%APP_EXE%" !FINAL_ARGS!

REM Capture exit code
SET EXIT_CODE=!ERRORLEVEL!

REM ============================================================================
REM SECTION 10: REPORT RESULTS
REM ============================================================================

ECHO.
ECHO ============================================================================
IF !EXIT_CODE! EQU 0 (
    ECHO Assembly Health Report - Completed Successfully
) ELSE (
    ECHO Assembly Health Report - Failed with Error Code: !EXIT_CODE!
    ECHO.
    ECHO Check the following for error details:
    ECHO   1. Report file ^(see console output above^)
    ECHO   2. NX syslog: %UGII_TMP_DIR%\syslog
    ECHO   3. Usage log: %TEMP%\%APP_NAME%_UsageLog.txt
)
ECHO ============================================================================

EXIT /B !EXIT_CODE!

REM ============================================================================
REM HELP SUBROUTINE
REM ============================================================================

:ShowHelp
ECHO Launching help...
"%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" "%APP_EXE%" help
EXIT /B 0