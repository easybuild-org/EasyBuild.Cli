
import { FSharpRef, Record } from "fable-library-js/Types.js";
import { class_type, bool_type, unit_type, lambda_type, option_type, string_type, record_type, int32_type } from "fable-library-js/Reflection.js";
import { equals, physicalHash } from "fable-library-js/Util.js";
import { TextStyleModule_plain, TextStyleModule_colored, TextStyle_$reflection } from "./Help.js";
import { value as value_4, ofNullable } from "fable-library-js/Option.js";
import { getEnvironmentVariable } from "fable-library-js/Environment.js";
import { tryParse } from "fable-library-js/Int32.js";
import { createCancellationToken } from "fable-library-js/Async.js";

/**
 * The exit codes that a run gives.
 */
export class ExitCodes extends Record {
    constructor(Success, HandlerFailure, UsageError, Interrupted) {
        super();
        this.Success = (Success | 0);
        this.HandlerFailure = (HandlerFailure | 0);
        this.UsageError = (UsageError | 0);
        this.Interrupted = (Interrupted | 0);
    }
}

export function ExitCodes_$reflection() {
    return record_type("EasyBuild.Cli.ExitCodes", [], ExitCodes, () => [["Success", int32_type], ["HandlerFailure", int32_type], ["UsageError", int32_type], ["Interrupted", int32_type]]);
}

export const ExitCodesModule_standard = new ExitCodes(0, 1, 2, 130);

/**
 * The connection between a run and its process: input, output and settings.
 * 
 * Tests use a runtime with fake writers. See <c>Cli.runWith</c>.
 */
export class CliRuntime extends Record {
    constructor(Environment, Out, Error$, OutStyle, ErrorStyle, OutIsTerminal, Width, Verify, ShowExceptionDetails, ExitCodes, CancellationToken) {
        super();
        this.Environment = Environment;
        this.Out = Out;
        this.Error = Error$;
        this.OutStyle = OutStyle;
        this.ErrorStyle = ErrorStyle;
        this.OutIsTerminal = OutIsTerminal;
        this.Width = Width;
        this.Verify = Verify;
        this.ShowExceptionDetails = ShowExceptionDetails;
        this.ExitCodes = ExitCodes;
        this.CancellationToken = CancellationToken;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function CliRuntime_$reflection() {
    return record_type("EasyBuild.Cli.CliRuntime", [], CliRuntime, () => [["Environment", lambda_type(string_type, option_type(string_type))], ["Out", lambda_type(string_type, unit_type)], ["Error", lambda_type(string_type, unit_type)], ["OutStyle", TextStyle_$reflection()], ["ErrorStyle", TextStyle_$reflection()], ["OutIsTerminal", bool_type], ["Width", option_type(int32_type)], ["Verify", bool_type], ["ShowExceptionDetails", bool_type], ["ExitCodes", ExitCodes_$reflection()], ["CancellationToken", class_type("System.Threading.CancellationToken")]]);
}

function CliRuntimeModule_environment(name) {
    return ofNullable(getEnvironmentVariable(name));
}

function CliRuntimeModule_colorsEnabled(redirected) {
    if (!redirected && (CliRuntimeModule_environment("NO_COLOR") == null)) {
        return !equals(CliRuntimeModule_environment("TERM"), "dumb");
    }
    else {
        return false;
    }
}

function CliRuntimeModule_isDebugBuild() {
    return false;
}

function CliRuntimeModule_isOutputRedirected() {
    return process.stdout.isTTY !== true;
}

function CliRuntimeModule_isErrorRedirected() {
    return process.stderr.isTTY !== true;
}

function CliRuntimeModule_terminalWidth() {
    return (process.stdout.columns ?? 0) | 0;
}

function CliRuntimeModule_width() {
    let matchValue_1;
    const option_1 = CliRuntimeModule_environment("COLUMNS");
    if (option_1 != null) {
        const text = (typeof option_1 === "string") ? option_1 : value_4(option_1);
        let matchValue;
        const cell = new FSharpRef(0);
        matchValue = [tryParse(text, 7, false, 32, cell), cell.contents];
        let matchResult;
        if (matchValue[0]) {
            if (matchValue[1] > 0) {
                matchResult = 0;
            }
            else {
                matchResult = 1;
            }
        }
        else {
            matchResult = 1;
        }
        switch (matchResult) {
            case 0: {
                matchValue_1 = matchValue[1];
                break;
            }
            default:
                matchValue_1 = undefined;
        }
    }
    else {
        matchValue_1 = undefined;
    }
    if (matchValue_1 == null) {
        if (CliRuntimeModule_isOutputRedirected()) {
            return undefined;
        }
        else {
            try {
                const matchValue_2 = CliRuntimeModule_terminalWidth() | 0;
                return (matchValue_2 > 0) ? matchValue_2 : undefined;
            }
            catch (matchValue_3) {
                return undefined;
            }
        }
    }
    else {
        return matchValue_1;
    }
}

/**
 * The runtime of the process.
 * 
 * Colors are on when the output is a terminal, <c>NO_COLOR</c> is not set and <c>TERM</c> is not <c>dumb</c>.
 * <c>OutIsTerminal</c> is true when the standard output is not redirected.
 * Help wraps to <c>COLUMNS</c>, else to the terminal width. Help does not wrap when the output is not a terminal and <c>COLUMNS</c> is not set.
 * Verification and exception details are on in a .NET debug build, and when <c>EASYBUILD_CLI_VERIFY</c> is <c>1</c> or <c>true</c>.
 */
export function CliRuntimeModule_system() {
    let debugging;
    if (CliRuntimeModule_isDebugBuild()) {
        debugging = true;
    }
    else {
        const matchValue = CliRuntimeModule_environment("EASYBUILD_CLI_VERIFY");
        if (matchValue == null) {
            debugging = false;
        }
        else {
            const value = (typeof matchValue === "string") ? matchValue : value_4(matchValue);
            debugging = ((value === "1") ? true : (value.toLowerCase() === "true"));
        }
    }
    return new CliRuntime(CliRuntimeModule_environment, (text) => {
        console.log(text);
    }, (text_1) => {
        console.error(text_1);
    }, CliRuntimeModule_colorsEnabled(CliRuntimeModule_isOutputRedirected()) ? TextStyleModule_colored : TextStyleModule_plain, CliRuntimeModule_colorsEnabled(CliRuntimeModule_isErrorRedirected()) ? TextStyleModule_colored : TextStyleModule_plain, !CliRuntimeModule_isOutputRedirected(), CliRuntimeModule_width(), debugging, debugging, ExitCodesModule_standard, createCancellationToken());
}

