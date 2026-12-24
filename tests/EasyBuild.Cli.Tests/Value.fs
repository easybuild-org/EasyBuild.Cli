module EasyBuild.Cli.Tests.Value

open System
open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open EasyBuild.Cli.Tests.Snapshots
open type Scriptorium.Quill.Test

type Port = Port of int

let port: Value<Port> =
    Value.create
        "<PORT>"
        (fun raw ->
            match Int32.TryParse raw with
            | true, number when number > 0 && number < 65536 -> Ok(Port number)
            | _ -> Error $"'{raw}' is not a port"
        )
    |> Value.withFormat (fun (Port number) -> number.ToString())
    |> Value.withNote "1 to 65535"

let parse (value: Value<'T>) (raw: string) = value.Parse raw

let optionHelp (description: Args<'T>) =
    Help.page (Cli.create "app" |> Cli.withArgs description) HelpDetail.Long []
    |> Help.render

type Configuration =
    | Debug
    | Release

let configuration =
    Value.choice
        [
            "debug", Debug
            "release", Release
        ]

let tests =
    testList (
        "Value",
        [
            test (
                "string accepts any text",
                fun _ -> assertThat (Value.string.Parse "hello") (isEqualTo (Ok "hello"))
            )

            test (
                "int parses an integer",
                fun _ -> assertThat (Value.int.Parse "42") (isEqualTo (Ok 42))
            )

            test (
                "int rejects text that is not an integer",
                fun _ ->
                    assertThat
                        (Value.int.Parse "many")
                        (isEqualTo (Error "'many' is not an integer"))
            )

            test (
                "choice parses a known key",
                fun _ -> assertThat (configuration.Parse "release") (isEqualTo (Ok Release))
            )

            test (
                "choice rejects an unknown key and lists the keys",
                fun _ ->
                    assertThat
                        (configuration.Parse "fast")
                        (isEqualTo (Error "'fast' is not one of: debug, release"))
            )

            test (
                "choice suggests a close key on typos and case mismatches",
                fun _ ->
                    assertThat
                        (configuration.Parse "relase")
                        (isEqualTo (
                            Error "'relase' is not one of: debug, release; did you mean 'release'?"
                        ))

                    assertThat
                        (configuration.Parse "Release")
                        (isEqualTo (
                            Error "'Release' is not one of: debug, release; did you mean 'release'?"
                        ))

                    assertThat
                        (configuration.Parse "RELEASE")
                        (isEqualTo (
                            Error "'RELEASE' is not one of: debug, release; did you mean 'release'?"
                        ))

                    assertThat
                        (configuration.Parse "RELASE")
                        (isEqualTo (
                            Error "'RELASE' is not one of: debug, release; did you mean 'release'?"
                        ))

                    let shortChoices =
                        Value.choice
                            [
                                "js", "js"
                                "py", "py"
                            ]

                    assertThat
                        (shortChoices.Parse "JS")
                        (isEqualTo (Error "'JS' is not one of: js, py; did you mean 'js'?"))

                    let singleCharChoices =
                        Value.choice
                            [
                                "a", 1
                                "b", 2
                            ]

                    assertThat
                        (singleCharChoices.Parse "")
                        (isEqualTo (Error "'' is not one of: a, b"))

                    let shells =
                        Value.choice
                            [
                                "bash", "bash"
                                "zsh", "zsh"
                                "fish", "fish"
                                "pwsh", "pwsh"
                            ]

                    assertThat
                        (shells.Parse "tcsh")
                        (isEqualTo (Error "'tcsh' is not one of: bash, zsh, fish, pwsh"))

                    assertThat
                        (shells.Parse "bas")
                        (isEqualTo (
                            Error "'bas' is not one of: bash, zsh, fish, pwsh; did you mean 'bash'?"
                        ))
            )

            test (
                "choice lists its keys as choices and in its placeholder",
                fun _ ->
                    assertThat
                        configuration.Choices
                        (isEqualTo
                            [
                                "debug"
                                "release"
                            ])

                    assertThat configuration.Placeholder (isEqualTo "<debug|release>")
            )

            test (
                "choice caps its placeholder at four items",
                fun _ ->
                    let four =
                        Value.choice
                            [
                                "trace", 0
                                "debug", 1
                                "info", 2
                                "warn", 3
                            ]

                    assertThat four.Placeholder (isEqualTo "<trace|debug|info|warn>")

                    let five =
                        Value.choice
                            [
                                "trace", 0
                                "debug", 1
                                "info", 2
                                "warn", 3
                                "error", 4
                            ]

                    assertThat five.Placeholder (isEqualTo "<VALUE>")

                    assertThat
                        five.Choices
                        (isEqualTo
                            [
                                "trace"
                                "debug"
                                "info"
                                "warn"
                                "error"
                            ])

                    let empty: Value<int> = Value.choice []
                    assertThat empty.Placeholder (isEqualTo "<VALUE>")
                    assertThat empty.Choices (isEqualTo [])
            )

            test (
                "choice formats a value back to its key",
                fun _ -> assertThat (Value.format configuration Release) (isEqualTo "release")
            )

            test (
                "int formats a value as an integer",
                fun _ -> assertThat (Value.format Value.int 4) (isEqualTo "4")
            )

            test (
                "map transforms the parsed value and keeps the choices",
                fun _ ->
                    let mapped = configuration |> Value.map (fun value -> value = Release)

                    assertThat (mapped.Parse "release") (isEqualTo (Ok true))

                    assertThat
                        mapped.Choices
                        (isEqualTo
                            [
                                "debug"
                                "release"
                            ])
            )

            test (
                "map drops the format function",
                fun _ ->
                    let mapped = Value.int |> Value.map (fun number -> number * 2)
                    assertThat mapped.Format.IsNone isTrue
            )

            test (
                "withFormat sets the format function",
                fun _ ->
                    let mapped =
                        Value.int
                        |> Value.map (fun number -> number * 2)
                        |> Value.withFormat (fun number -> $"{number / 2} x 2")

                    assertThat (Value.format mapped 8) (isEqualTo "4 x 2")
            )

            test (
                "tryMap converts a valid value and reports a wrong one",
                fun _ ->
                    let port =
                        Value.int
                        |> Value.withPlaceholder "<PORT>"
                        |> Value.tryMap (fun number ->
                            if number > 0 && number < 65536 then
                                Ok(uint16 number)
                            else
                                Error $"'{number}' is not a port"
                        )

                    assertThat (port.Parse "8080") (isEqualTo (Ok 8080us))
                    assertThat (port.Parse "0") (isEqualTo (Error "'0' is not a port"))
                    assertThat (port.Parse "http") (isEqualTo (Error "'http' is not an integer"))
                    assertThat port.Placeholder (isEqualTo "<PORT>")
                    assertThat port.Format.IsNone isTrue
            )

            test (
                "validate keeps a valid value",
                fun _ ->
                    let positive =
                        Value.int
                        |> Value.validate (fun number ->
                            if number > 0 then
                                Ok number
                            else
                                Error "must be positive"
                        )

                    assertThat (positive.Parse "3") (isEqualTo (Ok 3))
                    assertThat (positive.Parse "-3") (isEqualTo (Error "must be positive"))
            )

            test (
                "file and directory set their hint",
                fun _ ->
                    assertThat Value.file.Hint (isEqualTo ValueHint.File)
                    assertThat Value.directory.Hint (isEqualTo ValueHint.Directory)
            )

            test (
                "withCompletion sets the completion source",
                fun _ ->
                    let runtime =
                        Value.string
                        |> Value.withCompletion (fun _ ->
                            [
                                "linux-x64"
                                "win-x64"
                            ]
                        )

                    assertThat
                        (runtime.Complete
                         |> Option.map (fun complete -> complete "" |> List.map _.Label))
                        (isEqualTo (
                            Some
                                [
                                    "linux-x64"
                                    "win-x64"
                                ]
                        ))
            )

            test (
                "withCompletionCandidates keeps the descriptions through list and keyValue",
                fun _ ->
                    let runtime =
                        Value.string
                        |> Value.withCompletionCandidates (fun _ ->
                            [
                                {
                                    Label = "linux-x64"
                                    Description = "Linux"
                                }
                            ]
                        )

                    let candidates (value: Value<'T>) typed =
                        value.Complete.Value typed
                        |> List.map (fun candidate -> candidate.Label, candidate.Description)

                    assertThat (candidates runtime "") (isEqualTo [ "linux-x64", "Linux" ])

                    assertThat
                        (candidates (Value.list ',' runtime) "a,")
                        (isEqualTo [ "a,linux-x64", "Linux" ])

                    assertThat
                        (candidates (Value.keyValue '=' Value.string runtime) "RID=")
                        (isEqualTo [ "RID=linux-x64", "Linux" ])
            )

            test (
                "list does not use the completion function of an item with choices",
                fun _ ->
                    let level =
                        Value.choice
                            [
                                "debug", 1
                                "info", 2
                            ]
                        |> Value.withCompletion (fun _ -> [ "other" ])

                    assertThat
                        ((Value.list ',' level).Complete.Value "debug," |> List.map _.Label)
                        (isEqualTo
                            [
                                "debug,debug"
                                "debug,info"
                            ])
            )

            test (
                "int64 parses integers beyond the range of int",
                fun _ ->
                    assertThat (parse Value.int64 "9000000000") (isEqualTo (Ok 9_000_000_000L))

                    assertThat
                        (parse Value.int64 "nine")
                        (isEqualTo (Error "'nine' is not an integer"))
            )

            test (
                "float parses a number with a dot whatever the culture",
                fun _ ->
                    assertThat (parse Value.float "1.5") (isEqualTo (Ok 1.5))
                    assertThat (parse Value.float "-2") (isEqualTo (Ok -2.0))
                    assertThat (parse Value.float "1e3") (isEqualTo (Ok 1000.0))
                    assertThat (Value.format Value.float 0.25) (isEqualTo "0.25")
            )

            test (
                "float rejects a comma, NaN and infinity",
                fun _ ->
                    assertThat (parse Value.float "1,5") (isEqualTo (Error "'1,5' is not a number"))
                    assertThat (parse Value.float "NaN") (isEqualTo (Error "'NaN' is not a number"))

                    assertThat
                        (parse Value.float "Infinity")
                        (isEqualTo (Error "'Infinity' is not a number"))

                    for raw in
                        [
                            ""
                            "."
                            "+"
                            "1e"
                            " 1"
                            "0x10"
                            "1_000"
                            "1e999"
                        ] do
                        assertThat
                            (parse Value.float raw)
                            (isEqualTo (Error $"'{raw}' is not a number"))
            )

            test (
                "float accepts a leading dot, a sign and an exponent",
                fun _ ->
                    assertThat (parse Value.float ".5") (isEqualTo (Ok 0.5))
                    assertThat (parse Value.float "+1.25E-2") (isEqualTo (Ok 0.0125))
            )

            test (
                "list splits one token and parses each part",
                fun _ ->
                    let numbers = Value.list ',' Value.int

                    assertThat
                        (parse numbers "1,2,3")
                        (isEqualTo (
                            Ok
                                [
                                    1
                                    2
                                    3
                                ]
                        ))

                    assertThat (parse numbers "") (isEqualTo (Ok []))
                    assertThat (parse numbers "1,x,3") (isEqualTo (Error "'x' is not an integer"))
                    assertThat numbers.Placeholder (isEqualTo "<INTEGER>,...")

                    assertThat
                        (Value.format
                            numbers
                            [
                                1
                                2
                            ])
                        (isEqualTo "1,2")
            )

            test (
                "list completes the part after the last separator",
                fun _ ->
                    let configurations = Value.list ',' configuration
                    let complete = configurations.Complete.Value
                    let complete typed = complete typed |> List.map _.Label
                    assertThat (complete "debug,r") (isEqualTo [ "debug,release" ])

                    assertThat
                        (complete "")
                        (isEqualTo
                            [
                                "debug"
                                "release"
                            ])
            )

            test (
                "keyValue splits at the first separator",
                fun _ ->
                    let property = Value.keyValue '=' Value.string Value.string

                    assertThat
                        (parse property "Configuration=Release")
                        (isEqualTo (Ok("Configuration", "Release")))

                    assertThat (parse property "a=b=c") (isEqualTo (Ok("a", "b=c")))
                    assertThat (parse property "a=") (isEqualTo (Ok("a", "")))

                    assertThat
                        (parse property "=b")
                        (isEqualTo (Error "'=b' is not in the form KEY=VALUE"))

                    assertThat
                        (parse property "ab")
                        (isEqualTo (Error "'ab' is not in the form KEY=VALUE"))

                    assertThat property.Placeholder (isEqualTo "<KEY>=<VALUE>")
            )

            test (
                "keyValue joins the placeholders and the notes of its parts",
                fun _ ->
                    let weight =
                        Value.keyValue
                            ':'
                            (Value.string |> Value.withPlaceholder "<NAME>")
                            (Value.between 1 9 Value.int)

                    assertThat weight.Placeholder (isEqualTo "<NAME>:<INTEGER>")
                    assertThat weight.Note (isEqualTo (Some "<INTEGER>: between 1 and 9"))

                    assertThat
                        (Value.keyValue '=' Value.string Value.int).Placeholder
                        (isEqualTo "<KEY>=<INTEGER>")
            )

            test (
                "between adds its range after the note of the value",
                fun _ ->
                    let jobs = Value.int |> Value.withNote "per core" |> Value.between 1 8
                    assertThat jobs.Note (isEqualTo (Some "per core, between 1 and 8"))
            )

            test (
                "list shows the note of its item for each part, and keeps its path kind",
                fun _ ->
                    let numbers = Value.list ',' (Value.between 1 8 Value.int)
                    assertThat numbers.Note (isEqualTo (Some "each: between 1 and 8"))
                    assertThat (Value.list ',' Value.file).Hint (isEqualTo ValueHint.File)
            )

            test (
                "list and keyValue show the possible values that a long choice leaves out of its placeholder",
                fun _ ->
                    let level =
                        Value.choice
                            [
                                "trace", 0
                                "debug", 1
                                "info", 2
                                "warn", 3
                                "error", 4
                            ]

                    let levels = Value.list ',' level

                    assertThat levels.Placeholder (isEqualTo "<VALUE>,...")

                    assertThat
                        levels.Note
                        (isEqualTo (Some "each: possible values: trace, debug, info, warn, error"))

                    let pair = Value.keyValue '=' Value.string level

                    assertThat pair.Placeholder (isEqualTo "<KEY>=<VALUE>")

                    assertThat
                        pair.Note
                        (isEqualTo (
                            Some "<VALUE>: possible values: trace, debug, info, warn, error"
                        ))

                    let short =
                        Value.list
                            ','
                            (Value.choice
                                [
                                    "fast", 0
                                    "safe", 1
                                ])

                    assertThat short.Placeholder (isEqualTo "<fast|safe>,...")
                    assertThat short.Note (isEqualTo None)
            )

            test (
                "keyValue parses the key and the value with their own values",
                fun _ ->
                    let weight = Value.keyValue ':' Value.string Value.int
                    assertThat (parse weight "linux:3") (isEqualTo (Ok("linux", 3)))

                    assertThat
                        (parse weight "linux:many")
                        (isEqualTo (Error "'many' is not an integer"))

                    assertThat (Value.format weight ("linux", 3)) (isEqualTo "linux:3")
            )

            test (
                "between accepts the bounds and rejects values outside them",
                fun _ ->
                    let jobs = Value.between 1 64 Value.int
                    assertThat (parse jobs "1") (isEqualTo (Ok 1))
                    assertThat (parse jobs "64") (isEqualTo (Ok 64))
                    assertThat (parse jobs "0") (isEqualTo (Error "'0' is not between 1 and 64"))
                    assertThat (parse jobs "x") (isEqualTo (Error "'x' is not an integer"))
                    assertThat jobs.Note (isEqualTo (Some "between 1 and 64"))
            )

            test (
                "duration parses amounts with units",
                fun _ ->
                    assertThat
                        (parse Value.duration "30s")
                        (isEqualTo (Ok(TimeSpan.FromSeconds 30.0)))

                    assertThat
                        (parse Value.duration "1h30m")
                        (isEqualTo (Ok(TimeSpan.FromMinutes 90.0)))

                    assertThat
                        (parse Value.duration "500ms")
                        (isEqualTo (Ok(TimeSpan.FromMilliseconds 500.0)))

                    assertThat (parse Value.duration "2d") (isEqualTo (Ok(TimeSpan.FromDays 2.0)))
            )

            test (
                "duration rejects a number without a unit and unknown units",
                fun _ ->
                    let invalid raw =
                        Error $"'{raw}' is not a duration, such as 30s, 5m or 1h30m"

                    for raw in
                        [
                            "30"
                            "5x"
                            "h"
                            ""
                            "1.5h"
                            "-5m"
                            "10675200d"
                            "18446744073709552s"
                            "9223372036854775807ms1ms"
                        ] do
                        assertThat (parse Value.duration raw) (isEqualTo (invalid raw))
            )

            test (
                "duration formats with the largest units first",
                fun _ ->
                    assertThat
                        (Value.format Value.duration (TimeSpan.FromMinutes 90.0))
                        (isEqualTo "1h30m")

                    assertThat
                        (Value.format Value.duration (TimeSpan.FromMilliseconds 1500.0))
                        (isEqualTo "1s500ms")

                    assertThat (Value.format Value.duration TimeSpan.Zero) (isEqualTo "0s")
            )

            test (
                "uri accepts an absolute URI and keeps its text",
                fun _ ->
                    match parse Value.uri "https://example.com/feed/v3" with
                    | Ok uri ->
                        assertThat
                            (Value.format Value.uri uri)
                            (isEqualTo "https://example.com/feed/v3")
                    | Error reason -> failwith reason

                    for raw in
                        [
                            "feed/v3"
                            "/tmp/file"
                            "\\\\server\\share"
                        ] do
                        assertThat
                            (parse Value.uri raw |> Result.map ignore)
                            (isEqualTo (Error $"'{raw}' is not an absolute URI"))
            )

            test (
                "guid parses a GUID",
                fun _ ->
                    let text = "6f9619ff-8b86-d011-b42d-00c04fc964ff"

                    assertThat
                        (parse Value.guid text |> Result.map (Value.format Value.guid))
                        (isEqualTo (Ok text))

                    assertThat (parse Value.guid "nope") (isEqualTo (Error "'nope' is not a GUID"))
            )

            test (
                "a custom value parses, formats and documents itself",
                fun context ->
                    assertThat (parse port "8080") (isEqualTo (Ok(Port 8080)))
                    assertThat (parse port "0") (isEqualTo (Error "'0' is not a port"))

                    let help =
                        CliOption.create "--port" port
                        |> CliOption.withHelp "Port to listen on"
                        |> CliOption.defaultTo (Port 8080)
                        |> optionHelp

                    snapshot context help
            )

            test (
                "the help of a value is shown next to an argument",
                fun context ->
                    let help =
                        Argument.create "<JOBS>" (Value.between 1 64 Value.int)
                        |> Argument.withHelp "Parallel jobs"
                        |> Argument.required
                        |> optionHelp

                    snapshot context help
            )
        ]
    )
