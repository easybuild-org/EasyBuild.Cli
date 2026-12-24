
import { Args_succeed } from "./Args.js";
import { isEmpty, ofSeq, empty } from "fable-library-js/List.js";
import { Node$1 } from "./Command.js";
import { CliProblemModule_message, Cli$2 } from "./Definition.js";
import { commandLine } from "./Parse.js";
import { cli as cli_1 } from "./Verify.js";
import { task } from "fable-library-js/TaskBuilder.js";
import { startAsPromise, cancel, createCancellationToken, isCancellationRequested } from "fable-library-js/Async.js";
import { Report_warning, Report_deprecations, Report_create, Report_renderWith } from "./Report.js";
import { Help_page, Help_renderWith } from "./Help.js";
import { join, trimEnd } from "fable-library-js/String.js";
import { Completion_answer, CompletionInstall_steps, CompletionInstall_tryIt, CompletionInstall_invocation, Completion_script } from "./Completion/Completion.js";
import { map, singleton, append, delay, toList } from "fable-library-js/Seq.js";
import { waitFor, exitNow, exitAfter, onInterrupt, describe, isCancellation } from "./Process.js";
import { fromSeconds } from "fable-library-js/TimeSpan.js";
import { CliRuntime, CliRuntimeModule_system } from "./Runtime.js";
import { FSharpRef } from "fable-library-js/Types.js";
import { fromResult } from "fable-library-js/Task.js";

/**
 * Creates a CLI with its program name. It has no command and no global option.
 */
export function create(name) {
    return new Cli$2(name, undefined, "", Args_succeed(undefined), new Node$1(/* Group */ 1, [empty()]), (_arg) => undefined, false);
}

/**
 * Sets the text that <c>--version</c> shows.
 */
export function withVersion(version, cli) {
    return new Cli$2(cli.Name, version, cli.Description, cli.Globals, cli.Root, cli.Configuration, cli.HelpCommand);
}

/**
 * Sets the description at the top of the root help.
 */
export function withHelp(help, cli) {
    return new Cli$2(cli.Name, cli.Version, help, cli.Globals, cli.Root, cli.Configuration, cli.HelpCommand);
}

/**
 * Sets the commands of the CLI.
 */
export function withCommands(commands, cli) {
    return new Cli$2(cli.Name, cli.Version, cli.Description, cli.Globals, new Node$1(/* Group */ 1, [commands]), cli.Configuration, cli.HelpCommand);
}

/**
 * Sets the options and arguments of a CLI without commands.
 */
export function withArgs(args, cli) {
    return new Cli$2(cli.Name, cli.Version, cli.Description, cli.Globals, new Node$1(/* Leaf */ 0, [args]), cli.Configuration, cli.HelpCommand);
}

/**
 * Sets the global options. The user can give them before or after the command, and help shows them on each page.
 */
export function withGlobals(globals, cli) {
    return new Cli$2(cli.Name, cli.Version, cli.Description, globals, cli.Root, cli.Configuration, cli.HelpCommand);
}

/**
 * Sets the function that reads a configuration key. See <c>CliOption.withConfigurationKey</c>.
 */
export function withConfiguration(configuration, cli) {
    return new Cli$2(cli.Name, cli.Version, cli.Description, cli.Globals, cli.Root, configuration, cli.HelpCommand);
}

/**
 * Adds a <c>help</c> command to the root. <c>my-app help build</c> shows the same help as <c>my-app build --help</c>.
 */
export function withHelpCommand(cli) {
    return new Cli$2(cli.Name, cli.Version, cli.Description, cli.Globals, cli.Root, cli.Configuration, true);
}

/**
 * Parses a command line.
 * 
 * <c>environment</c> reads an environment variable. The function has no side effects.
 * An <c>Error</c> contains all the usage errors, in the order of the command line.
 */
export function parse(environment, arguments$, cli) {
    return commandLine(environment, arguments$, cli);
}

/**
 * Finds the mistakes in the definition of a CLI.
 * 
 * An empty list means that the definition has no known mistake.
 */
export function verify(cli) {
    return cli_1(cli);
}

/**
 * Runs a CLI with a runtime and gives the exit code.
 * 
 * The function writes help, version, completion output and error reports with the runtime. For a parsed command, it calls <c>handler</c>.
 */
