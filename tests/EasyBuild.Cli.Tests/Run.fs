module EasyBuild.Cli.Tests.Run

open System
open System.Threading
open System.Threading.Tasks
open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open Scriptorium.Nib.Snapshot
open EasyBuild.Cli.Tests.Snapshots
open type Scriptorium.Quill.Test

type Outcome =
    {
        Code: int
        Out: string list
        Error: string list
    }

let runIn (runtime: CliRuntime -> CliRuntime) (arguments: string seq) handler cli =
    let out = ResizeArray<string>()
    let error = ResizeArray<string>()

    let baseRuntime =
        {
            Environment = fun _ -> None
            Out = out.Add
            Error = error.Add
            OutStyle = TextStyle.plain
            ErrorStyle = TextStyle.plain
            OutIsTerminal = false
            Width = None
            Verify = true
            ShowExceptionDetails = true
            ExitCodes = ExitCodes.standard
            CancellationToken = CancellationToken.None
        }

    async {
        let! code = Cli.runWith (runtime baseRuntime) arguments handler cli |> Async.AwaitTask

        return
            {
                Code = code
                Out = List.ofSeq out
                Error = List.ofSeq error
            }
    }

let run arguments handler cli = runIn id arguments handler cli

let cli = Help.cli

let succeed (_: int) (_: Help.Root) (_: CancellationToken) = Task.FromResult 0

