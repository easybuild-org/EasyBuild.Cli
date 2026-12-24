module EasyBuild.Cli.Tests.Sources

open EasyBuild.Cli
open Scriptorium.Nib.Assertion
open type Scriptorium.Quill.Test

let jobs =
    CliOption.create "--jobs" Value.int
    |> CliOption.withEnvironmentVariable "JOBS"
    |> CliOption.withConfigurationKey "build.jobs"
    |> CliOption.defaultTo 1

let ci =
    Flag.create "--ci"
    |> Flag.withEnvironmentVariable "CI"
    |> Flag.withConfigurationKey "build.ci"
    |> Flag.bool

let cli (configuration: (string * string) list) =
    Cli.create "my-app"
    |> Cli.withArgs (Args.map2 (fun jobs ci -> jobs, ci) jobs ci)
    |> Cli.withConfiguration (fun key ->
        configuration |> List.tryFind (fst >> (=) key) |> Option.map snd
    )

let from (environment: (string * string) list) =
    fun name -> environment |> List.tryFind (fst >> (=) name) |> Option.map snd

let parse environment configuration arguments =
    match Cli.parse (from environment) arguments (cli configuration) with
    | Ok(CliResult.Parsed((), value, _)) -> Ok value
    | Ok other -> failwith $"unexpected %A{other}"
    | Error errors -> Error(errors |> List.map CliError.message)

let tests =
    testList (
        "Sources",
        [
            test (
                "values resolve from the command line, then the environment, then the configuration, then the default",
                fun _ ->
                    let environment = [ "JOBS", "4" ]
                    let configuration = [ "build.jobs", "8" ]

                    assertThat
                        (parse
                            environment
                            configuration
                            [
                                "--jobs"
                                "2"
                            ])
                        (isEqualTo (Ok(2, false)))

                    assertThat (parse environment configuration []) (isEqualTo (Ok(4, false)))
                    assertThat (parse [] configuration []) (isEqualTo (Ok(8, false)))
                    assertThat (parse [] [] []) (isEqualTo (Ok(1, false)))
            )

            test (
                "an invalid configuration value names its key",
                fun _ ->
                    assertThat
                        (parse [] [ "build.jobs", "many" ] [])
                        (isEqualTo (
                            Error
                                [
                                    "--jobs: 'many' is not an integer (from configuration key build.jobs)"
                                ]
                        ))
            )

            test (
                "a missing required option names its environment variable and configuration key",
                fun _ ->
                    let missing configure =
                        let port =
                            CliOption.create "--port" Value.int |> configure |> CliOption.required

                        Cli.create "my-app"
                        |> Cli.withArgs port
                        |> Cli.withConfiguration (fun _ -> None)
                        |> Cli.parse (from []) []
                        |> function
                            | Ok other -> failwith $"unexpected %A{other}"
                            | Error errors -> errors |> List.map CliError.message

                    assertThat
                        (missing id)
                        (isEqualTo [ "missing required option --port <INTEGER>" ])

                    assertThat
                        (missing (CliOption.withEnvironmentVariable "PORT"))
                        (isEqualTo [ "missing required option --port <INTEGER> (or set PORT)" ])

                    assertThat
                        (missing (CliOption.withConfigurationKey "server.port"))
                        (isEqualTo
                            [
                                "missing required option --port <INTEGER> (or set configuration key server.port)"
                            ])

                    assertThat
                        (missing (
                            CliOption.withEnvironmentVariable "PORT"
                            >> CliOption.withConfigurationKey "server.port"
                        ))
                        (isEqualTo
                            [
                                "missing required option --port <INTEGER> (or set PORT or configuration key server.port)"
                            ])
            )

            test (
                "a flag reads common boolean words from the environment",
                fun _ ->
                    for text, expected in
                        [
                            "1", true
                            "true", true
                            "YES", true
                            "on", true
                            "0", false
                            "false", false
                            "", false
                        ] do
                        assertThat (parse [ "CI", text ] [] []) (isEqualTo (Ok(1, expected)))

                    assertThat (parse [] [ "build.ci", "yes" ] []) (isEqualTo (Ok(1, true)))
            )

            test (
                "a flag rejects other words",
                fun _ ->
                    assertThat
                        (parse [ "CI", "maybe" ] [] [])
                        (isEqualTo (
                            Error
                                [
                                    "--ci: 'maybe' is not a boolean (true, false, 1, 0, yes, no, on, off) (from environment variable CI)"
                                ]
                        ))
            )

            test (
                "the command line flag wins over the environment",
                fun _ ->
                    assertThat (parse [ "CI", "maybe" ] [] [ "--ci" ]) (isEqualTo (Ok(1, true)))
            )
        ]
    )
