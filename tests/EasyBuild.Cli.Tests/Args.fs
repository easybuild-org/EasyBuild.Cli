module EasyBuild.Cli.Tests.Args

open EasyBuild.Cli
open EasyBuild.Cli.Advanced
open Scriptorium.Nib.Assertion
open type Scriptorium.Quill.Test

let internal fromCommandLine (entries: (string * string list) list) : ParsedValues =
    let mutable index = 0

    entries
    |> List.map (fun (key, texts) ->
        let tokens =
            texts
            |> List.map (fun text ->
                index <- index + 1

                {
                    Text = text
                    Source = Source.CommandLine index
                    OptionSource = Source.CommandLine index
                }
            )

        key, tokens
    )
    |> Map.ofList
    :> ParsedValues

let internal fromEnvironment (key: string) (variable: string) (text: string) : ParsedValues =
    Map.ofList
        [
            key,
            [
                {
                    Text = text
                    Source = Source.EnvironmentVariable variable
                    OptionSource = Source.EnvironmentVariable variable
                }
            ]
        ]
    :> ParsedValues

let internal noValues: ParsedValues = Map.empty

let keys (args: Args<'T>) =
    args.Items |> Item.flatten |> List.choose Item.key

let kinds (result: Result<'T, CliError list>) =
    match result with
    | Ok _ -> []
    | Error errors -> errors |> List.map _.Kind

let jobs = CliOption.create "--jobs" Value.int |> CliOption.required

let name = CliOption.create "--name" Value.string |> CliOption.required

type Pair =
    {
        Jobs: int
        Name: string
    }

type Target =
    | Runtime of string
    | Portable

let target =
    Args.oneOf
        [
            CliOption.create "--runtime" Value.string
            |> CliOption.required
            |> Args.map Runtime
            Flag.create "--portable" |> Flag.bool |> Args.map (fun _ -> Portable)
        ]

let source =
    Args.oneOf
        [
            Args.map2
                (fun _ _ -> ())
                (CliOption.create "--url" Value.string |> CliOption.required)
                (CliOption.create "--branch" Value.string |> CliOption.optional)
            |> Args.withHeading "Remote"
            CliOption.create "--file" Value.file |> CliOption.required |> Args.map ignore
        ]

let signing =
    args {
        let! key = CliOption.create "--sign-key" Value.file |> CliOption.required
        and! password = CliOption.create "--sign-password" Value.string |> CliOption.required
        return key, password
    }
    |> Args.optional

let tests =
    testList (
        "Args",
        [
            test (
                "succeed returns its value and has no items",
                fun _ ->
                    let args = Args.succeed 42
                    assertThat (args.Run noValues) (isEqualTo (Ok 42))
                    assertThat args.Items.IsEmpty isTrue
            )

            test (
                "the computation expression takes a bare option as optional and a bare flag as a bool",
                fun _ ->
                    let bare =
                        args {
                            let! filter =
                                CliOption.create "--filter" Value.string
                                |> CliOption.withHelp "Filter"

                            and! watch = Flag.create "--watch"
                            and! jobs = jobs
                            return filter, watch, jobs
                        }

                    let parse arguments =
                        match
                            Cli.parse
                                (fun _ -> None)
                                arguments
                                (Cli.create "app" |> Cli.withArgs bare)
                        with
                        | Ok(CliResult.Parsed((), values, _)) -> Ok values
                        | Ok other -> failwith $"unexpected %A{other}"
                        | Error errors -> Error(errors |> List.map _.Kind)

                    assertThat
                        (parse
                            [
                                "--watch"
                                "--jobs"
                                "2"
                            ])
                        (isEqualTo (Ok(None, true, 2)))

                    assertThat
                        (parse
                            [
                                "--filter"
                                "unit"
                                "--jobs"
                                "2"
                            ])
                        (isEqualTo (Ok(Some "unit", false, 2)))
            )

            test (
                "the computation expression combines values and keeps the item order",
                fun _ ->
                    let pair =
                        args {
                            let! jobs = jobs
                            and! name = name

                            return
                                {
                                    Jobs = jobs
                                    Name = name
                                }
                        }

                    let values =
                        fromCommandLine
                            [
                                "--jobs", [ "2" ]
                                "--name", [ "app" ]
                            ]

                    assertThat
                        (keys pair)
                        (isEqualTo
                            [
                                "--jobs"
                                "--name"
                            ])

                    assertThat
                        (pair.Run values)
                        (isEqualTo (
                            Ok
                                {
                                    Jobs = 2
                                    Name = "app"
                                }
                        ))
            )

            test (
                "the pipeline gives the same items as the computation expression",
                fun _ ->
                    let pipeline =
                        Args.succeed (fun jobs name ->
                            {
                                Jobs = jobs
                                Name = name
                            }
                        )
                        |> Args.append jobs
                        |> Args.append name

                    assertThat
                        (keys pipeline)
                        (isEqualTo
                            [
                                "--jobs"
                                "--name"
                            ])
            )

            test (
                "errors from every part are collected",
                fun _ ->
                    let pair =
                        args {
                            let! jobs = jobs
                            and! name = name
                            return jobs, name
                        }

                    assertThat
                        (pair.Run(fromCommandLine [ "--jobs", [ "many" ] ]) |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue("--jobs", "'many' is not an integer")
                                CliErrorKind.MissingRequiredOption("--name", "<VALUE>", None, None)
                            ])
            )

            test (
                "a required option reports a repeat at the second token",
                fun _ ->
                    let result =
                        jobs.Run(
                            fromCommandLine
                                [
                                    "--jobs",
                                    [
                                        "1"
                                        "2"
                                    ]
                                ]
                        )

                    assertThat
                        result
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.RepeatedOption "--jobs")
                                        (Some(Source.CommandLine 2))
                                ]
                        ))
            )

            test (
                "an invalid value points at its token",
                fun _ ->
                    let result = jobs.Run(fromCommandLine [ "--jobs", [ "many" ] ])

                    assertThat
                        result
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.InvalidValue(
                                            "--jobs",
                                            "'many' is not an integer"
                                        ))
                                        (Some(Source.CommandLine 1))
                                ]
                        ))
            )

            test (
                "an optional option gives None when absent",
                fun _ ->
                    let filter = CliOption.create "--filter" Value.string |> CliOption.optional
                    assertThat (filter.Run noValues) (isEqualTo (Ok None))

                    assertThat
                        (filter.Run(fromCommandLine [ "--filter", [ "Parser" ] ]))
                        (isEqualTo (Ok(Some "Parser")))
            )

            test (
                "defaultTo gives the default when absent and shows it formatted",
                fun _ ->
                    let configuration =
                        CliOption.create
                            "--configuration"
                            (Value.choice
                                [
                                    "debug", true
                                    "release", false
                                ])
                        |> CliOption.defaultTo true

                    assertThat (configuration.Run noValues) (isEqualTo (Ok true))

                    assertThat
                        (Item.options configuration.Items |> List.map _.DefaultText)
                        (isEqualTo [ Some "debug" ])
            )

            test (
                "a value from an environment variable is used like a command-line value",
                fun _ ->
                    assertThat (jobs.Run(fromEnvironment "--jobs" "JOBS" "8")) (isEqualTo (Ok 8))
            )

            test (
                "many collects every value and every error",
                fun _ ->
                    let defines = CliOption.create "--define" Value.int |> CliOption.many

                    assertThat
                        (defines.Run(
                            fromCommandLine
                                [
                                    "--define",
                                    [
                                        "1"
                                        "2"
                                    ]
                                ]
                        ))
                        (isEqualTo (
                            Ok
                                [
                                    1
                                    2
                                ]
                        ))

                    assertThat
                        (defines.Run(
                            fromCommandLine
                                [
                                    "--define",
                                    [
                                        "a"
                                        "b"
                                    ]
                                ]
                         )
                         |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue("--define", "'a' is not an integer")
                                CliErrorKind.InvalidValue("--define", "'b' is not an integer")
                            ])
            )

            test (
                "CliOption.atLeastOne requires at least one value and collects every value and error",
                fun _ ->
                    let defines =
                        CliOption.create "--define" Value.int
                        |> CliOption.withEnvironmentVariable "DEFINES"
                        |> CliOption.atLeastOne

                    assertThat
                        (defines.Run noValues)
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.MissingRequiredOption(
                                            "--define",
                                            "<INTEGER>",
                                            Some "DEFINES",
                                            None
                                        ))
                                        None
                                ]
                        ))

                    assertThat
                        (defines.Run(
                            fromCommandLine
                                [
                                    "--define",
                                    [
                                        "1"
                                        "2"
                                    ]
                                ]
                        ))
                        (isEqualTo (
                            Ok
                                [
                                    1
                                    2
                                ]
                        ))

                    assertThat
                        (defines.Run(fromEnvironment "--define" "DEFINES" "42"))
                        (isEqualTo (Ok [ 42 ]))

                    assertThat
                        (defines.Run(
                            fromCommandLine
                                [
                                    "--define",
                                    [
                                        "a"
                                        "b"
                                    ]
                                ]
                         )
                         |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue("--define", "'a' is not an integer")
                                CliErrorKind.InvalidValue("--define", "'b' is not an integer")
                            ])

                    assertThat
                        (Item.options defines.Items
                         |> List.map (fun metadata -> metadata.Required, metadata.Repeatable))
                        (isEqualTo [ true, true ])
            )

            test (
                "a bool flag uses its last state",
                fun _ ->
                    let color = Flag.create "--color" |> Flag.withNegation |> Flag.defaultTo true

                    assertThat (color.Run noValues) (isEqualTo (Ok true))

                    assertThat
                        (color.Run(
                            fromCommandLine
                                [
                                    "--color",
                                    [
                                        "true"
                                        "false"
                                    ]
                                ]
                        ))
                        (isEqualTo (Ok false))
            )

            test (
                "a counted flag counts its occurrences",
                fun _ ->
                    let verbose = Flag.create "--verbose" |> Flag.count

                    assertThat
                        (verbose.Run(
                            fromCommandLine
                                [
                                    "--verbose",
                                    [
                                        "true"
                                        "true"
                                        "true"
                                    ]
                                ]
                        ))
                        (isEqualTo (Ok 3))
            )

            test (
                "arguments are required, optional or many",
                fun _ ->
                    let project = Argument.create "<PROJECT>" Value.file |> Argument.required
                    let output = Argument.create "<OUTPUT>" Value.directory |> Argument.optional
                    let files = Argument.create "<FILES>" Value.file |> Argument.many

                    assertThat
                        (project.Run noValues |> kinds)
                        (isEqualTo [ CliErrorKind.MissingRequiredArgument "<PROJECT>" ])

                    assertThat (output.Run noValues) (isEqualTo (Ok None))

                    assertThat
                        (files.Run(
                            fromCommandLine
                                [
                                    "<FILES>",
                                    [
                                        "a"
                                        "b"
                                    ]
                                ]
                        ))
                        (isEqualTo (
                            Ok
                                [
                                    "a"
                                    "b"
                                ]
                        ))
            )

            test (
                "Argument.defaultTo gives the default when absent, parses when present and formats DefaultText",
                fun _ ->
                    let configuration =
                        Argument.create
                            "<CONFIGURATION>"
                            (Value.choice
                                [
                                    "debug", true
                                    "release", false
                                ])
                        |> Argument.defaultTo true

                    assertThat (configuration.Run noValues) (isEqualTo (Ok true))

                    assertThat
                        (configuration.Run(fromCommandLine [ "<CONFIGURATION>", [ "release" ] ]))
                        (isEqualTo (Ok false))

                    assertThat
                        (configuration.Run(fromCommandLine [ "<CONFIGURATION>", [ "unknown" ] ])
                         |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue(
                                    "<CONFIGURATION>",
                                    "'unknown' is not one of: debug, release"
                                )
                            ])

                    assertThat
                        (Item.arguments configuration.Items
                         |> List.map (fun metadata ->
                             metadata.Required, metadata.Repeatable, metadata.DefaultText
                         ))
                        (isEqualTo [ false, false, Some "debug" ])
            )

            test (
                "Argument.atLeastOne requires at least one value and collects every value and error",
                fun _ ->
                    let counts = Argument.create "<COUNTS>" Value.int |> Argument.atLeastOne

                    assertThat
                        (counts.Run noValues)
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.MissingRequiredArgument "<COUNTS>")
                                        None
                                ]
                        ))

                    assertThat
                        (counts.Run(
                            fromCommandLine
                                [
                                    "<COUNTS>",
                                    [
                                        "1"
                                        "2"
                                    ]
                                ]
                        ))
                        (isEqualTo (
                            Ok
                                [
                                    1
                                    2
                                ]
                        ))

                    assertThat
                        (counts.Run(
                            fromCommandLine
                                [
                                    "<COUNTS>",
                                    [
                                        "a"
                                        "b"
                                    ]
                                ]
                         )
                         |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.InvalidValue("<COUNTS>", "'a' is not an integer")
                                CliErrorKind.InvalidValue("<COUNTS>", "'b' is not an integer")
                            ])

                    assertThat
                        (Item.arguments counts.Items
                         |> List.map (fun metadata -> metadata.Required, metadata.Repeatable))
                        (isEqualTo [ true, true ])
            )

            test (
                "oneOf runs the alternative given on the command line",
                fun _ ->
                    assertThat
                        (target.Run(fromCommandLine [ "--runtime", [ "linux-x64" ] ]))
                        (isEqualTo (Ok(Runtime "linux-x64")))

                    assertThat
                        (target.Run(fromCommandLine [ "--portable", [ "true" ] ]))
                        (isEqualTo (Ok Portable))
            )

            test (
                "oneOf reports a missing alternative",
                fun _ ->
                    assertThat
                        (target.Run noValues |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.MissingAlternative
                                    [
                                        "--runtime"
                                        "--portable"
                                    ]
                            ])
            )

            test (
                "oneOf reports two alternatives at the second one",
                fun _ ->
                    let values =
                        fromCommandLine
                            [
                                "--runtime", [ "linux-x64" ]
                                "--portable", [ "true" ]
                            ]

                    assertThat
                        (target.Run values)
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.ConflictingAlternatives(
                                            "--runtime",
                                            "--portable"
                                        ))
                                        (Some(Source.CommandLine 2))
                                ]
                        ))
            )

            test (
                "oneOf names the given options of two alternatives",
                fun _ ->
                    let values =
                        fromCommandLine
                            [
                                "--branch", [ "main" ]
                                "--file", [ "data.json" ]
                            ]

                    assertThat
                        (source.Run values)
                        (isEqualTo (
                            Error
                                [
                                    CliError.create
                                        (CliErrorKind.ConflictingAlternatives("--branch", "--file"))
                                        (Some(Source.CommandLine 2))
                                ]
                        ))
            )

            test (
                "oneOf names the required options of a missing alternative",
                fun _ ->
                    assertThat
                        (source.Run noValues |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.MissingAlternative
                                    [
                                        "--url"
                                        "--file"
                                    ]
                            ])
            )

            test (
                "oneOf describes its alternatives as an exclusive group",
                fun _ ->
                    match target.Items with
                    | [ Item.Exclusive alternatives ] ->
                        assertThat (List.length alternatives) (isEqualTo 2)
                    | _ -> failwith "expected one exclusive group"
            )

            test (
                "an optional group gives None, Some, or the missing part",
                fun _ ->
                    assertThat (signing.Run noValues) (isEqualTo (Ok None))

                    assertThat
                        (signing.Run(
                            fromCommandLine
                                [
                                    "--sign-key", [ "key.snk" ]
                                    "--sign-password", [ "secret" ]
                                ]
                        ))
                        (isEqualTo (Ok(Some("key.snk", "secret"))))

                    assertThat
                        (signing.Run(fromCommandLine [ "--sign-key", [ "key.snk" ] ]) |> kinds)
                        (isEqualTo
                            [
                                CliErrorKind.MissingRequiredOption(
                                    "--sign-password",
                                    "<VALUE>",
                                    None,
                                    None
                                )
                            ])
            )

            test (
                "an optional group is described as all or none",
                fun _ ->
                    match signing.Items with
                    | [ Item.AllOrNone items ] -> assertThat (List.length items) (isEqualTo 2)
                    | _ -> failwith "expected one all-or-none group"
            )

            test (
                "rest returns the remaining texts",
                fun _ ->
                    let rest = Args.rest "<ARGS>"

                    assertThat
                        (rest.Run(
                            fromCommandLine
                                [
                                    "<ARGS>",
                                    [
                                        "--target"
                                        "-x"
                                    ]
                                ]
                        ))
                        (isEqualTo (
                            Ok
                                [
                                    "--target"
                                    "-x"
                                ]
                        ))
            )

            test (
                "validate reports a cross-field error",
                fun _ ->
                    let range =
                        args {
                            let! minimum = CliOption.create "--min" Value.int |> CliOption.required
                            and! maximum = CliOption.create "--max" Value.int |> CliOption.required
                            return minimum, maximum
                        }
                        |> Args.validate (fun (minimum, maximum) ->
                            if minimum <= maximum then
                                Ok(minimum, maximum)
                            else
                                Error "--min must not be greater than --max"
                        )

                    assertThat
                        (range.Run(
                            fromCommandLine
                                [
                                    "--min", [ "5" ]
                                    "--max", [ "1" ]
                                ]
                         )
                         |> kinds)
                        (isEqualTo
                            [ CliErrorKind.Validation "--min must not be greater than --max" ])
            )

            test (
                "tryMap can change the type of the result",
                fun _ ->
                    let jobs =
                        CliOption.create "--jobs" Value.int
                        |> CliOption.required
                        |> Args.tryMap (fun jobs ->
                            if jobs > 0 then
                                Ok $"%i{jobs} jobs"
                            else
                                Error "--jobs must be positive"
                        )

                    assertThat
                        (jobs.Run(fromCommandLine [ "--jobs", [ "4" ] ]))
                        (isEqualTo (Ok "4 jobs"))

                    assertThat
                        (jobs.Run(fromCommandLine [ "--jobs", [ "0" ] ]) |> kinds)
                        (isEqualTo [ CliErrorKind.Validation "--jobs must be positive" ])
            )

            test (
                "validate keeps a valid result",
                fun _ ->
                    let jobs =
                        CliOption.create "--jobs" Value.int
                        |> CliOption.required
                        |> Args.validate (fun jobs ->
                            if jobs > 0 then
                                Ok jobs
                            else
                                Error "--jobs must be positive"
                        )

                    assertThat (jobs.Run(fromCommandLine [ "--jobs", [ "4" ] ])) (isEqualTo (Ok 4))

                    assertThat
                        (jobs.Run(fromCommandLine [ "--jobs", [ "0" ] ]) |> kinds)
                        (isEqualTo [ CliErrorKind.Validation "--jobs must be positive" ])
            )
        ]
    )
