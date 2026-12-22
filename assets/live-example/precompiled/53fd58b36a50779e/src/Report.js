
import { Record } from "fable-library-js/Types.js";
import { list_type, option_type, record_type, int32_type, string_type } from "fable-library-js/Reflection.js";
import { Resolve_commandPath, Resolve_tokens, Resolve_resolve } from "./Resolve.js";
import { ItemModule_options } from "./Advanced.js";
import { ofArray, collect as collect_1, singleton, item as item_1, sumBy, length, map, ofSeq, empty, isEmpty, filter, mapIndexed, cons, take, choose, append } from "fable-library-js/List.js";
import { defaultArg, value as value_1 } from "fable-library-js/Option.js";
import { replace, format, join } from "fable-library-js/String.js";
import { tokenize } from "./Tokenizer.js";
import { isWhiteSpace, isControl } from "fable-library-js/Char.js";
import { empty as empty_1, singleton as singleton_1, append as append_1, delay, toList, exists, collect } from "fable-library-js/Seq.js";
import { CliErrorModule_message, CliError, CliErrorKind } from "./Types.js";
import { max } from "fable-library-js/Double.js";
import { TextStyleModule_plain, Help_page } from "./Help.js";
import { HelpDetail } from "./Definition.js";

/**
 * The position of a wrong token in the command line that an error report shows.
 */
export class ErrorLocation extends Record {
    constructor(CommandLine, Column, Length) {
        super();
        this.CommandLine = CommandLine;
        this.Column = (Column | 0);
        this.Length = (Length | 0);
    }
}

export function ErrorLocation_$reflection() {
    return record_type("EasyBuild.Cli.ErrorLocation", [], ErrorLocation, () => [["CommandLine", string_type], ["Column", int32_type], ["Length", int32_type]]);
}

/**
 * One error of an error report.
 */
export class ErrorReportEntry extends Record {
    constructor(Message, Location, Hint) {
        super();
        this.Message = Message;
        this.Location = Location;
        this.Hint = Hint;
    }
}

export function ErrorReportEntry_$reflection() {
    return record_type("EasyBuild.Cli.ErrorReportEntry", [], ErrorReportEntry, () => [["Message", string_type], ["Location", option_type(ErrorLocation_$reflection())], ["Hint", option_type(string_type)]]);
}

/**
 * The content of an error report. <c>Report.render</c> writes it as text.
 */
export class ErrorReport extends Record {
    constructor(Entries, Usage, HelpCommand) {
        super();
        this.Entries = Entries;
        this.Usage = Usage;
        this.HelpCommand = HelpCommand;
    }
}

export function ErrorReport_$reflection() {
    return record_type("EasyBuild.Cli.ErrorReport", [], ErrorReport, () => [["Entries", list_type(ErrorReportEntry_$reflection())], ["Usage", string_type], ["HelpCommand", string_type]]);
}

function Report_resolve(cli, arguments$) {
    return Resolve_resolve(ItemModule_options(cli.Globals.Items), cli.Version != null, cli.HelpCommand, true, cli.Root, Resolve_tokens(arguments$));
}

export function Report_commandPath(cli, arguments$) {
    return Resolve_commandPath(Report_resolve(cli, arguments$));
}

export function Report_deprecations(cli, arguments$) {
    let patternInput, matchValue, stopAtFirstPositional, option_3, items, deprecatedOptions, tokenized;
    const resolution = Report_resolve(cli, arguments$);
    return append(choose((tupledArg) => {
        let message;
        const option_1 = tupledArg[1].Deprecated;
        if (option_1 != null) {
            return (message = ((typeof option_1 === "string") ? option_1 : value_1(option_1)), `'${join(" ", cons(cli.Name, take((tupledArg[0] + 1) | 0, resolution.Path))) || ""}' is deprecated: ${message || ""}`);
        }
        else {
            return undefined;
        }
    }, mapIndexed((index, command) => [index, command], resolution.Commands)), (patternInput = ((matchValue = resolution.Target, (matchValue.tag === 0) ? ((stopAtFirstPositional = defaultArg((option_3 = matchValue.fields[0], (option_3 != null) ? option_3.StopAtFirstPositional : undefined), false), [append(cli.Globals.Items, matchValue.fields[1].Items), stopAtFirstPositional, append(resolution.Pending, resolution.Rest)])) : [cli.Globals.Items, false, resolution.Pending])), (items = patternInput[0], (deprecatedOptions = filter((metadata) => (metadata.Deprecated != null), ItemModule_options(items)), isEmpty(deprecatedOptions) ? empty() : ((tokenized = tokenize((_arg_1) => undefined, (_arg_2) => undefined, patternInput[1], empty(), items, patternInput[2]), choose((metadata_1) => {
        const matchValue_1 = metadata_1.Deprecated;
        let matchResult, message_2;
        if (matchValue_1 != null) {
            if (((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1), tokenized.Values.has(metadata_1.Long))) {
                matchResult = 0;
                message_2 = ((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1));
            }
            else {
                matchResult = 1;
            }
        }
        else {
            matchResult = 1;
        }
        switch (matchResult) {
            case 0:
                return `'${metadata_1.Long || ""}' is deprecated: ${message_2 || ""}`;
            default:
                return undefined;
        }
    }, deprecatedOptions)))))));
}

