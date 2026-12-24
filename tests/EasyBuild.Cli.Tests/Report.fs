module EasyBuild.Cli.Tests.Report

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open EasyBuild.Cli.Tests.Snapshots
open type Scriptorium.Quill.Test

let cli = Help.cli

let reportWith (environment: string -> string option) (arguments: string list) =
    match Cli.parse environment arguments cli with
    | Error errors -> Report.create cli arguments errors |> Report.render
    | other -> failwith $"expected errors but got %A{other}"

let report arguments = reportWith (fun _ -> None) arguments

let tests =
    testList (
        "Report",
        [
            test (
                "an unknown option points at its token and suggests a name",
                fun context ->
                    snapshot
                        context
                        (report
                            [
                                "build"
                                "app.fsproj"
                                "--configuratoin"
                                "release"
                            ])
            )

            test (
                "every error of the command is reported",
                fun context ->
                    snapshot
                        context
                        (report
                            [
                                "build"
                                "-c"
                                "fast"
                                "--verbsoe"
                            ])
            )

            test (
                "a missing argument has no location",
                fun context -> snapshot context (report [ "build" ])
            )

            test (
                "an error from an environment variable names the variable",
                fun context ->
                    let environment name =
                        if name = "CONFIGURATION" then
                            Some "fast"
                        else
                            None

                    snapshot
                        context
                        (reportWith
                            environment
                            [
                                "build"
                                "app.fsproj"
                            ])
            )

            test (
                "an unknown command suggests a command and shows the group usage",
                fun context ->
                    snapshot
                        context
                        (report
                            [
                                "test"
                                "javascrpt"
                            ])
            )

            test (
                "a token with spaces is quoted and the carets follow it",
                fun context ->
                    snapshot
                        context
                        (report
                            [
                                "build"
                                "my app.fsproj"
                                "extra"
                            ])
            )

            test (
                "the command path skips global options and their values",
                fun _ ->
                    assertThat
                        (Report.commandPath
                            cli
                            [
                                "-v"
                                "test"
                                "javascript"
                                "--watch"
                            ])
                        (isEqualTo
                            [
                                "test"
                                "javascript"
                            ])

                    assertThat
                        (Report.commandPath
                            cli
                            [
                                "completion"
                                "tcsh"
                            ])
                        (isEqualTo [ "completion" ])
            )

            test (
                "deprecations name each deprecated command on the path",
                fun _ ->
                    assertThat
                        (Report.deprecations
                            cli
                            [
                                "test"
                                "jest"
                            ])
                        (isEqualTo
                            [ "'my-app test jest' is deprecated: Use 'test javascript' instead" ])

                    assertThat (Report.deprecations cli [ "build" ]) (isEqualTo [])
            )

            test (
                "parse gives the deprecation warnings with the parsed values",
                fun _ ->
                    let warnings arguments =
                        match Cli.parse (fun _ -> None) arguments cli with
                        | Ok(CliResult.Parsed(_, _, warnings)) -> warnings
                        | _ -> failwith "The command line does not parse"

                    assertThat
                        (warnings
                            [
                                "test"
                                "jest"
                            ])
                        (isEqualTo
                            [ "'my-app test jest' is deprecated: Use 'test javascript' instead" ])

                    assertThat
                        (warnings
                            [
                                "build"
                                "app.fsproj"
                            ])
                        (isEqualTo [])
            )

            test (
                "create accepts string list, string array and string seq",
                fun _ ->
                    let listArguments =
                        [
                            "test"
                            "javascrpt"
                        ]

                    let arrayArguments =
                        [|
                            "test"
                            "javascrpt"
                        |]

                    let mutable enumerations = 0

                    let seqArguments =
                        seq {
                            enumerations <- enumerations + 1
                            yield "test"
                            yield "javascrpt"
                        }

                    match Cli.parse (fun _ -> None) arrayArguments cli with
                    | Error errors ->
                        let fromList = Report.create cli listArguments errors
                        let fromArray = Report.create cli arrayArguments errors
                        let fromSeq = Report.create cli seqArguments errors

                        assertThat fromArray (isEqualTo fromList)
                        assertThat fromSeq (isEqualTo fromList)
                        assertThat enumerations (isEqualTo 1)
                    | other -> failwith $"expected errors but got %A{other}"
            )

            test (
                "an invalid choice suggests a close key in the error report",
                fun context ->
                    let text =
                        report
                            [
                                "build"
                                "app.fsproj"
                                "-c"
                                "relase"
                            ]

                    snapshot context text
            )

            test (
                "deprecations name each deprecated option or flag given on the command line",
                fun _ ->
                    let app =
                        Cli.create "my-app"
                        |> Cli.withGlobals (
                            Flag.create "--old-global"
                            |> Flag.withShort 'g'
                            |> Flag.deprecated "Use '--global' instead"
                            |> Flag.bool
                        )
                        |> Cli.withCommands
                            [
                                args {
                                    let! _ =
                                        CliOption.create "--old-opt" Value.string
                                        |> CliOption.withShort 'o'
                                        |> CliOption.withAlias "--legacy-opt"
                                        |> CliOption.deprecated "Use '--new-opt' instead"
                                        |> CliOption.defaultTo "default"

                                    and! _ =
                                        Flag.create "--old-flag"
                                        |> Flag.withShort 'f'
                                        |> Flag.withNegation
                                        |> Flag.deprecated "Use '--new-flag' instead"
                                        |> Flag.count

                                    and! _ =
                                        CliOption.create "--name" Value.string |> CliOption.optional

                                    and! _ = Args.rest "<ARGS>"
                                    return ()
                                }
                                |> Command.create "build"

                                args {
                                    let! _ =
                                        Flag.create "--old-flag"
                                        |> Flag.deprecated "Use '--new-flag' instead"
                                        |> Flag.bool

                                    and! _ =
                                        Argument.create "<SCRIPT>" Value.string |> Argument.required

                                    and! _ = Args.rest "<ARGS>"
                                    return ()
                                }
                                |> Command.create "run"
                                |> Command.stopParsingAtFirstPositional

                                Flag.create "--old-flag"
                                |> Flag.deprecated "Use '--new-flag' instead"
                                |> Flag.bool
                                |> Args.map ignore
                                |> Command.create "legacy"
                                |> Command.deprecated "Use 'build' instead"
                            ]

                    assertThat (Report.deprecations app [ "build" ]) (isEqualTo [])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--old-opt"
                                "x"
                            ])
                        (isEqualTo [ "'--old-opt' is deprecated: Use '--new-opt' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--legacy-opt=x"
                            ])
                        (isEqualTo [ "'--old-opt' is deprecated: Use '--new-opt' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "-fo"
                                "x"
                            ])
                        (isEqualTo
                            [
                                "'--old-opt' is deprecated: Use '--new-opt' instead"
                                "'--old-flag' is deprecated: Use '--new-flag' instead"
                            ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--no-old-flag"
                            ])
                        (isEqualTo [ "'--old-flag' is deprecated: Use '--new-flag' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "-ff"
                            ])
                        (isEqualTo [ "'--old-flag' is deprecated: Use '--new-flag' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "-g"
                                "build"
                            ])
                        (isEqualTo [ "'--old-global' is deprecated: Use '--global' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--old-global"
                            ])
                        (isEqualTo [ "'--old-global' is deprecated: Use '--global' instead" ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "legacy"
                                "--old-flag"
                            ])
                        (isEqualTo
                            [
                                "'my-app legacy' is deprecated: Use 'build' instead"
                                "'--old-flag' is deprecated: Use '--new-flag' instead"
                            ])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--"
                                "--old-opt"
                                "--old-flag"
                                "--old-global"
                            ])
                        (isEqualTo [])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "build"
                                "--name"
                                "--old-flag"
                            ])
                        (isEqualTo [])

                    assertThat
                        (Report.deprecations
                            app
                            [
                                "run"
                                "script.fsx"
                                "--old-flag"
                            ])
                        (isEqualTo [])
            )
        ]
    )
