
import { Record } from "fable-library-js/Types.js";
import { CompletionCommand_args, CliResult$2, HelpDetail, Cli$2_$reflection } from "./Definition.js";
import { record_type, list_type, lambda_type, option_type, string_type } from "fable-library-js/Reflection.js";
import { ItemModule_options, Token, OptionMetadata_$reflection } from "./Advanced.js";
import { BuiltIn_completeCommand, BuiltIn_rootCommands, BuiltIn_commandName, BuiltIn_isHelp, BuiltIn_allowsVersion, BuiltIn_isHelpAmong, BuiltIn_options, BuiltInOption, BuiltIn_optionName } from "./BuiltIn.js";
import { Result_Bind, Result_MapError, Result_Map, FSharpResult$2 } from "fable-library-js/Result.js";
import { sortWith, ofSeq, head, tail, singleton, collect, contains, filter, mapIndexed, take, choose, map, empty, ofArray, cons, reverse, exists, isEmpty, append } from "fable-library-js/List.js";
import { ShapeModule_anyValue, ShapeModule_step } from "./Shape.js";
import { toArray, some, value as value_1 } from "fable-library-js/Option.js";
import { tokenize, isOption } from "./Tokenizer.js";
import { CliErrorKind, CliErrorModule_create } from "./Types.js";
import { join, substring, startsWith } from "fable-library-js/String.js";
import { comparePrimitives, stringHash, safeHash, equals, throwOptionHasNoValue } from "fable-library-js/Util.js";
import { map as map_1, empty as empty_1, singleton as singleton_1, collect as collect_1, append as append_1, delay, toList, exists as exists_1 } from "fable-library-js/Seq.js";
import { Args_map2, Parsing_exclusiveGroups, Parsing_alternativeNames } from "./Args.js";
import { isWhiteSpace } from "fable-library-js/Char.js";
import { closest } from "./Suggest.js";
import { Resolve_resolve, Resolve_tokens, Resolve_helpTopic } from "./Resolve.js";

class Context$2 extends Record {
    constructor(Cli, Environment, GlobalOptions) {
        super();
        this.Cli = Cli;
        this.Environment = Environment;
        this.GlobalOptions = GlobalOptions;
    }
}

function Context$2_$reflection(gen0, gen1) {
    return record_type("EasyBuild.Cli.Parse.Context`2", [gen0, gen1], Context$2, () => [["Cli", Cli$2_$reflection(gen0, gen1)], ["Environment", lambda_type(string_type, option_type(string_type))], ["GlobalOptions", list_type(OptionMetadata_$reflection())]]);
}

function helpDetail(text) {
    if (text === BuiltIn_optionName(BuiltInOption.Help)) {
        return HelpDetail.Long;
    }
    else {
        return HelpDetail.Short;
    }
}

