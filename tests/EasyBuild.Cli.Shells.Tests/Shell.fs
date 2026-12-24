module EasyBuild.Cli.Shells.Tests.Shell

open System
open System.Diagnostics
open System.IO
open System.Runtime.InteropServices
open System.Text
open System.Threading.Tasks

let private timeout = TimeSpan.FromSeconds 60.0

/// The name of a script in the test directory, as the user types it.
let scriptPath (name: string) =
    if OperatingSystem.IsWindows() then
        $".\\%s{name}.bat"
    else
        $"./%s{name}.sh"

/// What the user types.
type Input =
    {
        /// The text before Tab.
        Before: string
        /// The text between Tab and Enter. Without it, the user does not press Enter.
        After: string option
    }

let private find (program: string) : string option =
    let name =
        if OperatingSystem.IsWindows() then
            program + ".exe"
        else
            program

    Environment.GetEnvironmentVariable("PATH").Split Path.PathSeparator
    |> Seq.map (fun directory -> Path.Combine(directory, name))
    |> Seq.tryFind File.Exists

let isInstalled (shell: string) = (find shell).IsSome

let private writeScript (directory: string) (name: string) (marker: string) (command: string) =
    let path = Path.Combine(directory, scriptPath name)

    if OperatingSystem.IsWindows() then
        File.WriteAllText(path, $"@echo off\r\nrem %s{marker}\r\n%s{command} %%*\r\n")
    else
        File.WriteAllText(path, $"#!/bin/sh\n# %s{marker}\n%s{command} \"$@\"\n")

        File.SetUnixFileMode(
            path,
            UnixFileMode.UserRead ||| UnixFileMode.UserWrite ||| UnixFileMode.UserExecute
        )

/// Runs the action in a new directory that has some files.
let inDirectory (action: string -> unit) : unit =
    let directory = Directory.CreateTempSubdirectory("easybuild-cli-shells-").FullName

    try
        for name in
            [
                "a.txt"
                "b.txt"
                "my file.txt"
            ] do
            File.WriteAllText(Path.Combine(directory, name), "")

        Directory.CreateDirectory(Path.Combine(directory, "src")) |> ignore
        File.WriteAllText(Path.Combine(directory, "src", "main.fs"), "")

        writeScript directory "marked" "easybuild-cli: completion" "shell-app"
        writeScript directory "unmarked" "" "echo ran > ran.log && shell-app"
        action directory
    finally
        Directory.Delete(directory, true)

let private start (directory: string) (program: string) (arguments: string list) : Process =
    let info = ProcessStartInfo(program, arguments)
    info.WorkingDirectory <- directory
    info.RedirectStandardInput <- true
    info.RedirectStandardOutput <- true
    info.RedirectStandardError <- true

    let path = Environment.GetEnvironmentVariable "PATH"

    for name, value in
        [
            "PATH", AppContext.BaseDirectory + string Path.PathSeparator + path
            // shell-app does not find a .NET that is installed in the user's directory.
            "DOTNET_ROOT",
            Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "../../.."))
            "HOME", directory
            "ZDOTDIR", directory
            "XDG_CONFIG_HOME", directory
            "TERM", "dumb"
        ] do
        info.Environment.[name] <- value

    Process.Start info

/// Reads the output of the process. The result waits for the end of the process, or for an output that matches.
let private read (child: Process) : (string -> bool) -> string =
    let output = StringBuilder()
    let current () = lock output (fun () -> string output)

    let receive (reader: StreamReader) =
        task {
            let buffer = Array.zeroCreate<char> 4096
            let mutable count = 1

            while count > 0 do
                let! read = reader.ReadAsync(buffer, 0, buffer.Length)
                count <- read
                lock output (fun () -> output.Append(buffer, 0, count) |> ignore)
        }

    let all =
        Task.WhenAll(receive child.StandardOutput :> Task, receive child.StandardError :> Task)

    fun isDone ->
        let watch = Stopwatch.StartNew()

        while not all.IsCompleted && not (isDone (current ())) && watch.Elapsed < timeout do
            Task.Delay(20).Wait()

        current ()

let private stop (child: Process) =
    if not child.HasExited then
        child.Kill true
        child.WaitForExit()