export function runWith(runtime, arguments$, handler, cli) {
    const builder$0040 = task();
    return builder$0040.Run(builder$0040.Delay(() => {
        const codes = runtime.ExitCodes;
        const arguments$_1 = ofSeq(arguments$);
        const cancelled = () => isCancellationRequested(runtime.CancellationToken);
        const error = (message) => {
            runtime.Error((runtime.ErrorStyle.Error("error:") + " ") + message);
        };
        return builder$0040.TryWith(builder$0040.Delay(() => {
            let style_1, invocation;
            const problems = runtime.Verify ? verify(cli) : empty();
            if (isEmpty(problems)) {
                const matchValue = parse(runtime.Environment, arguments$_1, cli);
                if (matchValue.tag === 1) {
                    runtime.Error(Report_renderWith(runtime.ErrorStyle, Report_create(cli, arguments$_1, matchValue.fields[0])));
                    return builder$0040.Return(codes.UsageError);
                }
                else {
                    switch (matchValue.fields[0].tag) {
                        case 1: {
                            runtime.Out(Help_renderWith(runtime.OutStyle, runtime.Width, Help_page(cli, matchValue.fields[0].fields[1], matchValue.fields[0].fields[0])));
                            return builder$0040.Return(codes.Success);
                        }
                        case 2: {
                            runtime.Out(matchValue.fields[0].fields[0]);
                            return builder$0040.Return(codes.Success);
                        }
                        case 3: {
                            const shell = matchValue.fields[0].fields[0];
                            const commandName = matchValue.fields[0].fields[1];
                            runtime.Out(trimEnd(Completion_script(shell, commandName), "\n"));
                            return builder$0040.Combine(runtime.OutIsTerminal ? ((style_1 = runtime.ErrorStyle, (invocation = CompletionInstall_invocation(cli.Name, shell, commandName), (runtime.Error(join("\n", toList(delay(() => append(singleton(""), delay(() => append(singleton(style_1.Heading("Try it in this shell:")), delay(() => append(singleton("  " + CompletionInstall_tryIt(shell, invocation)), delay(() => append(singleton(""), delay(() => append(singleton(style_1.Heading("Install it:")), delay(() => map((step) => ("  " + step), CompletionInstall_steps(shell, invocation, commandName)))))))))))))))), builder$0040.Zero())))) : builder$0040.Zero(), builder$0040.Delay(() => builder$0040.Return(codes.Success)));
                        }
                        case 4: {
                            runtime.Out(Completion_answer(cli, matchValue.fields[0].fields[0]));
                            return builder$0040.Return(codes.Success);
                        }
                        default:
                            return builder$0040.Combine(builder$0040.For(Report_deprecations(cli, arguments$_1), (_arg_1) => {
                                runtime.Error(Report_warning(runtime.ErrorStyle, _arg_1));
                                return builder$0040.Zero();
                            }), builder$0040.Delay(() => builder$0040.Bind(handler(matchValue.fields[0].fields[0], matchValue.fields[0].fields[1], runtime.CancellationToken), (_arg_2) => (cancelled() ? builder$0040.Return(codes.Interrupted) : builder$0040.Return(_arg_2)))));
                    }
                }
            }
            else {
                return builder$0040.Combine(builder$0040.For(problems, (_arg) => {
                    error(CliProblemModule_message(cli.Name, _arg));
                    return builder$0040.Zero();
                }), builder$0040.Delay(() => builder$0040.Return(codes.HandlerFailure)));
            }
        }), (_arg_3) => {
            const exn = _arg_3;
            const isInterrupted = cancelled();
            return builder$0040.Combine(!(isInterrupted && isCancellation(exn)) ? ((error(describe(runtime.ShowExceptionDetails, exn)), builder$0040.Zero())) : builder$0040.Zero(), builder$0040.Delay(() => (isInterrupted ? builder$0040.Return(codes.Interrupted) : builder$0040.Return(codes.HandlerFailure))));
        });
    }));
}

const interruptGracePeriod = fromSeconds(5);

function runInProcess(observesCancellation, arguments$, handler, cli) {
    const cancellation = createCancellationToken();
    let runtime;
    const bind$0040 = CliRuntimeModule_system();
    runtime = (new CliRuntime(bind$0040.Environment, bind$0040.Out, bind$0040.Error, bind$0040.OutStyle, bind$0040.ErrorStyle, bind$0040.OutIsTerminal, bind$0040.Width, bind$0040.Verify, bind$0040.ShowExceptionDetails, bind$0040.ExitCodes, cancellation));
    const interrupted = runtime.ExitCodes.Interrupted | 0;
    const cancelExit = new FSharpRef(() => {
    });
    const removeListener = (observesCancellation) ? onInterrupt(() => {
        if (observesCancellation && !isCancellationRequested(cancellation)) {
            cancelExit.contents = exitAfter(interruptGracePeriod, interrupted);
            try {
                cancel(cancellation);
            }
            catch (matchValue) {
            }
        }
        else {
            exitNow(interrupted);
        }
    }) : (() => {
    });
    return waitFor(() => {
        removeListener();
        cancelExit.contents();
    }, runtime.ExitCodes.HandlerFailure, runWith(runtime, arguments$, handler, cli)) | 0;
}

/**
 * Runs a CLI in the process and gives the exit code for <c>main</c>.
 * 
 * Ctrl+C cancels the token of the handler. A second Ctrl+C, or the end of the grace period, stops the process.
 * On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
 */
export function runTask(arguments$, handler, cli) {
    return runInProcess(true, arguments$, handler, cli) | 0;
}

/**
 * Runs a CLI in the process with a synchronous handler and gives the exit code for <c>main</c>.
 * 
 * Ctrl+C stops the process immediately.
 * On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
 */
export function run(arguments$, handler, cli) {
    return runInProcess(false, arguments$, (globals, command, _arg) => fromResult(handler(globals, command)), cli) | 0;
}

/**
 * Runs a CLI in the process with an <c>Async</c> handler and gives the exit code for <c>main</c>.
 * 
 * Ctrl+C cancels the workflow. A second Ctrl+C, or the end of the grace period, stops the process.
 * On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
 */
export function runAsync(arguments$, handler, cli) {
    return runInProcess(true, arguments$, (globals, command, cancellationToken) => startAsPromise(handler(globals, command), cancellationToken), cli) | 0;
}

/**
 * Runs a CLI whose commands have handlers from <c>Command.handle</c>, and gives the exit code for <c>main</c>.
 * 
 * Ctrl+C cancels the token of the handler, as <c>Cli.runTask</c> does.
 * 
 * On JavaScript, the function gives 0 and sets <c>process.exitCode</c> when the handler finishes.
 */
export function runHandlers(arguments$, cli) {
    return runInProcess(true, arguments$, (globals, handler, cancellationToken) => handler(globals)(cancellationToken), cli) | 0;
}