function position(error) {
    const matchValue = error.Source;
    let matchResult, index;
    if (matchValue != null) {
        if (matchValue.tag === 0) {
            matchResult = 0;
            index = matchValue.fields[0];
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
            return index | 0;
        default:
            return 2147483647;
    }
}

function combine(errors, result) {
    let matchResult, value, errors_1, runErrors, errors_2;
    if (isEmpty(errors)) {
        const copyOfStruct = result;
        if (copyOfStruct.tag === 1) {
            matchResult = 1;
            errors_1 = errors;
            runErrors = copyOfStruct.fields[0];
        }
        else {
            matchResult = 0;
            value = copyOfStruct.fields[0];
        }
    }
    else {
        const copyOfStruct_1 = result;
        if (copyOfStruct_1.tag === 0) {
            matchResult = 2;
            errors_2 = errors;
        }
        else {
            matchResult = 1;
            errors_1 = errors;
            runErrors = copyOfStruct_1.fields[0];
        }
    }
    switch (matchResult) {
        case 0:
            return new FSharpResult$2(/* Ok */ 0, [value]);
        case 1:
            return new FSharpResult$2(/* Error */ 1, [append(errors_1, runErrors)]);
        default:
            return new FSharpResult$2(/* Error */ 1, [errors_2]);
    }
}

function scanOptions(options, stopAtFirstPositional, pick, rest) {
    const scan = (tokens_mut) => {
        scan:
        while (true) {
            const tokens = tokens_mut;
            const matchValue = ShapeModule_step(options, ShapeModule_anyValue, tokens);
            let matchResult, option, step, step_1;
            if (matchValue != null) {
                switch (matchValue.Shape.tag) {
                    case 0: {
                        matchResult = 0;
                        break;
                    }
                    case 2: {
                        matchResult = 1;
                        option = matchValue.Shape.fields[0];
                        step = matchValue;
                        break;
                    }
                    default:
                        if (stopAtFirstPositional) {
                            matchResult = 2;
                        }
                        else {
                            matchResult = 3;
                            step_1 = matchValue;
                        }
                }
            }
            else {
                matchResult = 0;
            }
            switch (matchResult) {
                case 0:
                    return undefined;
                case 1: {
                    const matchValue_1 = pick(step.Token.Text);
                    if (matchValue_1 == null) {
                        if (option.Rest != null) {
                            return undefined;
                        }
                        else {
                            tokens_mut = step.Rest;
                            continue scan;
                        }
                    }
                    else {
                        return some(value_1(matchValue_1));
                    }
                }
                case 2:
                    return undefined;
                default: {
                    tokens_mut = step_1.Rest;
                    continue scan;
                }
            }
            break;
        }
    };
    return scan(rest);
}

function withoutMisplaced(globalOptions, options, pending) {
    const isGlobal = (metadata) => exists((other) => (other.Long === metadata.Long), globalOptions);
    const loop = (kept_mut, errors_mut, blamed_mut, tokens_mut) => {
        loop:
        while (true) {
            const kept = kept_mut, errors = errors_mut, blamed = blamed_mut, tokens = tokens_mut;
            let opt;
            const matchValue = ShapeModule_step(options, (metadata_1, value) => {
                if (isGlobal(metadata_1)) {
                    return true;
                }
                else {
                    return !isOption(value.Text);
                }
            }, tokens);
            let matchResult, metadata_5, metadata_6, step_2, token_2, step_3;
            if (matchValue != null) {
                if (matchValue.Shape.tag === 2) {
                    if (matchValue.Shape.fields[0].Rest != null) {
                        if (isGlobal(matchValue.Shape.fields[0].Rest)) {
                            matchResult = 1;
                            metadata_5 = matchValue.Shape.fields[0].Rest;
                        }
                        else if (matchValue.Shape.fields[0].TakesNext != null) {
                            if ((matchValue.Token, !isGlobal(matchValue.Shape.fields[0].TakesNext))) {
                                matchResult = 2;
                                metadata_6 = matchValue.Shape.fields[0].TakesNext;
                                step_2 = matchValue;
                                token_2 = matchValue.Token;
                            }
                            else {
                                matchResult = 3;
                                step_3 = matchValue;
                            }
                        }
                        else {
                            matchResult = 3;
                            step_3 = matchValue;
                        }
                    }
                    else if (matchValue.Shape.fields[0].TakesNext != null) {
                        if ((matchValue.Token, !isGlobal(matchValue.Shape.fields[0].TakesNext))) {
                            matchResult = 2;
                            metadata_6 = matchValue.Shape.fields[0].TakesNext;
                            step_2 = matchValue;
                            token_2 = matchValue.Token;
                        }
                        else {
                            matchResult = 3;
                            step_3 = matchValue;
                        }
                    }
                    else {
                        matchResult = 3;
                        step_3 = matchValue;
                    }
                }
                else {
                    matchResult = 3;
                    step_3 = matchValue;
                }
            }
            else {
                matchResult = 0;
            }
            switch (matchResult) {
                case 0:
                    return [reverse(kept), reverse(errors), blamed];
                case 1:
                    return [append(reverse(kept), tokens), reverse(errors), blamed];
                case 2: {
                    const error = CliErrorModule_create(new CliErrorKind(/* MissingOptionValue */ 2, [startsWith(token_2.Text, "--", 4) ? token_2.Text : ("-" + substring(token_2.Text, (token_2.Text.length - 1) | 0)), (opt = metadata_6.Placeholder, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_1(opt)))]), token_2.Source);
                    kept_mut = ((startsWith(token_2.Text, "--", 4) ? true : (token_2.Text.length === 2)) ? kept : cons(new Token(substring(token_2.Text, 0, (token_2.Text.length - 1) | 0), token_2.Source, token_2.OptionSource), kept));
                    errors_mut = cons(error, errors);
                    blamed_mut = cons(metadata_6.Long, blamed);
                    tokens_mut = step_2.Rest;
                    continue loop;
                }
                default: {
                    kept_mut = append(ofArray(toArray(step_3.Value)), cons(step_3.Token, kept));
                    errors_mut = errors;
                    blamed_mut = blamed;
                    tokens_mut = step_3.Rest;
                    continue loop;
                }
            }
            break;
        }
    };
    return loop(empty(), empty(), empty(), pending);
}

