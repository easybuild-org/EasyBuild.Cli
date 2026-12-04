module internal EasyBuild.Cli.CliProcess

open System
open System.Threading
open System.Threading.Tasks
open Fable.Core
open Fable.Core.JsInterop

/// A blocking wait puts the cancellation in an <c>AggregateException</c>.
let rec isCancellation (error: exn) : bool =
    match error with
    | :? OperationCanceledException -> true
    | _ when isNull (box error) || isNull error.InnerException -> false
    | error -> isCancellation error.InnerException

let describe (full: bool) (error: exn) : string =
    if Compiler.isJavaScript || Compiler.isTypeScript then
        // JavaScript code can throw any value.
        emitJsExpr (error, full) "(($1 && $0?.stack) || ($0?.message ?? String($0)))"
    elif full then
        error.ToString()
    else
        error.Message

let exitNow (code: int) : unit =
    if Compiler.isJavaScript || Compiler.isTypeScript then
        emitJsStatement code "process.exit($0)"
    else
        exit code

/// Stops the process after the delay. The result cancels the stop.
let exitAfter (delay: TimeSpan) (code: int) : unit -> unit =
    if Compiler.isJavaScript || Compiler.isTypeScript then
        let timer: obj =
            emitJsExpr (delay.TotalMilliseconds, code) "setTimeout(() => process.exit($1), $0)"

        fun () -> emitJsStatement timer "clearTimeout($0)"
    else
        let stop = new CancellationTokenSource()

        Task
            .Delay(delay, stop.Token)
            .ContinueWith(
                (fun (_: Task) -> exit code),
                TaskContinuationOptions.OnlyOnRanToCompletion
            )
        |> ignore

        fun () -> stop.Cancel()

/// Calls <c>action</c> on Ctrl+C instead of stopping the process. The result removes the listener.
let onInterrupt (action: unit -> unit) : unit -> unit =
    if Compiler.isJavaScript || Compiler.isTypeScript then
        let listener: obj = emitJsExpr action "() => $0()"
        emitJsStatement listener "process.on('SIGINT', $0)"
        fun () -> emitJsStatement listener "process.off('SIGINT', $0)"
    else
        let listener =
            ConsoleCancelEventHandler(fun _ event ->
                event.Cancel <- true
                action ()
            )

        Console.CancelKeyPress.AddHandler listener
        fun () -> Console.CancelKeyPress.RemoveHandler listener

/// Gives the exit code of the run. On JavaScript, which cannot wait, it sets the exit code of the process later.
let waitFor (cleanUp: unit -> unit) (failure: int) (run: Task<int>) : int =
    if Compiler.isJavaScript || Compiler.isTypeScript then
        // A pending promise does not keep Node.js alive.
        let keepAlive: obj = emitJsExpr () "setInterval(() => {}, 2147483647)"

        emitJsStatement
            (run, cleanUp, failure, keepAlive)
            """$0.finally(() => { clearInterval($3); $1(); }).then(
            (code) => { process.exitCode = code; },
            (error) => { console.error(error); process.exitCode = $2; })"""

        0
    else
        try
            run.GetAwaiter().GetResult()
        finally
            cleanUp ()
