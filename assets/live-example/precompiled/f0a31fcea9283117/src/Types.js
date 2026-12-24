
import { Record, Union } from "fable-library-js/Types.js";
import { record_type, list_type, option_type, union_type, string_type, int32_type } from "fable-library-js/Reflection.js";
import { isControl } from "fable-library-js/Char.js";
import { join, substring, indexOf, replace, format } from "fable-library-js/String.js";
import { value } from "fable-library-js/Option.js";
import { collect } from "fable-library-js/Seq.js";

/**
 * Where a raw value comes from.
 */
export class Source extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["CommandLine", "EnvironmentVariable", "Configuration"];
    }
}

export function Source_$reflection() {
    return union_type("EasyBuild.Cli.Source", [], Source, () => [[["index", int32_type]], [["name", string_type]], [["key", string_type]]]);
}

/**
 * The kinds of usage errors.
 */
export class CliErrorKind extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["UnknownOption", "UnknownCommand", "MissingOptionValue", "InvalidValue", "MissingRequiredOption", "MissingRequiredArgument", "RepeatedOption", "UnexpectedArgument", "UnexpectedValue", "MissingCommand", "MissingAlternative", "ConflictingAlternatives", "Validation"];
    }
    static MissingCommand = new CliErrorKind(9, []);
}

export function CliErrorKind_$reflection() {
    return union_type("EasyBuild.Cli.CliErrorKind", [], CliErrorKind, () => [[["name", string_type], ["suggestion", option_type(string_type)]], [["name", string_type], ["suggestion", option_type(string_type)]], [["name", string_type], ["placeholder", string_type]], [["name", string_type], ["reason", string_type]], [["name", string_type], ["placeholder", string_type], ["environmentVariable", option_type(string_type)], ["configurationKey", option_type(string_type)]], [["name", string_type]], [["name", string_type]], [["text", string_type]], [["name", string_type]], [], [["alternatives", list_type(string_type)]], [["first", string_type], ["second", string_type]], [["message", string_type]]]);
}

/**
 * A usage error.
 */
export class CliError extends Record {
    constructor(Kind, Source) {
        super();
        this.Kind = Kind;
        this.Source = Source;
    }
}

export function CliError_$reflection() {
    return record_type("EasyBuild.Cli.CliError", [], CliError, () => [["Kind", CliErrorKind_$reflection()], ["Source", option_type(Source_$reflection())]]);
}

export function ControlCharacters_visible(character) {
    let copyOfStruct;
    switch (character) {
        case "\t":
            return "\\t";
        case "\n":
            return "\\n";
        case "\r":
            return "\\r";
        default:
            if (isControl(character)) {
                return "\\x" + ((copyOfStruct = ~~character.charCodeAt(0), format('{0:' + "x2" + '}', copyOfStruct)));
            }
            else {
                return character;
            }
    }
}

export function Description_normalize(text) {
    return replace(text, "\r\n", "\n");
}

export function Description_firstParagraph(text) {
    const text_1 = Description_normalize(text);
    const matchValue = indexOf(text_1, "\n\n", 4) | 0;
    if (matchValue === -1) {
        return text_1;
    }
    else {
        return substring(text_1, 0, matchValue);
    }
}

/**
 * Creates a usage error.
 */
export function CliErrorModule_create(kind, source) {
    return new CliError(kind, source);
}

function CliErrorModule_describe(error) {
    const matchValue = error.Kind;
    switch (matchValue.tag) {
        case 1:
            if (matchValue.fields[1] == null) {
                return `unknown command '${matchValue.fields[0] || ""}'`;
            }
            else {
                return `unknown command '${matchValue.fields[0] || ""}', did you mean '${((typeof matchValue.fields[1] === "string") ? matchValue.fields[1] : value(matchValue.fields[1])) || ""}'?`;
            }
        case 2:
            return `option ${matchValue.fields[0] || ""} needs a value ${matchValue.fields[1] || ""}`;
        case 3:
            return `${matchValue.fields[0] || ""}: ${matchValue.fields[1] || ""}`;
        case 4:
            if (matchValue.fields[2] != null) {
                if (matchValue.fields[3] != null) {
                    const key_1 = (typeof matchValue.fields[3] === "string") ? matchValue.fields[3] : value(matchValue.fields[3]);
                    const variable_1 = (typeof matchValue.fields[2] === "string") ? matchValue.fields[2] : value(matchValue.fields[2]);
                    return `missing required option ${matchValue.fields[0] || ""} ${matchValue.fields[1] || ""} (or set ${variable_1 || ""} or configuration key ${key_1 || ""})`;
                }
                else {
                    const variable = (typeof matchValue.fields[2] === "string") ? matchValue.fields[2] : value(matchValue.fields[2]);
                    return `missing required option ${matchValue.fields[0] || ""} ${matchValue.fields[1] || ""} (or set ${variable || ""})`;
                }
            }
            else if (matchValue.fields[3] != null) {
                const key = (typeof matchValue.fields[3] === "string") ? matchValue.fields[3] : value(matchValue.fields[3]);
                return `missing required option ${matchValue.fields[0] || ""} ${matchValue.fields[1] || ""} (or set configuration key ${key || ""})`;
            }
            else {
                return `missing required option ${matchValue.fields[0] || ""} ${matchValue.fields[1] || ""}`;
            }
        case 5:
            return `missing required argument ${matchValue.fields[0] || ""}`;
        case 6:
            return `${matchValue.fields[0] || ""} can only be given once`;
        case 7:
            return `unexpected argument '${matchValue.fields[0] || ""}'`;
        case 8:
            return `option ${matchValue.fields[0] || ""} does not take a value`;
        case 9:
            return "expected a command";
        case 10:
            return `expected one of: ${join(", ", matchValue.fields[0]) || ""}`;
        case 11:
            return `${matchValue.fields[0] || ""} cannot be used with ${matchValue.fields[1] || ""}`;
        case 12:
            return matchValue.fields[0];
        default:
            if (matchValue.fields[1] == null) {
                return `unknown option '${matchValue.fields[0] || ""}'`;
            }
            else {
                return `unknown option '${matchValue.fields[0] || ""}', did you mean '${((typeof matchValue.fields[1] === "string") ? matchValue.fields[1] : value(matchValue.fields[1])) || ""}'?`;
            }
    }
}

/**
 * Gives the English message of an error. A value from the environment or the configuration names its source. Control characters other than a line break are written as escapes, for example <c>\x1b</c>.
 */
export function CliErrorModule_message(error) {
    let matchValue, name, key;
    const str = Description_normalize((matchValue = error.Source, (matchValue != null) ? ((matchValue.tag === 1) ? ((name = matchValue.fields[0], `${CliErrorModule_describe(error) || ""} (from environment variable ${name || ""})`)) : ((matchValue.tag === 2) ? ((key = matchValue.fields[0], `${CliErrorModule_describe(error) || ""} (from configuration key ${key || ""})`)) : CliErrorModule_describe(error))) : CliErrorModule_describe(error)));
    return Array.from(collect((character) => {
        if (character === "\n") {
            return "\n";
        }
        else {
            return ControlCharacters_visible(character);
        }
    }, str.split(""))).join('');
}