function Report_visible(character) {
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

function Report_quote(text) {
    const text_1 = Array.from(collect(Report_visible, text.split(""))).join('');
    if ((text_1 === "") ? true : exists(isWhiteSpace, text_1.split(""))) {
        return ("\'" + replace(text_1, "\'", "\'\\\'\'")) + "\'";
    }
    else {
        return text_1;
    }
}

function Report_withoutSuggestion(error) {
    const matchValue = error.Kind;
    let matchResult, name, suggestion, name_1, suggestion_1;
    switch (matchValue.tag) {
        case 0: {
            if (matchValue.fields[1] != null) {
                matchResult = 0;
                name = matchValue.fields[0];
                suggestion = ((typeof matchValue.fields[1] === "string") ? matchValue.fields[1] : value_1(matchValue.fields[1]));
            }
            else {
                matchResult = 2;
            }
            break;
        }
        case 1: {
            if (matchValue.fields[1] != null) {
                matchResult = 1;
                name_1 = matchValue.fields[0];
                suggestion_1 = ((typeof matchValue.fields[1] === "string") ? matchValue.fields[1] : value_1(matchValue.fields[1]));
            }
            else {
                matchResult = 2;
            }
            break;
        }
        default:
            matchResult = 2;
    }
    switch (matchResult) {
        case 0:
            return [new CliError(new CliErrorKind(/* UnknownOption */ 0, [name, undefined]), error.Source), suggestion];
        case 1:
            return [new CliError(new CliErrorKind(/* UnknownCommand */ 1, [name_1, undefined]), error.Source), suggestion_1];
        default:
            return undefined;
    }
}

/**
 * Makes the error report of a command line.
 */
export function Report_create(cli, arguments$, errors) {
    const arguments$_1 = ofSeq(arguments$);
    const words = cons(cli.Name, map(Report_quote, arguments$_1));
    const commandLine = join(" ", words);
    const path = Report_commandPath(cli, arguments$_1);
    return new ErrorReport(map((error) => {
        let location_1;
        const matchValue = error.Source;
        let matchResult, index_1;
        if (matchValue != null) {
            if (matchValue.tag === 0) {
                matchResult = 0;
                index_1 = matchValue.fields[0];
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
                const index = index_1 | 0;
                location_1 = (((index < 0) ? true : (index >= length(arguments$_1))) ? undefined : (new ErrorLocation(commandLine, sumBy((word) => ((word.length + 1) | 0), take((index + 1) | 0, words), {
                    GetZero: () => 0,
                    Add: (x, y) => ((x + y) | 0),
                }), max(1, item_1((index + 1) | 0, words).length))));
                break;
            }
            default:
                location_1 = undefined;
        }
        const matchValue_1 = Report_withoutSuggestion(error);
        let matchResult_1, location_2, plain, suggestion, location_3;
        if (location_1 != null) {
            if (matchValue_1 != null) {
                matchResult_1 = 0;
                location_2 = location_1;
                plain = matchValue_1[0];
                suggestion = matchValue_1[1];
            }
            else {
                matchResult_1 = 1;
                location_3 = location_1;
            }
        }
        else {
            matchResult_1 = 1;
            location_3 = location_1;
        }
        switch (matchResult_1) {
            case 0:
                return new ErrorReportEntry(CliErrorModule_message(plain), location_2, `did you mean '${suggestion || ""}'?`);
            default:
                return new ErrorReportEntry(CliErrorModule_message(error), location_3, undefined);
        }
    }, errors), Help_page(cli, HelpDetail.Short, path).Usage, join(" ", append(cons(cli.Name, path), singleton("--help"))));
}

/**
 * Writes an error report as text with a style.
 */
export function Report_renderWith(style, report) {
    return join("\n", append(collect_1((item) => toList(delay(() => append_1(singleton_1((style.Error("error:") + " ") + item.Message), delay(() => {
        const matchValue = item.Location;
        if (matchValue == null) {
            return empty_1();
        }
        else {
            const location = matchValue;
            return append_1(singleton_1("  " + location.CommandLine), delay(() => {
                const carets = ("  " + (Array(location.Column + 1).join(" "))) + style.Pointer(Array(location.Length + 1).join("^"));
                const matchValue_1 = item.Hint;
                return (matchValue_1 == null) ? singleton_1(carets) : singleton_1((carets + " ") + style.Hint((typeof matchValue_1 === "string") ? matchValue_1 : value_1(matchValue_1)));
            }));
        }
    })))), report.Entries), ofArray(["", (style.Heading("Usage:") + " ") + replace(report.Usage, "\n", "\n       "), `Run '${style.Label(report.HelpCommand) || ""}' for more information.`])));
}

/**
 * Writes an error report as plain text.
 */
export function Report_render(report) {
    return Report_renderWith(TextStyleModule_plain, report);
}

/**
 * Writes a warning line, with the <c>warning:</c> prefix.
 */
export function Report_warning(style, message) {
    return (style.Warning("warning:") + " ") + message;
}

