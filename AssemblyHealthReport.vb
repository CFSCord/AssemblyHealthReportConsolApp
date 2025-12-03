Option Strict Off
Imports System
Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Windows.Forms
Imports NXOpen
Imports NXOpen.BasePart

Module AssemblyHealthReport

    ' Configuration variables
    Private ConfigIniPath As String = "" ' Path to INI fil. Not Used for now
    Private ReportPath As String = "" ' Output report path. If empty, use default temp dir. Can use Enviroment Variables %UGII_TMP_DIR% or ${UGII_TMP_DIR}
    Private UsageLogPath As String = "" ' Usage log path. If empty, use default temp dir.
    Private HelpFilePath As String = ""
    Private PartToOpen As String = ""
    ' Private LoadOptionsComponents As String = "" ' All, StructureOnly, As Saved, ...
    Private LoadOptionsPartLoad As String = "" ' String for SelectedLoadOption
    Private LoadOptionsSearchDirectories As String = "" ' If Not Blake and Native
    Private SelectedLoadOption As NXOpen.LoadOptions.LoadOption = LoadOptions.LoadOption.PartiallyLoadLightweightDisplay
    Private EnablePartCount As Boolean = True
    Private EnableOpenDiag As Boolean = False
    Private TotalPartCount As Integer = 0
    Private OutputWriter As StreamWriter = Nothing


    ' Custom enum to replace BlockStyler.Enumeration
    Public Enum LoadOptionPartLoadEnum
        MinimallyLoadLightweightDisplay
        PartiallyLoadLightweightDisplay
        FullyLoadLightweightDisplay
        PartiallyLoad
        FullyLoad
    End Enum

    Sub Main()
        Try
            ' Get command-line arguments
            Dim args As String() = Environment.GetCommandLineArgs()

            ' DEBUG: Show what we received
            Console.WriteLine("=== DEBUG: Command Line Arguments ===")
            Console.WriteLine("Total arguments: " & args.Length)
            For i As Integer = 0 To args.Length - 1
                Console.WriteLine("  args(" & i & ") = [" & args(i) & "]")
            Next
            Console.WriteLine("=====================================")
            Console.WriteLine("")

            ' When run through run_dotnet_nxopen.exe:
            ' args(0) = path to run_dotnet_nxopen.exe (or our exe if run directly)
            ' args(1) = path to our .exe (when through wrapper) OR first arg (if direct)
            ' args(2+) = actual arguments (when through wrapper)

            ' Determine starting index for actual arguments
            Dim startIndex As Integer = 1

            ' Check if being run through run_dotnet_nxopen
            If args.Length > 1 AndAlso args(1).ToLower().Contains("assemblyhealthreport") AndAlso args(1).ToLower().EndsWith(".exe") Then
                ' args(1) is our exe path, so real args start at index 2
                startIndex = 2
                Console.WriteLine("Detected run_dotnet_nxopen wrapper - arguments start at index 2")
            Else
                ' Running directly, args start at index 1
                startIndex = 1
                Console.WriteLine("Direct execution detected - arguments start at index 1")
            End If

            Console.WriteLine("Using startIndex: " & startIndex)
            Console.WriteLine("")

            ' Check for help request
            If args.Length > startIndex Then
                Dim firstArg As String = args(startIndex).Trim().ToLower()
                If firstArg = "help" OrElse firstArg = "/h" OrElse firstArg = "/?" OrElse firstArg = "-h" OrElse firstArg = "--help" Then
                    ShowHelp()
                    Return
                End If
            End If

            ' Check if we have enough arguments
            If args.Length < startIndex + 1 Then
                Console.WriteLine("ERROR: Not enough arguments.")
                Console.WriteLine("Expected at least " & (startIndex + 1) & " arguments, got " & args.Length)
                ShowUsage()
                Environment.Exit(1)
                Return
            End If

            ' Parse command-line arguments starting from correct index
            ParseCommandLineArguments(args, startIndex)

            ' Validate part number
            If String.IsNullOrEmpty(PartToOpen) Then
                Console.WriteLine("ERROR: Part number is required.")
                Console.WriteLine("PartToOpen is empty after parsing.")
                ShowUsage()
                Environment.Exit(1)
                Return
            End If

            Console.WriteLine("Part to open: " & PartToOpen)
            Console.WriteLine("")

            ' Set default paths if not provided
            SetDefaultPaths()

            ' Load configuration from INI file (if exists)
            LoadConfiguration()

            ' Log usage
            LogUsage()

            ' Run the assembly health report
            Dim errorCode As Integer = RunAssemblyHealthReport()

            ' Close output writer
            If OutputWriter IsNot Nothing Then
                OutputWriter.Close()
            End If

            Environment.Exit(errorCode)

        Catch ex As Exception
            Console.WriteLine("FATAL ERROR: " & ex.Message)
            Console.WriteLine(ex.ToString())
            If OutputWriter IsNot Nothing Then
                OutputWriter.WriteLine("FATAL ERROR: " & ex.Message)
                OutputWriter.WriteLine(ex.ToString())
                OutputWriter.Close()
            End If
            Environment.Exit(1)
        End Try
    End Sub

    Private Sub ShowUsage()
        Console.WriteLine("Assembly Health Report - NXOpen Batch Tool")
        Console.WriteLine("===========================================")
        Console.WriteLine("")
        Console.WriteLine("USAGE:")
        Console.WriteLine("  AssemblyHealthReportConsolApp.bat <PartNumber> [Options]")
        Console.WriteLine("")
        Console.WriteLine("EXAMPLES:")
        Console.WriteLine("  Native mode:")
        Console.WriteLine("    AssemblyHealthReportConsolApp.bat 12345-A.prt")
        Console.WriteLine("    AssemblyHealthReportConsolApp.bat C:\Parts\Assembly.prt")
        Console.WriteLine("")
        Console.WriteLine("  Managed mode:")
        Console.WriteLine("    AssemblyHealthReportConsolApp.bat @DB/2229228/02")
        Console.WriteLine("    AssemblyHealthReportConsolApp.bat 2229228/02")
        Console.WriteLine("")
        Console.WriteLine("OPTIONS (Key=Value or Key:Value format):")
        Console.WriteLine("  PartNumber=<value>           Part to analyze")
        Console.WriteLine("  PartLoadOption=<value>       Load option (see below)")
        Console.WriteLine("  EnablePartCount=True|False   Enable part counting (default: True)")
        Console.WriteLine("  EnableOpenDiag=True|False    Enable DIAG component loading (default: False)")
        Console.WriteLine("  ReportPath=<path>            Output report path (default: temp directory)")
        Console.WriteLine("  UsageLogPath=<path>          Usage log path (default: temp directory)")
        Console.WriteLine("  IniPath=<path>               Config file path (default: exe directory)")
        Console.WriteLine("")
        Console.WriteLine("LOAD OPTIONS:")
        Console.WriteLine("  - Minimally Load Lightweight Display")
        Console.WriteLine("  - Partially Load Lightweight Display (default)")
        Console.WriteLine("  - Fully Load Lightweight Display")
        Console.WriteLine("  - Partially Load")
        Console.WriteLine("  - Fully Load")
        Console.WriteLine("")
        Console.WriteLine("For detailed help, run: AssemblyHealthReportConsolApp.bat help")
    End Sub

    Private Sub ShowHelp()
        Console.WriteLine("Displaying help documentation...")
        Console.WriteLine("")

        ' Set help file path
        Dim exePath As String = System.Reflection.Assembly.GetExecutingAssembly().Location
        Dim exeDir As String = Path.GetDirectoryName(exePath)
        Dim exeName As String = Path.GetFileNameWithoutExtension(exePath)
        HelpFilePath = Path.Combine(exeDir, exeName & ".md")

        If Not File.Exists(HelpFilePath) Then
            Console.WriteLine("WARNING: Help file not found at: " & HelpFilePath)
            Console.WriteLine("")
            Console.WriteLine("HELP FILE SETUP:")
            Console.WriteLine("Create a markdown file with the name and location:")
            Console.WriteLine("  " & HelpFilePath)
            Console.WriteLine("")
            Console.WriteLine("Or specify a custom help file location using:")
            Console.WriteLine("  HelpFilePath=<path>")
            Console.WriteLine("")
            ShowUsage()
            Return
        End If

        ' Display help content to console
        Try
            Dim helpContent As String = File.ReadAllText(HelpFilePath)
            Console.WriteLine(helpContent)
            Console.WriteLine("")
        Catch ex As Exception
            Console.WriteLine("ERROR: Could not read help file: " & ex.Message)
        End Try

        ' Try to open help file in default markdown viewer
        Try
            Process.Start(HelpFilePath)
            Console.WriteLine("Opening help file in default markdown viewer...")
        Catch ex As Exception
            Console.WriteLine("Note: Could not launch default markdown viewer.")
        End Try
    End Sub

    Private Sub ParseCommandLineArguments(args As String(), startIndex As Integer)
        ' Parse all arguments starting from startIndex
        For i As Integer = startIndex To args.Length - 1
            Dim arg As String = args(i).Trim()

            Console.WriteLine("Parsing arg(" & i & "): [" & arg & "]")

            ' Check if it's a key-value pair
            Dim separator As Integer = -1
            If arg.Contains("=") Then
                separator = arg.IndexOf("=")
            ElseIf arg.Contains(":") AndAlso Not arg.Contains(":\") Then
                ' Only treat as key:value if it's not a Windows path
                separator = arg.IndexOf(":")
            End If

            If separator > 0 Then
                ' Parse as key-value pair
                Dim key As String = arg.Substring(0, separator).Trim().ToLower()
                Dim value As String = arg.Substring(separator + 1).Trim(""""c)

                Console.WriteLine("  Detected key=value: key=[" & key & "] value=[" & value & "]")

                Select Case key
                    Case "partnumber", "part"
                        PartToOpen = value
                    Case "inipath", "ini"
                        ConfigIniPath = value
                    Case "reportpath", "report"
                        ReportPath = value
                    Case "usagelogpath", "usagelog", "log"
                        UsageLogPath = value
                    Case "partloadoption", "loadoption"
                        SelectedLoadOption = ParseLoadOption(value)
                    Case "enablepartcount", "partcount"
                        Boolean.TryParse(value, EnablePartCount)
                    Case "enableopendiag", "opendiag"
                        Boolean.TryParse(value, EnableOpenDiag)
                    Case "helpfilepath", "helpfile"
                        HelpFilePath = value
                End Select
            Else
                ' First non-key-value argument is the part number
                If String.IsNullOrEmpty(PartToOpen) Then
                    PartToOpen = arg
                    Console.WriteLine("  Set as part number: [" & PartToOpen & "]")
                End If
            End If
        Next

        Console.WriteLine("")
        Console.WriteLine("After parsing: PartToOpen = [" & PartToOpen & "]")
        Console.WriteLine("")
    End Sub

    Private Sub SetDefaultPaths()
        Dim exePath As String = System.Reflection.Assembly.GetExecutingAssembly().Location
        Dim exeDir As String = Path.GetDirectoryName(exePath)
        Dim exeName As String = Path.GetFileNameWithoutExtension(exePath)
        Dim tempDir As String = Path.GetTempPath()
        Dim timestamp As String = DateTime.Now.ToString("yyyyMMdd_HHmmss")

        ' Default INI path (exe directory)
        If String.IsNullOrEmpty(ConfigIniPath) Then
            ConfigIniPath = Path.Combine(exeDir, exeName & ".ini")
        End If

        ' Default Help File path
        If String.IsNullOrEmpty(HelpFilePath) Then
            HelpFilePath = Path.Combine(exeDir, exeName & ".md")
        End If

        ' Default Report path (temp directory with timestamp)
        If String.IsNullOrEmpty(ReportPath) Then
            ReportPath = Path.Combine(tempDir, exeName & "_Report_" & timestamp & ".txt")
        End If

        ' Default Usage Log path (temp directory)
        If String.IsNullOrEmpty(UsageLogPath) Then
            UsageLogPath = Path.Combine(tempDir, exeName & "_UsageLog.txt")
        End If

    End Sub

    Private Sub LoadConfiguration()
        ' Only read INI if it exists - do not create it
        If Not File.Exists(ConfigIniPath) Then
            Console.WriteLine("Info: No INI file found. Using default settings.")
            Console.WriteLine("      INI file path: " & ConfigIniPath)
            Return
        End If

        ' Read INI file
        Try
            Console.WriteLine("Loading configuration from: " & ConfigIniPath)
            Dim lines As String() = File.ReadAllLines(ConfigIniPath)
            For Each line As String In lines
                If line.Contains("=") AndAlso Not line.TrimStart().StartsWith(";") AndAlso Not String.IsNullOrWhiteSpace(line) AndAlso Not line.TrimStart().StartsWith("#") Then
                    Dim parts As String() = line.Split("="c)
                    If parts.Length = 2 Then
                        Dim key As String = parts(0).Trim().ToUpper()
                        Dim value As String = parts(1).Trim()

                        Select Case key
                            Case "PARTLOADOPTION"
                                SelectedLoadOption = ParseLoadOption(value)
                            Case "ENABLEPARTCOUNT"
                                Boolean.TryParse(value, EnablePartCount)
                            Case "ENABLEOPENDIAG"
                                Boolean.TryParse(value, EnableOpenDiag)
                            Case "REPORTPATH"
                                If Not String.IsNullOrEmpty(value) Then ReportPath = value
                            Case "USAGELOGPATH"
                                If Not String.IsNullOrEmpty(value) Then UsageLogPath = value
                        End Select
                    End If
                End If
            Next
        Catch ex As Exception
            Console.WriteLine("WARNING: Could not read INI file. Using defaults.")
            Console.WriteLine("         Error: " & ex.Message)
        End Try
    End Sub

    Private Function ParseLoadOption(optionString As String) As NXOpen.LoadOptions.LoadOption
        Select Case optionString.Trim().ToUpper()
            Case "MINIMALLY LOAD LIGHTWEIGHT DISPLAY", "MINIMALLYLOADLIGHTWEIGHTDISPLAY"
                Return LoadOptions.LoadOption.MinimallyLoadLightweightDisplay
            Case "PARTIALLY LOAD LIGHTWEIGHT DISPLAY", "PARTIALLYLOADLIGHTWEIGHTDISPLAY"
                Return LoadOptions.LoadOption.PartiallyLoadLightweightDisplay
            Case "FULLY LOAD LIGHTWEIGHT DISPLAY", "FULLYLOADLIGHTWEIGHTDISPLAY"
                Return LoadOptions.LoadOption.FullyLoadLightweightDisplay
            Case "PARTIALLY LOAD", "PARTIALLYLOAD"
                Return LoadOptions.LoadOption.PartiallyLoad
            Case "FULLY LOAD", "FULLYLOAD"
                Return LoadOptions.LoadOption.FullyLoad
            Case Else
                Console.WriteLine("WARNING: Unknown load option '" & optionString & "'. Using default: Partially Load Lightweight Display")
                Return LoadOptions.LoadOption.PartiallyLoadLightweightDisplay
        End Select
    End Function

    Private Function GetLoadOptionString(loadOption As NXOpen.LoadOptions.LoadOption) As String
        Select Case loadOption
            Case LoadOptions.LoadOption.MinimallyLoadLightweightDisplay
                Return "Minimally Load Lightweight Display"
            Case LoadOptions.LoadOption.PartiallyLoadLightweightDisplay
                Return "Partially Load Lightweight Display"
            Case LoadOptions.LoadOption.FullyLoadLightweightDisplay
                Return "Fully Load Lightweight Display"
            Case LoadOptions.LoadOption.PartiallyLoad
                Return "Partially Load"
            Case LoadOptions.LoadOption.FullyLoad
                Return "Fully Load"
            Case Else
                Return "Unknown"
        End Select
    End Function

    Private Sub LogUsage()
        Try
            Dim logEntry As New StringBuilder()
            logEntry.AppendLine("===========================================")
            logEntry.AppendLine("Timestamp: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            logEntry.AppendLine("User: " & SystemInformation.UserName)
            logEntry.AppendLine("Computer: " & SystemInformation.ComputerName)
            logEntry.AppendLine("Domain: " & SystemInformation.UserDomainName)
            logEntry.AppendLine("Part: " & PartToOpen)
            logEntry.AppendLine("Load Option: " & GetLoadOptionString(SelectedLoadOption))
            logEntry.AppendLine("Report Path: " & ReportPath)
            logEntry.AppendLine("===========================================")

            File.AppendAllText(UsageLogPath, logEntry.ToString())
        Catch ex As Exception
            Console.WriteLine("WARNING: Could not write to usage log.")
            Console.WriteLine("         Error: " & ex.Message)
        End Try
    End Sub

    Private Sub WriteLine(message As String)
        If OutputWriter IsNot Nothing Then
            OutputWriter.WriteLine(message)
        End If
        Console.WriteLine(message)
    End Sub

    Private Sub WriteFullline(message As String)
        If OutputWriter IsNot Nothing Then
            OutputWriter.WriteLine(message)
        End If
        Console.WriteLine(message)
    End Sub

    Private Function RunAssemblyHealthReport() As Integer
        Dim errorCode As Integer = 0
        Dim theSession As NXOpen.Session = Nothing
        Dim basePart1 As NXOpen.BasePart = Nothing

        Try
            ' Initialize output writer
            OutputWriter = New StreamWriter(ReportPath, False)

            theSession = NXOpen.Session.GetSession()

            ' Get syslog path
            Dim syslogPath As String = GetSyslogPath()

            ' Normalize part identifier
            Dim partIdentifier As String = NormalizePartIdentifier(PartToOpen)

            WriteLine("===========================================")
            WriteLine("Assembly Health Report")
            WriteLine("===========================================")
            WriteLine("")
            WriteLine("User: " & SystemInformation.UserName)
            WriteLine("Date: " & DateTime.Now.ToShortDateString() & " " & DateTime.Now.ToShortTimeString())
            WriteLine("Computer ID: " & SystemInformation.ComputerName)
            WriteLine("Domain: " & SystemInformation.UserDomainName)
            WriteLine("")
            WriteLine("Assembly ID: " & partIdentifier)
            WriteLine("Load Option: " & GetLoadOptionString(SelectedLoadOption))
            WriteLine("NX Syslog: " & syslogPath)
            WriteLine("")

            Dim StopwatchDisplay As New Stopwatch
            StopwatchDisplay.Start()

            ' Get current load options to reset after program runs
            Dim CurrentLoadOption As LoadOptions.LoadOption = theSession.Parts.LoadOptions.PartLoadOption
            Dim CurrentLoadComponents As LoadOptions.LoadComponents = theSession.Parts.LoadOptions.ComponentsToLoad

            ' Set structure only for initial load
            SetLoadOptions(NXOpen.LoadOptions.LoadOption.PartiallyLoadLightweightDisplay, NXOpen.LoadOptions.LoadComponents.None)

            WriteFullline("******* Assembly Load Time *******")

            ' Time to load Assembly
            Dim StopwatchLoad As New Stopwatch
            StopwatchLoad.Start()

            ' Open the part
            Dim partLoadStatus1 As NXOpen.PartLoadStatus = Nothing

            If partIdentifier.StartsWith("@DB/") Then
                ' Managed mode
                WriteLine("Detected managed mode (TeamCenter)")
                theSession.Parts.SetNonmasterSeedPartData(partIdentifier)
            Else
                ' Native mode
                WriteLine("Detected native mode (file system)")
            End If

            basePart1 = theSession.Parts.OpenActiveDisplay(partIdentifier, NXOpen.DisplayPartOption.ReplaceExisting, partLoadStatus1)
            partLoadStatus1.Dispose()

            Dim workPart As NXOpen.Part = theSession.Parts.Work
            theSession.ApplicationSwitchImmediate("UG_APP_MODELING")

            ' Set load options to user choice
            SetLoadOptions(SelectedLoadOption, NXOpen.LoadOptions.LoadComponents.All)

            ' Open all the components within assembly
            OpenComponents(basePart1)

            StopwatchLoad.Stop()
            WriteFullline(basePart1.Name & " = " & StopwatchLoad.Elapsed.ToString())

            ' Part count info
            If EnablePartCount Then
                WriteLine("")
                WriteFullline("******* Part Count Info *******")
                Dim StopwatchRefSet As New Stopwatch
                StopwatchRefSet.Start()

                Dim c As Assemblies.Component = basePart1.ComponentAssembly.RootComponent
                WriteLine(basePart1.Name & " contains " & c.GetChildren.Length.ToString() & " sub-assemblies")

                TotalPartCount = 0
                AssemblyTreeCrawl(c, "")

                StopwatchRefSet.Stop()
                ' Add one for assembly
                TotalPartCount += 1
                WriteFullline("")
                WriteLine("Total part count: " & TotalPartCount.ToString())
                WriteFullline("")
                WriteFullline("Time to get part count info: " & StopwatchRefSet.Elapsed.ToString())
            End If

            StopwatchDisplay.Stop()
            WriteFullline("")
            WriteFullline("Total execution time: " & StopwatchDisplay.Elapsed.ToString())

            ' Reset load options
            SetLoadOptions(CurrentLoadOption, CurrentLoadComponents)

            WriteLine("")
            WriteLine("===========================================")
            WriteLine("Report completed successfully")
            WriteLine("Report saved to: " & ReportPath)
            WriteLine("Usage log saved to: " & UsageLogPath)
            WriteLine("===========================================")

        Catch ex As Exception
            errorCode = 1
            WriteLine("")
            WriteLine("ERROR: " & ex.Message)
            WriteLine("")
            WriteLine("TROUBLESHOOTING:")
            WriteLine("  1. Check NX syslog for detailed error information")
            WriteLine("  2. Verify part exists and is accessible")
            WriteLine("  3. Ensure proper TeamCenter login (for managed parts)")
            WriteLine("  4. Check NX environment variables are set correctly")
            WriteLine("")
            WriteLine("Full error details:")
            WriteLine(ex.ToString())
            Console.WriteLine("ERROR: " & ex.Message)
            Console.WriteLine("See report file for details: " & ReportPath)
        Finally
            ' ====================================================================
            ' CLEANUP: Close all parts and exit NX session
            ' ====================================================================
            Try
                WriteLine("")
                WriteLine("******* Cleanup *******")

                If theSession IsNot Nothing Then
                    ' Get list of all open parts before closing
                    Dim openParts As PartCollection = theSession.Parts
                    Dim partCount As Integer = 0

                    ' Count open parts
                    For Each part As BasePart In openParts
                        partCount += 1
                    Next

                    WriteLine("Closing " & partCount.ToString() & " open part(s)...")


                    If partCount > 0 Then
                        Try
                            ' Close all parts at once without saving
                            ' Create responses object
                            Dim resps As NXOpen.PartCloseResponses = theSession.Parts.NewPartCloseResponses()

                            ' Specify close behavior for modified parts
                            Dim closeMod As NXOpen.BasePart.CloseModified = NXOpen.BasePart.CloseModified.CloseModified

                            ' Close all parts using the correct signature
                            theSession.Parts.CloseAll(closeMod, resps)

                            ' Switch to no-part mode
                            theSession.ApplicationSwitchImmediate("UG_APP_NOPART")

                            WriteLine("All parts closed successfully.")

                            ' Dispose response object
                            resps.Dispose()

                            ' Clear references
                            openParts = Nothing
                            partCount = 0

                        Catch closeEx As Exception
                            WriteLine("  Warning: Error closing parts: " & closeEx.Message)
                        End Try
                    Else
                        WriteLine("No parts open to close.")
                    End If
                    
                    WriteLine("")
                    WriteLine("Cleanup complete.")
                    
                End If
                
            Catch cleanupEx As Exception
                WriteLine("WARNING: Error during cleanup: " & cleanupEx.Message)
                Console.WriteLine("WARNING: Error during cleanup: " & cleanupEx.Message)
            End Try
        End Try

        Return errorCode
    End Function

    Private Function GetSyslogPath() As String
        Try
            Dim syslogDir As String = Environment.GetEnvironmentVariable("UGII_TMP_DIR")
            If String.IsNullOrEmpty(syslogDir) Then
                syslogDir = Path.GetTempPath()
            End If
            Return Path.Combine(syslogDir, "syslog")
        Catch ex As Exception
            Return "Unknown (error detecting syslog path)"
        End Try
    End Function

    Private Function NormalizePartIdentifier(partInput As String) As String
        ' Handle different input formats
        If partInput.StartsWith("@DB/") Then
            ' Already in managed format
            Return partInput
        ElseIf partInput.ToUpper().EndsWith(".PRT") Then
            ' Native format with extension
            Return partInput
        ElseIf partInput.Contains("/") AndAlso Not partInput.Contains("\") Then
            ' Format: 2229228/02 -> @DB/2229228/02 (assume managed for now)
            Return "@DB/" & partInput
        ElseIf partInput.Contains("-") Then
            ' Native format without extension: 12345-A -> 12345-A.prt
            Return partInput & ".prt"
        Else
            ' Just part number: 12345 -> Let NX handle it
            Return partInput
        End If
    End Function


    Sub SetLoadOptions(ByRef LoadOption As NXOpen.LoadOptions.LoadOption, ByRef LoadComponents As NXOpen.LoadOptions.LoadComponents)
        Try
            Dim theSession As NXOpen.Session = NXOpen.Session.GetSession()

            ' Check if ConfigurationManager is available (indicates NX is properly initialized)
            If theSession.ConfigurationManager Is Nothing Then
                Console.WriteLine("WARNING: ConfigurationManager not available - NX may not be fully initialized")
                Console.WriteLine("         Skipping PDM configuration...")

                ' Set basic load options without PDM configuration
                theSession.Parts.LoadOptions.ComponentsToLoad = LoadComponents
                theSession.Parts.LoadOptions.PartLoadOption = LoadOption
                theSession.Parts.LoadOptions.SetInterpartData(False, NXOpen.LoadOptions.Parent.Partial)
                theSession.Parts.LoadOptions.AllowSubstitution = False
                theSession.Parts.LoadOptions.GenerateMissingPartFamilyMembers = True
                theSession.Parts.LoadOptions.AbortOnFailure = False
                theSession.Parts.LoadOptions.OptionUpdateSubsetOnLoad = NXOpen.LoadOptions.UpdateSubsetOnLoad.None

                Dim referenceSetsWo(5) As String
                referenceSetsWo(0) = "As Saved"
                referenceSetsWo(1) = "Use Model"
                referenceSetsWo(2) = "Entire Part"
                referenceSetsWo(3) = "Empty"
                referenceSetsWo(4) = "Use Simplified"
                referenceSetsWo(5) = "TLA"
                theSession.Parts.LoadOptions.SetDefaultReferenceSets(referenceSetsWo)

                theSession.Parts.LoadOptions.ReferenceSetOverride = False
                theSession.Parts.LoadOptions.SetBookmarkComponentsToLoad(True, False, NXOpen.LoadOptions.BookmarkComponents.LoadVisible)
                theSession.Parts.LoadOptions.BookmarkRefsetLoadBehavior = NXOpen.LoadOptions.BookmarkRefsets.ImportData

                Return
            End If

            ' Full PDM configuration (for TeamCenter)
            Dim configurationContextBuilder1 As NXOpen.PDM.ConfigurationContextBuilder = Nothing
            configurationContextBuilder1 = theSession.ConfigurationManager.CreateConfigurationContextBuilder()
            configurationContextBuilder1.ConfigType = NXOpen.PDM.ConfigurationContextBuilder.ConfigContextType.DefineorLoadContext
            configurationContextBuilder1.ConfigDetail = NXOpen.PDM.ConfigurationContextBuilder.ConfigurationDetail.DefineinNX

            theSession.Parts.LoadOptions.ComponentsToLoad = LoadComponents
            theSession.Parts.LoadOptions.PartLoadOption = LoadOption
            theSession.Parts.LoadOptions.SetInterpartData(False, NXOpen.LoadOptions.Parent.Partial)
            theSession.Parts.LoadOptions.AllowSubstitution = False
            theSession.Parts.LoadOptions.GenerateMissingPartFamilyMembers = True
            theSession.Parts.LoadOptions.AbortOnFailure = False
            theSession.Parts.LoadOptions.OptionUpdateSubsetOnLoad = NXOpen.LoadOptions.UpdateSubsetOnLoad.None

            Dim referenceSets1(5) As String
            referenceSets1(0) = "As Saved"
            referenceSets1(1) = "Use Model"
            referenceSets1(2) = "Entire Part"
            referenceSets1(3) = "Empty"
            referenceSets1(4) = "Use Simplified"
            referenceSets1(5) = "TLA"
            theSession.Parts.LoadOptions.SetDefaultReferenceSets(referenceSets1)

            theSession.Parts.LoadOptions.ReferenceSetOverride = False
            theSession.Parts.LoadOptions.SetBookmarkComponentsToLoad(True, False, NXOpen.LoadOptions.BookmarkComponents.LoadVisible)
            theSession.Parts.LoadOptions.BookmarkRefsetLoadBehavior = NXOpen.LoadOptions.BookmarkRefsets.ImportData

            Dim nXObject1 As NXOpen.NXObject = Nothing
            nXObject1 = configurationContextBuilder1.Commit()

            configurationContextBuilder1.Destroy()

        Catch ex As Exception
            Console.WriteLine("WARNING: Error in SetLoadOptions: " & ex.Message)
            Console.WriteLine("         Continuing with basic load options...")

            ' Fallback to basic options
            Dim theSession As NXOpen.Session = NXOpen.Session.GetSession()
            theSession.Parts.LoadOptions.ComponentsToLoad = LoadComponents
            theSession.Parts.LoadOptions.PartLoadOption = LoadOption
        End Try
    End Sub

    Sub OpenComponents(ByRef basePart As NXOpen.BasePart)
        Dim theSession As NXOpen.Session = NXOpen.Session.GetSession()
        Dim workPart As NXOpen.Part = CType(basePart, NXOpen.Part)
        Dim DIAG As Boolean = False
        Dim DIAGComponent As Assemblies.Component = Nothing

        For Each _component As Assemblies.Component In workPart.ComponentAssembly.RootComponent.GetChildren
            If _component.DisplayName.Contains("S199_0010005") Then
                DIAG = True
                DIAGComponent = _component
            Else
                Dim Stopwatch As New Stopwatch
                Stopwatch.Start()

                Dim componentsToOpen1(0) As NXOpen.Assemblies.Component
                componentsToOpen1(0) = _component
                Dim openStatus1() As NXOpen.Assemblies.ComponentAssembly.OpenComponentStatus
                Dim partLoadStatus2 As NXOpen.PartLoadStatus = Nothing
                partLoadStatus2 = workPart.ComponentAssembly.OpenComponents(NXOpen.Assemblies.ComponentAssembly.OpenOption.WholeAssembly, componentsToOpen1, openStatus1)

                partLoadStatus2.Dispose()

                Stopwatch.Stop()
                WriteFullline(_component.DisplayName & " = " & Stopwatch.Elapsed.ToString())
            End If
        Next

        If DIAG = True And EnableOpenDiag = True Then
            Dim Stopwatch As New Stopwatch
            Stopwatch.Start()

            Dim componentsToOpen1(0) As NXOpen.Assemblies.Component
            componentsToOpen1(0) = DIAGComponent
            Dim openStatus1() As NXOpen.Assemblies.ComponentAssembly.OpenComponentStatus
            Dim partLoadStatus2 As NXOpen.PartLoadStatus = Nothing
            partLoadStatus2 = workPart.ComponentAssembly.OpenComponents(NXOpen.Assemblies.ComponentAssembly.OpenOption.WholeAssembly, componentsToOpen1, openStatus1)
            partLoadStatus2.Dispose()

            Stopwatch.Stop()
            WriteFullline(DIAGComponent.DisplayName & " = " & Stopwatch.Elapsed.ToString())
        End If
    End Sub



    Sub AssemblyTreeCrawl(ByVal c As Assemblies.Component, ByVal indent As String)
        Dim theSession As Session = Session.GetSession()
        Dim children As Assemblies.Component() = c.GetChildren()
        Dim newIndent As String

        For Each child As Assemblies.Component In children
            Dim EntirePartWarning As Boolean = False
            Dim EmptyWarning As Boolean = False
            Dim SuppressedPartWarning As Boolean = False
            Dim assy As BasePart = child.OwningPart
            Dim CurrentCount As Integer = TotalPartCount

            ' First level of sub
            If indent.Length = 0 Then
                newIndent = " "
            Else
                newIndent = indent & " "
            End If

            Try
                If child.ReferenceSet.ToUpper = "ENTIRE PART" Then
                    EntirePartWarning = True
                End If

                If child.ReferenceSet.ToUpper = "EMPTY" Then
                    EmptyWarning = True
                End If
            Catch ex As Exception
            End Try

            Try
                If assy.ComponentAssembly.GetSuppressedState(child, False) = 1 Then
                    SuppressedPartWarning = True
                    TotalPartCount += 1
                Else
                    If (child.GetIntegerQuantity * child.GetChildren.Length) <> 0 Then
                        If indent.Length = 0 Then
                            TotalPartCount += (child.GetIntegerQuantity * child.GetChildren.Length) + 1
                        Else
                            TotalPartCount += (child.GetIntegerQuantity * child.GetChildren.Length)
                        End If
                    End If
                End If
            Catch ex As Exception
                TotalPartCount += 1
            End Try

            AssemblyTreeCrawl(child, newIndent)

            If indent.Length = 0 Then
                If TotalPartCount - CurrentCount = 0 Then
                    TotalPartCount += 1
                    WriteLine(" " & child.DisplayName & " total part(s) count = 1")
                Else
                    WriteLine(" " & child.DisplayName & " total part(s) count = " & (TotalPartCount - CurrentCount).ToString())
                End If

                If SuppressedPartWarning = True Then
                    WriteLine(" ***** Warning: Suppressed part(s) found within assembly *****")
                End If

                If EmptyWarning = True Then
                    WriteLine(" ***** Warning: Empty reference set(s) found within assembly *****")
                End If

                If EntirePartWarning = True Then
                    WriteLine(" ***** Warning: Entire Part reference set(s) found within assembly *****")
                End If
            End If
        Next
    End Sub

    Public Function GetUnloadOption(ByVal arg As String) As Integer
        Return CType(Session.LibraryUnloadOption.Immediately, Integer)
    End Function

End Module
