namespace EasyBuild.Cli

open System
open System.Threading
open System.Threading.Tasks
open Fable.Core

/// Functions to define, parse, check and run a CLI.
[<RequireQualifiedAccess>]
module Cli =

    /// <summary>
    /// Creates a CLI with its program name. It has no command and no global option.
    /// </summary>
    /// <param name="name">The program name.</param>
    let create (name: string) : Cli<unit, 'Command> =
        {
            Name = name
            Version = None
            Description = ""
            Globals = Args.succeed ()
            Root = Node.Group []
            Configuration = fun _ -> None
            HelpCommand = false
        }

    /// <summary>
    /// Sets the text that <c>--version</c> shows.
    /// </summary>
    /// <param name="version">The version text.</param>
    /// <param name="cli">The CLI.</param>
    let withVersion (version: string) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Version = Some version
        }

    /// <summary>
    /// Sets the description at the top of the root help.
    /// </summary>
    /// <param name="help">The description.</param>
    /// <param name="cli">The CLI.</param>
    let withHelp (help: string) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Description = help
        }

    /// <summary>
    /// Sets the commands of the CLI.
    /// </summary>
    /// <param name="commands">The commands.</param>
    /// <param name="cli">The CLI.</param>
    let withCommands
        (commands: Command<'Command> list)
        (cli: Cli<'Globals, 'Command>)
        : Cli<'Globals, 'Command>
        =
        { cli with
            Root = Node.Group commands
        }

    /// <summary>
    /// Sets the options and arguments of a CLI without commands.
    /// </summary>
    /// <param name="args">The options and arguments.</param>
    /// <param name="cli">The CLI.</param>
    let withArgs (args: Args<'Command>) (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            Root = Node.Leaf args
        }

    /// <summary>
    /// Sets the global options. The user can give them before or after the command, and help shows them on each page.
    /// </summary>
    /// <param name="globals">The global options.</param>
    /// <param name="cli">The CLI.</param>
    let withGlobals (globals: Args<'Globals>) (cli: Cli<unit, 'Command>) : Cli<'Globals, 'Command> =
        {
            Name = cli.Name
            Version = cli.Version
            Description = cli.Description
            Globals = globals
            Root = cli.Root
            Configuration = cli.Configuration
            HelpCommand = cli.HelpCommand
        }

    /// <summary>
    /// Sets the function that reads a configuration key. See <c>CliOption.withConfigurationKey</c>.
    /// </summary>
    /// <param name="configuration">The function that gives the value of a key, or <c>None</c>.</param>
    /// <param name="cli">The CLI.</param>
    let withConfiguration
        (configuration: string -> string option)
        (cli: Cli<'Globals, 'Command>)
        : Cli<'Globals, 'Command>
        =
        { cli with
            Configuration = configuration
        }

    /// <summary>
    /// Adds a <c>help</c> command to the root. <c>my-app help build</c> shows the same help as <c>my-app build --help</c>.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    let withHelpCommand (cli: Cli<'Globals, 'Command>) : Cli<'Globals, 'Command> =
        { cli with
            HelpCommand = true
        }

    /// <summary>
    /// Parses a command line.
    ///
    /// <c>environment</c> reads an environment variable. The function has no side effects.
    /// An <c>Error</c> contains all the usage errors, in the order of the command line.
    /// </summary>
    /// <param name="environment">The function that reads an environment variable.</param>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="cli">The CLI.</param>
    let parse
        (environment: string -> string option)
        (arguments: string seq)
        (cli: Cli<'Globals, 'Command>)
        : Result<CliResult<'Globals, 'Command>, CliError list>
        =
        Parse.commandLine environment arguments cli

    /// <summary>
    /// Finds the mistakes in the definition of a CLI.
    ///
    /// An empty list means that the definition has no known mistake.
    /// </summary>
    /// <param name="cli">The CLI.</param>
    let verify (cli: Cli<'Globals, 'Command>) : CliProblem list = Verify.cli cli

    /// <summary>
    /// Runs a CLI with a runtime and gives the exit code.
    ///
    /// The function writes help, version, completion output and error reports with the runtime. For a parsed command, it calls <c>handler</c>.
    /// </summary>
    /// <param name="runtime">The runtime that gives the environment and writes the output.</param>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code. It receives the token of the runtime.</param>
    /// <param name="cli">The CLI.</param>
    let runWith
        (runtime: CliRuntime)
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : Task<int>
        =
        task {
            let codes = runtime.ExitCodes
            let arguments = List.ofSeq arguments

            let cancelled () =
                runtime.CancellationToken.IsCancellationRequested

            let error (message: string) =
                runtime.Error(runtime.ErrorStyle.Error "error:" + " " + message)

            try
                let problems =
                    if runtime.Verify then
                        verify cli
                    else
                        []

                match problems with
                | _ :: _ ->
                    for problem in problems do
                        error (CliProblem.message cli.Name problem)

                    return codes.HandlerFailure
                | [] ->
                    match parse runtime.Environment arguments cli with
                    | Ok(CliResult.Parsed(globals, command)) ->
                        for message in Report.deprecations cli arguments do
                            runtime.Error(Report.warning runtime.ErrorStyle message)

                        let! code = handler globals command runtime.CancellationToken

                        // A handler can also return normally after Ctrl+C.
                        if cancelled () then
                            return codes.Interrupted
                        else
                            return code
                    | Ok(CliResult.ShowHelp(path, detail)) ->
                        runtime.Out(
                            Help.page cli detail path
                            |> Help.renderWith runtime.OutStyle runtime.Width
                        )

                        return codes.Success
                    | Ok(CliResult.ShowVersion version) ->
                        runtime.Out version
                        return codes.Success
                    | Ok(CliResult.ShowCompletionScript(shell, commandName)) ->
                        runtime.Out((Completion.script shell commandName).TrimEnd '\n')

                        if runtime.OutIsTerminal then
                            let style = runtime.ErrorStyle
                            let invocation = CompletionInstall.invocation cli.Name shell commandName

                            runtime.Error(
                                [
                                    ""
                                    style.Heading "Try it in this shell:"
                                    "  " + CompletionInstall.tryIt shell invocation
                                    ""
                                    style.Heading "Install it:"
                                    for step in CompletionInstall.steps shell invocation commandName do
                                        "  " + step
                                ]
                                |> String.concat "\n"
                            )

                        return codes.Success
                    | Ok(CliResult.Complete words) ->
                        runtime.Out(Completion.answer cli words)
                        return codes.Success
                    | Error errors ->
                        runtime.Error(
                            Report.create cli arguments errors
                            |> Report.renderWith runtime.ErrorStyle
                        )

                        return codes.UsageError
            with exn ->
                let isInterrupted = cancelled ()

                if not (isInterrupted && CliProcess.isCancellation exn) then
                    error (CliProcess.describe runtime.ShowExceptionDetails exn)

                if isInterrupted then
                    return codes.Interrupted
                else
                    return codes.HandlerFailure
        }

    let private interruptGracePeriod = TimeSpan.FromSeconds 5.0

    let private runInProcess
        (observesCancellation: bool)
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        let cancellation = new CancellationTokenSource()

        let runtime =
            { CliRuntime.system () with
                CancellationToken = cancellation.Token
            }

        let interrupted = runtime.ExitCodes.Interrupted

        let cancelExit = ref ignore

        let interrupt () =
            if observesCancellation && not cancellation.IsCancellationRequested then
                // Cancel runs callbacks of the handler, which can block or throw.
                cancelExit.Value <- CliProcess.exitAfter interruptGracePeriod interrupted

                try
                    cancellation.Cancel()
                with _ ->
                    ()
            else
                CliProcess.exitNow interrupted

        // Without a listener, Node.js stops the process even when a synchronous handler blocks the event loop.
        let needsListener =
            observesCancellation || not (Compiler.isJavaScript || Compiler.isTypeScript)

        let removeListener =
            if needsListener then
                CliProcess.onInterrupt interrupt
            else
                ignore

        let cleanUp () =
            removeListener ()
            cancelExit.Value()

        runWith runtime arguments handler cli
        |> CliProcess.waitFor cleanUp runtime.ExitCodes.HandlerFailure

    /// <summary>
    /// Runs a CLI in the process and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the token of the handler. A second Ctrl+C, or the end of the grace period, stops the process.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code. It receives the token that Ctrl+C cancels.</param>
    /// <param name="cli">The CLI.</param>
    let runTask
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> CancellationToken -> Task<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess true arguments handler cli

    /// <summary>
    /// Runs a CLI in the process with a synchronous handler and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C stops the process immediately.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code.</param>
    /// <param name="cli">The CLI.</param>
    let run
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> int)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess
            false
            arguments
            (fun globals command _ -> Task.FromResult(handler globals command))
            cli

    /// <summary>
    /// Runs a CLI in the process with an <c>Async</c> handler and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the workflow. A second Ctrl+C, or the end of the grace period, stops the process.
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="handler">The function that runs the parsed command and gives its exit code.</param>
    /// <param name="cli">The CLI.</param>
    let runAsync
        (arguments: string seq)
        (handler: 'Globals -> 'Command -> Async<int>)
        (cli: Cli<'Globals, 'Command>)
        : int
        =
        runInProcess
            true
            arguments
            (fun globals command cancellationToken ->
                if Compiler.isJavaScript || Compiler.isTypeScript then
                    // Fable compiles Task to a promise.
                    Async.StartAsPromise(handler globals command, cancellationToken)
                    |> unbox<Task<int>>
                else
                    Async.StartAsTask(
                        handler globals command,
                        cancellationToken = cancellationToken
                    )
            )
            cli

    /// <summary>
    /// Runs a CLI whose commands have handlers from <c>Command.handle</c>, and gives the exit code for <c>main</c>.
    ///
    /// Ctrl+C cancels the token of the handler, as <c>Cli.runTask</c> does.
    ///
    /// On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
    /// </summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="cli">The CLI. Each command gives its handler.</param>
    let runHandlers
        (arguments: string seq)
        (cli: Cli<'Globals, 'Globals -> CancellationToken -> Task<int>>)
        : int
        =
        runInProcess
            true
            arguments
            (fun globals handler cancellationToken -> handler globals cancellationToken)
            cli