let private hasResult (output: string) =
    let index = output.IndexOf("RESULT<", StringComparison.Ordinal)
    index >= 0 && output.IndexOf('>', index + "RESULT<".Length) > 0

/// Types the input in a terminal.
let private inTerminal (shell: string) (directory: string) (input: Input) : string =
    // script gives the shell a terminal.
    let child =
        start
            directory
            "script"
            [
                "-qfec"
                "stty rows 50 cols 200; " + shell
                "/dev/null"
            ]

    try
        let after =
            match input.After with
            | Some after -> after
            // Ctrl+U removes the line.
            | None -> "\u0015shell-app pick single"

        let waitFor = read child
        // The terminal handles Ctrl+U itself until the shell shows its prompt.
        waitFor _.Contains("READY> ") |> ignore
        child.StandardInput.Write(input.Before + "\t" + after + "\r")
        child.StandardInput.Flush()
        waitFor hasResult
    finally
        stop child

let private scripts (shell: string) =
    [
        "shell-app"
        "wrapped"
        scriptPath "marked"
        scriptPath "unmarked"
    ]
    |> List.map (fun name -> $"shell-app completion %s{shell} --as %s{name}")

let private bashWith (preamble: string list) (directory: string) (input: Input) : string =
    let setup =
        [
            yield! preamble
            "wrapped() { shell-app \"$@\"; }"
            for script in scripts "bash" do
                $"source <(%s{script})"
            "bind 'set bell-style none'"
            "PS1='READY> '"
        ]

    File.WriteAllLines(Path.Combine(directory, "setup"), setup)
    inTerminal "exec bash --noprofile --rcfile setup -i" directory input

let bash (directory: string) (input: Input) : string = bashWith [] directory input

/// Bash 3, the bash of macOS, has no compopt.
let bashWithoutCompopt (directory: string) (input: Input) : string =
    bashWith [ "compopt() { return 1; }" ] directory input

let zsh (directory: string) (input: Input) : string =
    let setup =
        [
            "PS1='READY> '"
            "autoload -Uz compinit && compinit -u -D"
            "wrapped() { shell-app \"$@\"; }"
            for script in scripts "zsh" do
                $"source <(%s{script})"
        ]

    File.WriteAllLines(Path.Combine(directory, ".zshrc"), setup)
    inTerminal "exec zsh -d -i" directory input

/// Gives the first suggestion instead of the result of the command.
let fish (directory: string) (input: Input) : string =
    let setup =
        [
            "function wrapped; shell-app $argv; end"
            for script in scripts "fish" do
                $"%s{script} | source"
            let line = input.Before.Replace("\\", "\\\\").Replace("'", "\\'")
            $"echo 'RESULT<'(complete -C '%s{line}')[1]'>'"
        ]

    let path = Path.Combine(directory, "setup.fish")
    File.WriteAllLines(path, setup)

    let child =
        start
            directory
            "fish"
            [
                "--no-config"
                path
            ]

    try
        read child hasResult
    finally
        stop child

let powerShell (directory: string) (input: Input) : string =
    let quote (text: string) = "'" + text.Replace("'", "''") + "'"

    let setup =
        [
            "function wrapped { shell-app @args }"
            for script in scripts "pwsh" do
                $"%s{script} | Out-String | Invoke-Expression"
            $"$line = %s{quote input.Before}"
            "$completion = TabExpansion2 -inputScript $line -cursorColumn $line.Length"
            "if ($completion.CompletionMatches.Count -gt 0) {"
            "    $line = $line.Substring(0, $completion.ReplacementIndex) + $completion.CompletionMatches[0].CompletionText"
            "}"
            "Write-Output \"Line: $line\""
            match input.After with
            | Some after -> $"Invoke-Expression ($line + ' ' + %s{quote after})"
            | None -> "shell-app pick single"
        ]

    let path = Path.Combine(directory, "setup.ps1")
    File.WriteAllLines(path, setup)

    let child =
        start
            directory
            "pwsh"
            [
                "-NoProfile"
                "-NonInteractive"
                "-File"
                path
            ]

    try
        read child (fun _ -> false)
    finally
        stop child
