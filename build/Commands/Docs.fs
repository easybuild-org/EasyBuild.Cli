module EasyBuild.Commands.Docs

open SimpleExec
open BlackFox.CommandLine
open EasyBuild.Workspace

type DocsTask =
    | Watch
    | Build
    | Check
    | Deploy

let run (task: DocsTask) =
    let command =
        match task with
        | Watch -> "watch"
        | Build -> "build"
        | Check -> "check"
        | Deploy -> "gh-pages"

    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.appendIf (task = Watch) "watch"
        |> CmdLine.appendIf (task = Watch) "--no-hot-reload"
        |> CmdLine.appendRaw "run"
        |> CmdLine.appendPrefix "--project" Workspace.docs.``Docs.fsproj``
        |> CmdLine.appendRaw "--"
        |> CmdLine.appendRaw command
        |> CmdLine.appendIf (task = Watch) "--host"
        |> CmdLine.toString
    )
