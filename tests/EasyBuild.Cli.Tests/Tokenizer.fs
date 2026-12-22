module EasyBuild.Cli.Tests.Tokenizer

open EasyBuild.Cli
open EasyBuild.Cli.Advanced
open Scriptorium.Nib.Assertion
open type Scriptorium.Quill.Test

let noEnvironment (_: string) : string option = None

let items =
    args {
        let! _ = Argument.create "<PROJECT>" Value.file |> Argument.required

        and! _ =
            CliOption.create "--configuration" Value.string
            |> CliOption.withShort 'c'
            |> CliOption.required

        and! _ =
            CliOption.create "--jobs" Value.int
            |> CliOption.withShort 'j'
            |> CliOption.withEnvironmentVariable "JOBS"
            |> CliOption.defaultTo 4

        and! _ = Flag.create "--verbose" |> Flag.withShort 'v' |> Flag.count
        and! _ = Flag.create "--color" |> Flag.withNegation |> Flag.bool
        and! _ = Flag.create "--watch" |> Flag.withShort 'w' |> Flag.bool
        return ()
    }
    |> _.Items

let internal tokenizeWith environment stopAtFirstPositional items (arguments: string list) =
    arguments
    |> List.mapi (fun index text ->
        {
            Text = text
            Source = Source.CommandLine index
            OptionSource = Source.CommandLine index
        }
    )
    |> Tokenizer.tokenize environment (fun _ -> None) stopAtFirstPositional [ "--help" ] items

let internal tokenize arguments =
    tokenizeWith noEnvironment false items arguments

let internal texts key (tokenized: Tokenizer.Tokenized) =
    match tokenized.Values.TryGetValue key with
    | true, tokens -> tokens |> List.map _.Text
    | false, _ -> []

let internal errors (tokenized: Tokenizer.Tokenized) = tokenized.Errors