function builtInOptions(cli, namesCommand) {
    return map(BuiltIn_optionName, BuiltIn_options(cli.Version != null, namesCommand));
}

export function deprecations(cli, resolution) {
    let patternInput, matchValue, stopAtFirstPositional, items, deprecatedOptions, tokenized;
    return append(choose((tupledArg) => {
        let message;
        const option_1 = tupledArg[1].Deprecated;
        if (option_1 != null) {
            return (message = ((typeof option_1 === "string") ? option_1 : value_1(option_1)), `'${join(" ", cons(cli.Name, take((tupledArg[0] + 1) | 0, resolution.Path))) || ""}' is deprecated: ${message || ""}`);
        }
        else {
            return undefined;
        }
    }, mapIndexed((index, command) => [index, command], resolution.Commands)), (patternInput = ((matchValue = resolution.Target, (matchValue.tag === 0) ? ((stopAtFirstPositional = exists_1((_arg) => _arg.StopAtFirstPositional, toArray(matchValue.fields[0])), [append(cli.Globals.Items, matchValue.fields[1].Items), stopAtFirstPositional, append(resolution.Pending, resolution.Rest)])) : [cli.Globals.Items, false, resolution.Pending])), (items = patternInput[0], (deprecatedOptions = filter((metadata) => (metadata.Deprecated != null), ItemModule_options(items)), isEmpty(deprecatedOptions) ? empty() : ((tokenized = tokenize((_arg_1) => undefined, (_arg_2) => undefined, patternInput[1], empty(), items, patternInput[2]), choose((metadata_1) => {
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

function leaf(context, path, namesCommand, stopAtFirstPositional, args, pending, rest, warnings) {
    const cli = context.Cli;
    const options = append(context.GlobalOptions, ItemModule_options(args.Items));
    const builtIn = (text) => {
        let opt;
        if (BuiltIn_isHelpAmong(options, text)) {
            return new CliResult$2(/* ShowHelp */ 1, [path, helpDetail(text)]);
        }
        else if (BuiltIn_allowsVersion(cli.Version != null, namesCommand) && (text === BuiltIn_optionName(BuiltInOption.Version))) {
            return new CliResult$2(/* ShowVersion */ 2, [(opt = cli.Version, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_1(opt)))]);
        }
        else {
            return undefined;
        }
    };
    let matchValue;
    const option_1 = scanOptions(options, stopAtFirstPositional, builtIn, pending);
    matchValue = ((option_1 != null) ? option_1 : scanOptions(options, stopAtFirstPositional, builtIn, rest));
    if (matchValue == null) {
        const patternInput = withoutMisplaced(context.GlobalOptions, options, pending);
        const tokenized = tokenize(context.Environment, cli.Configuration, stopAtFirstPositional, builtInOptions(cli, namesCommand), append(cli.Globals.Items, args.Items), append(patternInput[0], rest));
        const errors = append(patternInput[1], tokenized.Errors);
        const blamed = append(patternInput[2], tokenized.Blamed);
        return Result_Map((tupledArg) => (new CliResult$2(/* Parsed */ 0, [tupledArg[0], tupledArg[1], warnings])), combine(errors, Result_MapError((list_3) => filter((error) => {
            if (!exists_1((source) => contains(source, tokenized.Uncertain, {
                Equals: equals,
                GetHashCode: (x) => (safeHash(x) | 0),
            }), toArray(error.Source))) {
                const matchValue_1 = error.Kind;
                switch (matchValue_1.tag) {
                    case 4:
                        return !contains(matchValue_1.fields[0], blamed, {
                            Equals: (x_1, y_1) => (x_1 === y_1),
                            GetHashCode: (x_1) => (stringHash(x_1) | 0),
                        });
                    case 10:
                        return !exists((alternatives) => {
                            if (equals(Parsing_alternativeNames(alternatives), matchValue_1.fields[0])) {
                                return exists((metadata) => contains(metadata.Long, blamed, {
                                    Equals: (x_2, y_2) => (x_2 === y_2),
                                    GetHashCode: (x_2) => (stringHash(x_2) | 0),
                                }), collect(ItemModule_options, alternatives));
                            }
                            else {
                                return false;
                            }
                        }, Parsing_exclusiveGroups(append(cli.Globals.Items, args.Items)));
                    case 12:
                        return isEmpty(errors);
                    default:
                        return true;
                }
            }
            else {
                return false;
            }
        }, list_3), Args_map2((globals, command) => [globals, command], cli.Globals, args).Run(tokenized.Values))));
    }
    else {
        return new FSharpResult$2(/* Ok */ 0, [matchValue]);
    }
}

function afterPending(context, namesCommand, pending, run) {
    const cli = context.Cli;
    const matchValue = tokenize(context.Environment, cli.Configuration, false, builtInOptions(cli, namesCommand), cli.Globals.Items, pending).Errors;
    if (isEmpty(matchValue)) {
        return run();
    }
    else {
        return new FSharpResult$2(/* Error */ 1, [matchValue]);
    }
}

function completionCommand(cli, rest) {
    const matchValue = scanOptions(ItemModule_options(CompletionCommand_args.Items), false, (text) => {
        if (BuiltIn_isHelp(text)) {
            return helpDetail(text);
        }
        else {
            return undefined;
        }
    }, rest);
    if (matchValue == null) {
        const tokenized = tokenize((_arg) => undefined, (_arg_1) => undefined, false, singleton(BuiltIn_optionName(BuiltInOption.Help)), CompletionCommand_args.Items, rest);
        return Result_Bind((tupledArg) => {
            const shell = tupledArg[0];
            const commandName = tupledArg[1];
            if (commandName == null) {
                if (exists_1(isWhiteSpace, cli.Name.split(""))) {
                    return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* MissingRequiredOption */ 4, ["--as", "<NAME>", undefined, undefined]), undefined))]);
                }
                else {
                    return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, cli.Name])]);
                }
            }
            else {
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, (typeof commandName === "string") ? commandName : value_1(commandName)])]);
            }
        }, combine(tokenized.Errors, CompletionCommand_args.Run(tokenized.Values)));
    }
    else {
        return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton("completion"), matchValue])]);
    }
}

