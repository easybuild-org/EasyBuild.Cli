module EasyBuild.Commands.Test

open System
open System.IO
open SimpleExec
open BlackFox.CommandLine
open EasyBuild.Workspace

let private testProject =
    Workspace.tests.``EasyBuild.Cli.Tests``.``EasyBuild.Cli.Tests.fsproj``

let private shellTestProject =
    Workspace.tests.``EasyBuild.Cli.Shells.Tests``.``EasyBuild.Cli.Shells.Tests.fsproj``

let private javascriptOutput =
    Path.Combine(Workspace.tests.``EasyBuild.Cli.Tests``.``.``, "js-build")

let private runDotnet (watch: bool) =
    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.appendIf watch "watch"
        |> CmdLine.appendRaw "run"
        |> CmdLine.appendPrefix "--project" testProject
        |> CmdLine.toString
    )

let private runJavaScript () =
    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.appendRaw "fable"
        |> CmdLine.appendRaw testProject
        |> CmdLine.appendPrefix "--outDir" javascriptOutput
        |> CmdLine.appendPrefix "--extension" ".mjs"
        |> CmdLine.toString
    )

    Command.Run("node", Path.Combine(javascriptOutput, "Main.mjs"))

let private nativeOutput =
    Path.Combine(Workspace.tests.``EasyBuild.Cli.Tests``.``.``, "aot-build")

let runNative () =
    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.appendRaw "publish"
        |> CmdLine.appendRaw testProject
        |> CmdLine.appendRaw "--use-current-runtime"
        |> CmdLine.appendRaw "-p:PublishAot=true"
        // FSharp.Core sums up its own warnings in these two, which every F# program gets.
        |> CmdLine.appendRaw "-p:WarningsNotAsErrors=IL2104%3BIL3053"
        // Native AOT adds packages and a runtime identifier, which the committed lock files do not have.
        |> CmdLine.appendRaw "-p:NuGetLockFilePath=obj/packages.aot.lock.json"
        |> CmdLine.appendRaw "-p:RestoreLockedMode=false"
        |> CmdLine.appendPrefix "--output" nativeOutput
        |> CmdLine.toString
    )

    let extension =
        if OperatingSystem.IsWindows() then
            ".exe"
        else
            ""

    Command.Run(Path.Combine(nativeOutput, "EasyBuild.Cli.Tests" + extension))

let runShells () =
    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.appendRaw "run"
        |> CmdLine.appendPrefix "--project" shellTestProject
        |> CmdLine.toString
    )

let run (watch: bool) =
    if watch then
        runDotnet true
    else
        runDotnet false
        runJavaScript ()