let tests =
    testList (
        "Tokenizer",
        [
            test (
                "a long option takes the next token as its value",
                fun _ ->
                    assertThat
                        (tokenize
                            [
                                "--configuration"
                                "release"
                            ]
                         |> texts "--configuration")
                        (isEqualTo [ "release" ])
            )

            test (
                "a long option takes a value after an equals sign",
                fun _ ->
                    assertThat
                        (tokenize [ "--configuration=release" ] |> texts "--configuration")
                        (isEqualTo [ "release" ])
            )

            test (
                "a short option takes the next token or the attached text",
                fun _ ->
                    assertThat
                        (tokenize
                            [
                                "-c"
                                "release"
                            ]
                         |> texts "--configuration")
                        (isEqualTo [ "release" ])

                    assertThat
                        (tokenize [ "-crelease" ] |> texts "--configuration")
                        (isEqualTo [ "release" ])
            )

            test (
                "short flags can be bundled, and the last one can take a value",
                fun _ ->
                    let result =
                        tokenize
                            [
                                "-vvwc"
                                "release"
                            ]

                    assertThat
                        (texts "--verbose" result)
                        (isEqualTo
                            [
                                "true"
                                "true"
                            ])

                    assertThat (texts "--watch" result) (isEqualTo [ "true" ])
                    assertThat (texts "--configuration" result) (isEqualTo [ "release" ])
            )

            test (
                "a value keeps the position of its token",
                fun _ ->
                    let values =
                        (tokenize
                            [
                                "src/App.fsproj"
                                "-c"
                                "release"
                            ])
                            .Values

                    assertThat
                        (values.["--configuration"] |> List.map _.Source)
                        (isEqualTo [ Source.CommandLine 2 ])
            )

            test (
                "a negatable flag accepts --no-",
                fun _ ->
                    assertThat
                        (tokenize [ "--no-color" ] |> texts "--color")
                        (isEqualTo [ "false" ])
            )

            test (
                "a flag that is not negatable rejects --no-",
                fun _ ->
                    assertThat
                        (tokenize [ "--no-watch" ] |> errors |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("--no-watch", None) ])
            )

            test (
                "an unknown long option suggests a close name",
                fun _ ->
                    assertThat
                        (tokenize [ "--verbsoe" ] |> errors)
                        (isEqualTo
                            [
                                CliError.create
                                    (CliErrorKind.UnknownOption("--verbsoe", Some "--verbose"))
                                    (Some(Source.CommandLine 0))
                            ])
            )

            test (
                "an unknown short option is reported",
                fun _ ->
                    assertThat
                        (tokenize [ "-x" ] |> errors |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("-x", None) ])
            )

            test (
                "an option without its value at the end is reported",
                fun _ ->
                    assertThat
                        (tokenize [ "--configuration" ] |> errors |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.MissingOptionValue("--configuration", "<VALUE>") ])
            )

            test (
                "positional tokens go to the arguments in order",
                fun _ ->
                    assertThat
                        (tokenize [ "src/App.fsproj" ] |> texts "<PROJECT>")
                        (isEqualTo [ "src/App.fsproj" ])
            )

            test (
                "options and positional tokens can be mixed",
                fun _ ->
                    let result =
                        tokenize
                            [
                                "-c"
                                "release"
                                "src/App.fsproj"
                                "-v"
                            ]

                    assertThat (texts "<PROJECT>" result) (isEqualTo [ "src/App.fsproj" ])
                    assertThat (texts "--verbose" result) (isEqualTo [ "true" ])
            )

            test (
                "an extra positional token is reported",
                fun _ ->
                    assertThat
                        (tokenize
                            [
                                "a.fsproj"
                                "b.fsproj"
                            ]
                         |> errors)
                        (isEqualTo
                            [
                                CliError.create
                                    (CliErrorKind.UnexpectedArgument "b.fsproj")
                                    (Some(Source.CommandLine 1))
                            ])
            )

            test (
                "-- ends the options",
                fun _ ->
                    assertThat
                        (tokenize
                            [
                                "--"
                                "-v"
                            ]
                         |> texts "<PROJECT>")
                        (isEqualTo [ "-v" ])
            )

            test (
                "a repeatable argument takes every remaining positional token",
                fun _ ->
                    let files = Argument.create "<FILES>" Value.file |> Argument.many

                    assertThat
                        (tokenizeWith
                            noEnvironment
                            false
                            files.Items
                            [
                                "a"
                                "b"
                                "c"
                            ]
                         |> texts "<FILES>")
                        (isEqualTo
                            [
                                "a"
                                "b"
                                "c"
                            ])
            )

            test (
                "rest collects the positional tokens left after the arguments",
                fun _ ->
                    let run =
                        args {
                            let! script = Argument.create "<SCRIPT>" Value.file |> Argument.required
                            and! rest = Args.rest "<ARGS>"
                            return script, rest
                        }

                    let result =
                        tokenizeWith
                            noEnvironment
                            true
                            run.Items
                            [
                                "build.fsx"
                                "--target"
                                "-x"
                            ]

                    assertThat (texts "<SCRIPT>" result) (isEqualTo [ "build.fsx" ])

                    assertThat
                        (texts "<ARGS>" result)
                        (isEqualTo
                            [
                                "--target"
                                "-x"
                            ])

                    assertThat (errors result) (isEqualTo [])
            )

            test (
                "without stopping at the first positional, later options are still parsed",
                fun _ ->
                    let run =
                        args {
                            let! script = Argument.create "<SCRIPT>" Value.file |> Argument.required
                            and! rest = Args.rest "<ARGS>"
                            return script, rest
                        }

                    assertThat
                        (tokenizeWith
                            noEnvironment
                            false
                            run.Items
                            [
                                "build.fsx"
                                "--target"
                            ]
                         |> errors
                         |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("--target", None) ])
            )

            test (
                "an environment variable fills an option missing from the command line",
                fun _ ->
                    let environment name =
                        if name = "JOBS" then
                            Some "8"
                        else
                            None

                    let values = (tokenizeWith environment false items []).Values

                    assertThat
                        (values.["--jobs"])
                        (isEqualTo
                            [
                                {
                                    Text = "8"
                                    Source = Source.EnvironmentVariable "JOBS"
                                    OptionSource = Source.EnvironmentVariable "JOBS"
                                }
                            ])
            )

            test (
                "the command line wins over the environment variable",
                fun _ ->
                    let environment name =
                        if name = "JOBS" then
                            Some "8"
                        else
                            None

                    assertThat
                        (tokenizeWith
                            environment
                            false
                            items
                            [
                                "-j"
                                "2"
                            ]
                         |> texts "--jobs")
                        (isEqualTo [ "2" ])
            )

            test (
                "an option with an implicit value takes it when the value is missing",
                fun _ ->
                    let items =
                        CliOption.create "--pre-release" Value.string
                        |> CliOption.withShort 'p'
                        |> CliOption.withImplicitValue "beta"
                        |> CliOption.many
                        |> _.Items

                    let values arguments =
                        tokenizeWith noEnvironment false items arguments |> texts "--pre-release"

                    assertThat (values [ "--pre-release" ]) (isEqualTo [ "beta" ])
                    assertThat (values [ "--pre-release=alpha" ]) (isEqualTo [ "alpha" ])
                    assertThat (values [ "-p" ]) (isEqualTo [ "beta" ])
                    assertThat (values [ "-palpha" ]) (isEqualTo [ "alpha" ])
            )

            test (
                "an option with an implicit value leaves the next token to the arguments",
                fun _ ->
                    let items =
                        args {
                            let! _ =
                                CliOption.create "--pre-release" Value.string
                                |> CliOption.withShort 'p'
                                |> CliOption.withImplicitValue "beta"
                                |> CliOption.optional

                            and! _ = Argument.create "<DIRECTORY>" Value.string |> Argument.many
                            return ()
                        }
                        |> _.Items

                    let result =
                        tokenizeWith
                            noEnvironment
                            false
                            items
                            [
                                "--pre-release"
                                "alpha"
                                "-p"
                                "beta"
                            ]

                    assertThat
                        (texts "--pre-release" result)
                        (isEqualTo
                            [
                                "beta"
                                "beta"
                            ])

                    assertThat
                        (texts "<DIRECTORY>" result)
                        (isEqualTo
                            [
                                "alpha"
                                "beta"
                            ])
            )

            test (
                "isShortHelp matches -h bundled with known short options",
                fun _ ->
                    let restFlag =
                        Flag.create "--run" |> Flag.withShort 'r' |> Flag.rest "<ARGS>" |> _.Items

                    let options = Item.options (items @ restFlag)

                    assertThat (Tokenizer.isShortHelp options "-h") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-vh") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-hv") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-vhw") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-hh") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-hc") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-hj2") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-hr") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-rh") (isEqualTo true)
                    assertThat (Tokenizer.isShortHelp options "-rhv") (isEqualTo true)

                    assertThat (Tokenizer.isShortHelp options "-hfoo") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "-xh") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "-v") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "-ch") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "-rhx") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "-") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "--") (isEqualTo false)
                    assertThat (Tokenizer.isShortHelp options "--help") (isEqualTo false)
            )

            test (
                "CliOption.withPlaceholder updates MissingOptionValue",
                fun _ ->
                    let items =
                        CliOption.create "--port" Value.int
                        |> CliOption.withPlaceholder "<PORT>"
                        |> CliOption.optional
                        |> _.Items

                    assertThat
                        (tokenizeWith noEnvironment false items [ "--port" ]
                         |> errors
                         |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.MissingOptionValue("--port", "<PORT>") ])
            )

            test (
                "hidden options and flags parse normally and are not suggested on typos",
                fun _ ->
                    let items =
                        args {
                            let! secret =
                                CliOption.create "--secret" Value.string
                                |> CliOption.withShort 's'
                                |> CliOption.withAlias "--token"
                                |> CliOption.hidden
                                |> CliOption.optional

                            and! trace =
                                Flag.create "--trace"
                                |> Flag.withNegation
                                |> Flag.hidden
                                |> Flag.bool

                            return secret, trace
                        }
                        |> _.Items

                    let parsed =
                        tokenizeWith
                            noEnvironment
                            false
                            items
                            [
                                "--secret"
                                "abc"
                                "--no-trace"
                            ]

                    assertThat (texts "--secret" parsed) (isEqualTo [ "abc" ])
                    assertThat (texts "--trace" parsed) (isEqualTo [ "false" ])
                    assertThat (errors parsed) (isEqualTo [])

                    assertThat
                        (tokenizeWith noEnvironment false items [ "--secert" ]
                         |> errors
                         |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("--secert", None) ])

                    assertThat
                        (tokenizeWith noEnvironment false items [ "--tokne" ]
                         |> errors
                         |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("--tokne", None) ])

                    assertThat
                        (tokenizeWith noEnvironment false items [ "--no-trcae" ]
                         |> errors
                         |> List.map _.Kind)
                        (isEqualTo [ CliErrorKind.UnknownOption("--no-trcae", None) ])
            )
        ]
    )
