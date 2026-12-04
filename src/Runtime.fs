namespace EasyBuild.Cli

open System
open System.Threading
open Scriptorium
open Fable.Core
open Fable.Core.JsInterop
open System.Diagnostics
open System.Reflection

/// The exit codes that a run gives.
type ExitCodes =
    {
        /// Help, version and completion output. The default is 0.
        Success: int
        /// An exception in the handler, or a mistake that verification finds. The default is 1.
        HandlerFailure: int
        /// A command line with usage errors. The default is 2.
        UsageError: int
        /// A run that the user stops with Ctrl+C. The default is 130.
        Interrupted: int
    }

/// Exit codes.
[<RequireQualifiedAccess>]
module ExitCodes =

    /// 0 for success, 1 for a handler failure, 2 for a usage error and 130 for an interrupted run.
    let standard: ExitCodes =
        {
            Success = 0
            HandlerFailure = 1
            UsageError = 2
            Interrupted = 130
        }

/// The connection between a run and its process: input, output and settings.
///
/// Tests use a runtime with fake writers. See <c>Cli.runWith</c>.
[<NoComparison; NoEquality>]
type CliRuntime =
    {
        /// Reads an environment variable.
        Environment: string -> string option
        /// Writes text to the standard output.
        Out: string -> unit
        /// Writes text to the standard error.
        Error: string -> unit
        /// The style of the standard output.
        OutStyle: TextStyle
        /// The style of the standard error.
        ErrorStyle: TextStyle
        /// The number of columns that help wraps to. <c>None</c> does not wrap.
        Width: int option
        /// True to run <c>Cli.verify</c> before the parser, and to show the full exception of a failed handler.
        Verify: bool
        /// The exit codes.
        ExitCodes: ExitCodes
        /// The token that stops the handler.
        CancellationToken: CancellationToken
    }

/// Runtimes and styles.
[<RequireQualifiedAccess>]
module CliRuntime =

    /// Writes headings, labels, errors, warnings and hints with ANSI colors.
    let colored: TextStyle =
        {
            Heading = Ink.underline >> Ink.bold
            Label = Ink.bold
            Error = Ink.red >> Ink.bold
            Warning = Ink.yellow >> Ink.bold
            Pointer = Ink.red
            Hint = Ink.green
        }

    let private environment (name: string) =
        Environment.GetEnvironmentVariable name |> Option.ofObj

    let private colorsEnabled (redirected: bool) =
        not redirected
        && (environment "NO_COLOR").IsNone
        && environment "TERM" <> Some "dumb"

    let private isDebugBuild () =
        if Compiler.isJavaScript || Compiler.isTypeScript then
            false
        else
            match Assembly.GetEntryAssembly() with
            | null -> false
            | assembly ->
                match assembly.GetCustomAttribute<DebuggableAttribute>() with
                | null -> false
                // Only debug builds disable the JIT optimizer.
                | attribute -> attribute.IsJITOptimizerDisabled

    let private isOutputRedirected () : bool =
        if Compiler.isJavaScript || Compiler.isTypeScript then
            emitJsExpr () "process.stdout.isTTY !== true"
        else
            Console.IsOutputRedirected

    let private isErrorRedirected () : bool =
        if Compiler.isJavaScript || Compiler.isTypeScript then
            emitJsExpr () "process.stderr.isTTY !== true"
        else
            Console.IsErrorRedirected

    let private terminalWidth () : int =
        if Compiler.isJavaScript || Compiler.isTypeScript then
            emitJsExpr () "process.stdout.columns ?? 0"
        else
            Console.WindowWidth

    let private width () =
        match
            environment "COLUMNS"
            |> Option.bind (fun text ->
                match Int32.TryParse text with
                | true, value when value > 0 -> Some value
                | _ -> None
            )
        with
        | Some columns -> Some columns
        | None when isOutputRedirected () -> None
        | None ->
            try
                // Console.WindowWidth throws when the process has no console.
                match terminalWidth () with
                | value when value > 0 -> Some value
                | _ -> None
            with _ ->
                None

    /// The runtime of the process.
    ///
    /// Colors are on when the output is a terminal, <c>NO_COLOR</c> is not set and <c>TERM</c> is not <c>dumb</c>.
    /// Help wraps to <c>COLUMNS</c>, else to the terminal width. Help does not wrap when the output is not a terminal and <c>COLUMNS</c> is not set.
    /// Verification is on in a .NET debug build, and when <c>EASYBUILD_CLI_VERIFY</c> is <c>1</c> or <c>true</c>.
    let system () : CliRuntime =
        {
            Environment = environment
            Out = fun text -> Console.Out.WriteLine text
            Error = fun text -> Console.Error.WriteLine text
            OutStyle =
                if colorsEnabled (isOutputRedirected ()) then
                    colored
                else
                    TextStyle.plain
            ErrorStyle =
                if colorsEnabled (isErrorRedirected ()) then
                    colored
                else
                    TextStyle.plain
            Width = width ()
            Verify =
                isDebugBuild ()
                || (
                    match environment "EASYBUILD_CLI_VERIFY" with
                    | Some value -> value = "1" || value.ToLowerInvariant() = "true"
                    | None -> false
                )
            ExitCodes = ExitCodes.standard
            CancellationToken = CancellationToken.None
        }
