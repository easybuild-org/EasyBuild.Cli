module EasyBuild.Main

open EasyBuild.Cli
open SimpleExec

type Task =
    | Test of watch: bool
    | TestShells
    | TestNative
    | Release
    | Docs of Commands.Docs.DocsTask

let private watchFlag =
    Flag.create "--watch"
    |> Flag.withShort 'w'
    |> Flag.withHelp "Re-run the tests when a file changes"
    |> Flag.bool

let cli =
    Cli.create "./build.sh"
    |> Cli.withHelp "Build tasks for EasyBuild.Cli"
    |> Cli.withCommands
        [
            Command.group
                "test"
                [
                    Command.create "library" (watchFlag |> Args.map Test)
                    |> Command.withHelp "Run the tests of the library"
                    |> Command.withExample "./build.sh test --watch"
                    |> Command.asDefault

                    Command.create "shells" (Args.succeed TestShells)
                    |> Command.withHelp "Run the completion scripts in the installed shells"

                    Command.create "aot" (Args.succeed TestNative)
                    |> Command.withHelp
                        "Compile the tests of the library with Native AOT and run them"
                ]
            |> Command.withHelp "Run the tests"

            Command.create "release" (Args.succeed Release)
            |> Command.withHelp "Run the tests, then pack the libraries and publish them to NuGet"

            Command.group
                "docs"
                [
                    Command.create "watch" (Args.succeed Commands.Docs.Watch)
                    |> Command.withHelp "Serve the documentation and rebuild it when a file changes"

                    Command.create "build" (Args.succeed Commands.Docs.Build)
                    |> Command.withHelp "Build the documentation to docs/output"

                    Command.create "check" (Args.succeed Commands.Docs.Check)
                    |> Command.withHelp
                        "Build the documentation and report its problems, without writing it"

                    Command.create "deploy" (Args.succeed Commands.Docs.Deploy)
                    |> Command.withHelp
                        "Publish the last build of the documentation to the gh-pages branch"
                ]
            |> Command.withHelp "Work on the documentation site"
            |> Command.map Docs
        ]

[<EntryPoint>]
let main arguments =
    cli
    |> Cli.run
        arguments
        (fun _ task ->
            Command.Run("dotnet", "husky install")

            match task with
            | Test watch -> Commands.Test.run watch
            | TestShells -> Commands.Test.runShells ()
            | TestNative -> Commands.Test.runNative ()
            | Release -> Commands.Release.run ()
            | Docs task -> Commands.Docs.run task

            0
        )