function unknownCommand(cli, path, commands, token) {
    return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* UnknownCommand */ 1, [token.Text, closest(toList(delay(() => append_1(collect_1((command) => (!command.Hidden ? singleton_1(command.Name) : empty_1()), commands), delay(() => (isEmpty(path) ? map_1(BuiltIn_commandName, BuiltIn_rootCommands(cli.HelpCommand)) : empty_1()))))), token.Text)]), token.Source))]);
}

function helpCommand(cli, rest) {
    const matchValue = Resolve_helpTopic(empty(), cli.Root, filter((token) => !BuiltIn_isHelp(token.Text), rest));
    let matchResult, path, token_8, token_9, token_10, commands, path_1, token_11, token_12;
    if (!isEmpty(matchValue[2])) {
        if (isEmpty(tail(matchValue[2]))) {
            if (isEmpty(matchValue[0])) {
                switch (head(matchValue[2]).Text) {
                    case "help": {
                        matchResult = 1;
                        token_8 = head(matchValue[2]);
                        break;
                    }
                    case "completion": {
                        matchResult = 2;
                        token_9 = head(matchValue[2]);
                        break;
                    }
                    default:
                        if (isOption(head(matchValue[2]).Text)) {
                            matchResult = 3;
                            token_10 = head(matchValue[2]);
                        }
                        else if (matchValue[1].tag === 0) {
                            matchResult = 5;
                            token_12 = head(matchValue[2]);
                        }
                        else {
                            matchResult = 4;
                            commands = matchValue[1].fields[0];
                            path_1 = matchValue[0];
                            token_11 = head(matchValue[2]);
                        }
                }
            }
            else if (isOption(head(matchValue[2]).Text)) {
                matchResult = 3;
                token_10 = head(matchValue[2]);
            }
            else if (matchValue[1].tag === 0) {
                matchResult = 5;
                token_12 = head(matchValue[2]);
            }
            else {
                matchResult = 4;
                commands = matchValue[1].fields[0];
                path_1 = matchValue[0];
                token_11 = head(matchValue[2]);
            }
        }
        else if (isEmpty(matchValue[0])) {
            if (head(matchValue[2]).Text === "completion") {
                matchResult = 2;
                token_9 = head(matchValue[2]);
            }
            else if (isOption(head(matchValue[2]).Text)) {
                matchResult = 3;
                token_10 = head(matchValue[2]);
            }
            else if (matchValue[1].tag === 0) {
                matchResult = 5;
                token_12 = head(matchValue[2]);
            }
            else {
                matchResult = 4;
                commands = matchValue[1].fields[0];
                path_1 = matchValue[0];
                token_11 = head(matchValue[2]);
            }
        }
        else if (isOption(head(matchValue[2]).Text)) {
            matchResult = 3;
            token_10 = head(matchValue[2]);
        }
        else if (matchValue[1].tag === 0) {
            matchResult = 5;
            token_12 = head(matchValue[2]);
        }
        else {
            matchResult = 4;
            commands = matchValue[1].fields[0];
            path_1 = matchValue[0];
            token_11 = head(matchValue[2]);
        }
    }
    else {
        matchResult = 0;
        path = matchValue[0];
    }
    switch (matchResult) {
        case 0:
            return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path, HelpDetail.Long])]);
        case 1:
            return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [empty(), HelpDetail.Long])]);
        case 2:
            return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton("completion"), HelpDetail.Long])]);
        case 3:
            return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* UnknownOption */ 0, [token_10.Text, undefined]), token_10.Source))]);
        case 4:
            return unknownCommand(cli, path_1, commands, token_11);
        default:
            return new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(new CliErrorKind(/* UnexpectedArgument */ 7, [token_12.Text]), token_12.Source))]);
    }
}