let tests =
    testList (
        "Run",
        [
            testAsync (
                "the handler receives the parsed command and its exit code is returned",
                async {
                    let! outcome =
                        run
                            [
                                "build"
                                "app.fsproj"
                                "-c"
                                "release"
                            ]
                            (fun _ command _ ->
                                match command with
                                | Help.Build("app.fsproj", "release") -> Task.FromResult 7
                                | _ -> Task.FromResult 99
                            )
                            cli

                    assertThat outcome.Code (isEqualTo 7)
                }
            )

            testAsync (
                "help goes to the standard output with exit code 0",
                async {
                    let! outcome =
                        run
                            [
                                "build"
                                "--help"
                            ]
                            succeed
                            cli

                    assertThat outcome.Code (isEqualTo 0)

                    assertThat
                        outcome.Out
                        (isEqualTo [ Help.page cli HelpDetail.Long [ "build" ] |> Help.render ])

                    assertThat outcome.Error (isEqualTo [])
                }
            )

            testAsync (
                "a usage error goes to the standard error with exit code 2",
                async {
                    let! outcome = run [ "biuld" ] succeed cli
                    assertThat outcome.Code (isEqualTo 2)
                    assertThat outcome.Out (isEqualTo [])

                    let expected =
                        match Cli.parse (fun _ -> None) [ "biuld" ] cli with
                        | Error errors -> Report.create cli [ "biuld" ] errors |> Report.render
                        | _ -> ""

                    assertThat outcome.Error (isEqualTo [ expected ])
                }
            )

            testAsync (
                "a failing handler prints the error and exits with code 1",
                async {
                    let! outcome =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    ShowExceptionDetails = false
                                }
                            )
                            [
                                "build"
                                "app.fsproj"
                            ]
                            (fun _ _ _ -> failwith "the build broke")
                            cli

                    assertThat outcome.Code (isEqualTo 1)
                    assertThat outcome.Error (isEqualTo [ "error: the build broke" ])
                }
            )

            testAsync (
                "ShowExceptionDetails alone prints the full exception of a failing handler",
                async {
                    let broken () : exn =
                        // A Fable exception has no stack, a JavaScript Error has one.
                        if Fable.Core.Compiler.isJavaScript then
                            Fable.Core.JsInterop.emitJsExpr () "new Error('the build broke')"
                        else
                            Exception "the build broke"

                    let failing (verify: bool) (details: bool) =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    Verify = verify
                                    ShowExceptionDetails = details
                                }
                            )
                            [
                                "build"
                                "app.fsproj"
                            ]
                            (fun _ _ _ -> raise (broken ()))
                            cli

                    let! verifiedWithoutDetails = failing true false
                    assertThat verifiedWithoutDetails.Error (isEqualTo [ "error: the build broke" ])

                    for verify in
                        [
                            true
                            false
                        ] do
                        let! detailed = failing verify true
                        assertThat detailed.Code (isEqualTo 1)

                        match detailed.Error with
                        | [ message ] ->
                            assertThat (message.StartsWith "error: ") isTrue
                            assertThat (message.Contains "the build broke") isTrue
                            assertThat (message = "error: the build broke") isFalse
                        | lines -> failwithf "expected one error, got %A" lines
                }
            )

            testAsync (
                "a deprecated command prints a warning, then runs",
                async {
                    let! outcome =
                        run
                            [
                                "test"
                                "jest"
                            ]
                            succeed
                            cli

                    assertThat outcome.Code (isEqualTo 0)

                    assertThat
                        outcome.Error
                        (isEqualTo
                            [
                                "warning: 'my-app test jest' is deprecated: Use 'test javascript' instead"
                            ])
                }
            )

            testAsync (
                "a broken description is reported before parsing when verification is on",
                async {
                    let broken =
                        Cli.create "broken"
                        |> Cli.withCommands [ Command.create "completion" (Args.succeed ()) ]

                    let! outcome = run [ "completion" ] (fun _ _ _ -> Task.FromResult 0) broken
                    assertThat outcome.Code (isEqualTo 1)

                    assertThat
                        outcome.Error
                        (isEqualTo
                            [ "error: broken: command name 'completion' is reserved by the CLI" ])
                }
            )

            testAsync (
                "the version, the completion script and completion requests go to the standard output",
                async {
                    let! version = run [ "--version" ] succeed cli

                    let! script =
                        run
                            [
                                "completion"
                                "fish"
                            ]
                            succeed
                            cli

                    let! complete =
                        run
                            [
                                "__complete"
                                "te"
                            ]
                            succeed
                            cli

                    assertThat version.Out (isEqualTo [ "1.0.0" ])

                    assertThat
                        script.Out
                        (isEqualTo [ (Completion.script Shell.Fish "my-app").TrimEnd '\n' ])

                    assertThat complete.Out (isEqualTo [ "test\tRun the tests\n:nofiles" ])
                }
            )

            testAsync (
                "a completion script printed to a terminal is followed by how to load and install it",
                async {
                    let terminal (runtime: CliRuntime) =
                        { runtime with
                            OutIsTerminal = true
                        }

                    let! bash =
                        runIn
                            terminal
                            [
                                "completion"
                                "bash"
                            ]
                            succeed
                            cli

                    let! fish =
                        runIn
                            terminal
                            [
                                "completion"
                                "fish"
                                "--as"
                                "./build.sh"
                            ]
                            succeed
                            cli

                    let! redirected =
                        run
                            [
                                "completion"
                                "bash"
                            ]
                            succeed
                            cli

                    assertThat
                        bash.Out
                        (isEqualTo [ (Completion.script Shell.Bash "my-app").TrimEnd '\n' ])

                    assertThat
                        bash.Error
                        (isEqualTo
                            [
                                "\nTry it in this shell:\n  eval \"$(my-app completion bash)\"\n\nInstall it:\n  my-app completion bash > ~/.local/share/bash-completion/completions/my-app"
                            ])

                    assertThat
                        fish.Error
                        (isEqualTo
                            [
                                "\nTry it in this shell:\n  my-app completion fish --as ./build.sh | source\n\nInstall it:\n  my-app completion fish --as ./build.sh > ~/.config/fish/conf.d/build.sh.fish"
                            ])

                    assertThat redirected.Error (isEqualTo [])
                }
            )

            testAsync (
                "exit codes can be changed",
                async {
                    let! outcome =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    ExitCodes =
                                        { ExitCodes.standard with
                                            UsageError = 64
                                        }
                                }
                            )
                            [ "--unknown" ]
                            succeed
                            cli

                    assertThat outcome.Code (isEqualTo 64)
                }
            )

            testAsync (
                "the colored style wraps the markers in escape codes",
                fun (context: Scriptorium.Quill.TestContext) ->
                    async {
                        let! outcome =
                            runIn
                                (fun runtime ->
                                    { runtime with
                                        ErrorStyle = TextStyle.colored
                                    }
                                )
                                [ "biuld" ]
                                succeed
                                cli

                        context.snapshotWith (
                            (fun (text: string) -> text.Replace("\u001b", "\\e")),
                            printed outcome.Error
                        )
                    }
            )

            testAsync (
                "a cancelled handler exits with the interrupted code",
                async {
                    use cancellation = new CancellationTokenSource()

                    let! outcome =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    CancellationToken = cancellation.Token
                                }
                            )
                            [
                                "build"
                                "app.fsproj"
                            ]
                            (fun _ _ cancellationToken ->
                                task {
                                    cancellation.Cancel()
                                    do! Task.Delay(Timeout.Infinite, cancellationToken)
                                    return 0
                                }
                            )
                            cli

                    assertThat outcome.Code (isEqualTo 130)
                    assertThat outcome.Error (isEqualTo [])
                }
            )

            testAsync (
                "a handler that finishes its cleanup after a cancellation still exits with the interrupted code",
                async {
                    use cancellation = new CancellationTokenSource()

                    let! outcome =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    CancellationToken = cancellation.Token
                                }
                            )
                            [
                                "build"
                                "app.fsproj"
                            ]
                            (fun _ _ _ ->
                                cancellation.Cancel()
                                Task.FromResult 0
                            )
                            cli

                    assertThat outcome.Code (isEqualTo 130)
                }
            )

            testAsync (
                "a handler that fails without a cancellation is a failure",
                async {
                    let! outcome =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    ShowExceptionDetails = false
                                }
                            )
                            [
                                "build"
                                "app.fsproj"
                            ]
                            (fun _ _ _ -> raise (OperationCanceledException "gave up"))
                            cli

                    assertThat outcome.Code (isEqualTo 1)
                }
            )

            testAsync (
                "Command.handle attaches a handler that receives the globals",
                async {
                    let handled =
                        Cli.create "my-app"
                        |> Cli.withCommands
                            [
                                Argument.create "<NAME>" Value.string
                                |> Argument.required
                                |> Command.create "greet"
                                |> Command.handle (fun (verbosity: int) name _ ->
                                    Task.FromResult(
                                        if name = "world" then
                                            verbosity
                                        else
                                            99
                                    )
                                )
                            ]
                        |> Cli.withGlobals (
                            Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count
                        )

                    let! outcome =
                        run
                            [
                                "-vv"
                                "greet"
                                "world"
                            ]
                            (fun globals handler cancellationToken ->
                                handler globals cancellationToken
                            )
                            handled

                    assertThat outcome.Code (isEqualTo 2)
                }
            )

            testAsync (
                "runWith accepts string list, string array and string seq",
                async {
                    let check arguments =
                        run
                            arguments
                            (fun _ command _ ->
                                match command with
                                | Help.Build("app.fsproj", "release") -> Task.FromResult 7
                                | _ -> Task.FromResult 99
                            )
                            cli

                    let! fromList =
                        check
                            [
                                "build"
                                "app.fsproj"
                                "-c"
                                "release"
                            ]

                    let! fromArray =
                        check
                            [|
                                "build"
                                "app.fsproj"
                                "-c"
                                "release"
                            |]

                    let mutable enumerations = 0

                    let! fromSeq =
                        check (
                            seq {
                                enumerations <- enumerations + 1
                                yield "build"
                                yield "app.fsproj"
                                yield "-c"
                                yield "release"
                            }
                        )

                    assertThat fromList.Code (isEqualTo 7)
                    assertThat fromArray.Code (isEqualTo 7)
                    assertThat fromSeq.Code (isEqualTo 7)
                    assertThat enumerations (isEqualTo 1)
                }
            )

            testAsync (
                "a deprecated option or flag prints a warning to stderr, then runs",
                async {
                    let app =
                        Cli.create "my-app"
                        |> Cli.withArgs (
                            args {
                                let! oldPort =
                                    CliOption.create "--old-port" Value.int
                                    |> CliOption.withEnvironmentVariable "OLD_PORT"
                                    |> CliOption.deprecated "Use '--port' instead"
                                    |> CliOption.optional

                                and! oldFlag =
                                    Flag.create "--old-flag"
                                    |> Flag.deprecated "Use '--new-flag' instead"
                                    |> Flag.bool

                                return oldPort, oldFlag
                            }
                        )

                    let! withArgs =
                        run
                            [
                                "--old-port"
                                "8080"
                                "--old-flag"
                            ]
                            (fun () (port, flag) _ ->
                                Task.FromResult(
                                    if port = Some 8080 && flag then
                                        0
                                    else
                                        99
                                )
                            )
                            app

                    assertThat withArgs.Code (isEqualTo 0)

                    assertThat
                        withArgs.Error
                        (isEqualTo
                            [
                                "warning: '--old-port' is deprecated: Use '--port' instead"
                                "warning: '--old-flag' is deprecated: Use '--new-flag' instead"
                            ])

                    let! fromEnv =
                        runIn
                            (fun runtime ->
                                { runtime with
                                    Environment =
                                        fun name ->
                                            if name = "OLD_PORT" then
                                                Some "9090"
                                            else
                                                None
                                }
                            )
                            []
                            (fun () (port, _) _ ->
                                Task.FromResult(
                                    if port = Some 9090 then
                                        0
                                    else
                                        99
                                )
                            )
                            app

                    assertThat fromEnv.Code (isEqualTo 0)
                    assertThat fromEnv.Error (isEqualTo [])

                    let! help =
                        run
                            [
                                "--old-flag"
                                "--help"
                            ]
                            (fun () _ _ -> Task.FromResult 99)
                            app

                    assertThat help.Code (isEqualTo 0)
                    assertThat help.Error (isEqualTo [])
                }
            )
        ]
    )