export function commandLine(environment, arguments$, cli) {
    let resolution, path, pending, afterPending_1, matchValue, opt;
    const globalOptions = ItemModule_options(cli.Globals.Items);
    const context = new Context$2(cli, environment, globalOptions);
    const tokens = Resolve_tokens(ofSeq(arguments$));
    return Result_MapError((list_1) => sortWith((first_2, second) => (comparePrimitives(position(first_2), position(second)) | 0), list_1), !isEmpty(tokens) ? ((head(tokens).Text === BuiltIn_completeCommand) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* Complete */ 4, [map((_arg) => _arg.Text, tail(tokens))])])) : ((resolution = Resolve_resolve(globalOptions, cli.Version != null, cli.HelpCommand, true, cli.Root, tokens), (path = resolution.Path, (pending = resolution.Pending, (afterPending_1 = ((run) => afterPending(context, resolution.NamesCommand, pending, run)), (matchValue = resolution.Target, (matchValue.tag === 2) ? afterPending_1(() => completionCommand(cli, resolution.Rest)) : ((matchValue.tag === 3) ? afterPending_1(() => helpCommand(cli, resolution.Rest)) : ((matchValue.tag === 1) ? ((matchValue.fields[1].tag === 1) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path, helpDetail(matchValue.fields[1].fields[0].Text)])])) : ((matchValue.fields[1].tag === 2) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(CliErrorKind.MissingCommand, matchValue.fields[1].fields[0].Source))])) : ((matchValue.fields[1].tag === 3) ? unknownCommand(cli, path, matchValue.fields[0], matchValue.fields[1].fields[0]) : afterPending_1(() => (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path, HelpDetail.Short])])))))) : ((matchValue.tag === 0) ? leaf(context, path, resolution.NamesCommand, exists_1((_arg_1) => _arg_1.StopAtFirstPositional, toArray(matchValue.fields[0])), matchValue.fields[1], pending, resolution.Rest, deprecations(cli, resolution)) : (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowVersion */ 2, [(opt = cli.Version, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_1(opt)))])])))))))))))) : ((resolution = Resolve_resolve(globalOptions, cli.Version != null, cli.HelpCommand, true, cli.Root, tokens), (path = resolution.Path, (pending = resolution.Pending, (afterPending_1 = ((run) => afterPending(context, resolution.NamesCommand, pending, run)), (matchValue = resolution.Target, (matchValue.tag === 2) ? afterPending_1(() => completionCommand(cli, resolution.Rest)) : ((matchValue.tag === 3) ? afterPending_1(() => helpCommand(cli, resolution.Rest)) : ((matchValue.tag === 1) ? ((matchValue.fields[1].tag === 1) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path, helpDetail(matchValue.fields[1].fields[0].Text)])])) : ((matchValue.fields[1].tag === 2) ? (new FSharpResult$2(/* Error */ 1, [singleton(CliErrorModule_create(CliErrorKind.MissingCommand, matchValue.fields[1].fields[0].Source))])) : ((matchValue.fields[1].tag === 3) ? unknownCommand(cli, path, matchValue.fields[0], matchValue.fields[1].fields[0]) : afterPending_1(() => (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path, HelpDetail.Short])])))))) : ((matchValue.tag === 0) ? leaf(context, path, resolution.NamesCommand, exists_1((_arg_1) => _arg_1.StopAtFirstPositional, toArray(matchValue.fields[0])), matchValue.fields[1], pending, resolution.Rest, deprecations(cli, resolution)) : (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowVersion */ 2, [(opt = cli.Version, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_1(opt)))])]))))))))))));
}

