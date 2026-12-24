
import { Parsing_exclusiveGroups, Parsing_alternativeNames, Args_map2, Args_succeed } from "./Args.js";
import { fold, collect as collect_1, contains, tryFind, choose, ofArray, cons, reverse, exists as exists_1, filter, tail, head, sortWith, singleton as singleton_1, map, isEmpty, append, ofSeq, empty } from "fable-library-js/List.js";
import { Node$1 } from "./Command.js";
import { CliProblemModule_message, CliProblemKind, CliProblem, CompletionCommand_args, CliResult$2, HelpDetail, Cli$2 } from "./Definition.js";
import { BuiltIn_tryRootCommand, BuiltIn_shortHelp, BuiltIn_allowsVersion, BuiltIn_isHelpAmong, BuiltIn_isHelp, BuiltIn_completeCommand, BuiltIn_rootCommands, BuiltIn_commandName, BuiltIn_options, BuiltInOption, BuiltIn_optionName } from "./BuiltIn.js";
import { ItemModule_rest, ItemModule_key, ItemModule_arguments, ItemModule_flatten, OptionMetadataModule_negation, OptionMetadataModule_names, OptionMetadataModule_hasShort, OptionMetadataModule_hasName, Token, ItemModule_options } from "./Advanced.js";
import { Resolve_helpTopic, Resolve_resolve, Resolve_tokens } from "./Resolve.js";
import { Result_Map, Result_Bind, Result_MapError, FSharpResult$2 } from "fable-library-js/Result.js";
import { ShapeModule_anyValue, ShapeModule_step } from "./Shape.js";
import { toArray, some, value as value_3 } from "fable-library-js/Option.js";
import { CliErrorKind, CliErrorModule_create } from "./Types.js";
import { closest } from "./Suggest.js";
import { exists, map as map_1, empty as empty_1, singleton, collect, append as append_1, delay, toList } from "fable-library-js/Seq.js";
import { disposeSafe, getEnumerator, structuralHash, stringHash, safeHash, equals, throwOptionHasNoValue, comparePrimitives } from "fable-library-js/Util.js";
import { isOption, tokenize } from "./Tokenizer.js";
import { isWhiteSpace } from "fable-library-js/Char.js";
import { trimEnd, isNullOrWhiteSpace, join, getCharAtIndex, substring, startsWith } from "fable-library-js/String.js";
import { List_distinct, List_except, List_countBy } from "fable-library-js/Seq2.js";
import { task } from "fable-library-js/TaskBuilder.js";
import { startAsPromise, cancel, createCancellationToken, isCancellationRequested } from "fable-library-js/Async.js";
import { Report_warning, Report_deprecations, Report_create, Report_renderWith } from "./Report.js";
import { Help_page, Help_renderWith } from "./Help.js";
import { Completion_answer, CompletionInstall_steps, CompletionInstall_tryIt, CompletionInstall_invocation, Completion_script } from "./Completion/Completion.js";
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

/**
 * Parses a command line.
 * 
 * <c>environment</c> reads an environment variable. The function has no side effects.
 * An <c>Error</c> contains all the usage errors, in the order of the command line.
 */
export function parse(environment, arguments$, cli) {
    let resolution, path_4, pending_4, afterPending_1, matchValue_10, namesCommand_1, stopAtFirstPositional_1, args, pending_1, rest_1, options_3, builtIn, matchValue_5, option_7, patternInput, isGlobal, loop, tokenized, errors_5, blamed, options_1, both, opt_2;
    const globalOptions = ItemModule_options(cli.Globals.Items);
    const tokens = Resolve_tokens(ofSeq(arguments$));
    const combine = (errors, result) => {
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
    };
    const scanOptions = (options, stopAtFirstPositional, pick, rest) => {
        const scan = (tokens_1_mut) => {
            scan:
            while (true) {
                const tokens_1 = tokens_1_mut;
                const matchValue_1 = ShapeModule_step(options, ShapeModule_anyValue, tokens_1);
                let matchResult_1, option, step, step_1;
                if (matchValue_1 != null) {
                    switch (matchValue_1.Shape.tag) {
                        case 0: {
                            matchResult_1 = 0;
                            break;
                        }
                        case 2: {
                            matchResult_1 = 1;
                            option = matchValue_1.Shape.fields[0];
                            step = matchValue_1;
                            break;
                        }
                        default:
                            if (stopAtFirstPositional) {
                                matchResult_1 = 2;
                            }
                            else {
                                matchResult_1 = 3;
                                step_1 = matchValue_1;
                            }
                    }
                }
                else {
                    matchResult_1 = 0;
                }
                switch (matchResult_1) {
                    case 0:
                        return undefined;
                    case 1: {
                        const matchValue_2 = pick(step.Token.Text);
                        if (matchValue_2 == null) {
                            if (option.Rest != null) {
                                return undefined;
                            }
                            else {
                                tokens_1_mut = step.Rest;
                                continue scan;
                            }
                        }
                        else {
                            return some(value_3(matchValue_2));
                        }
                    }
                    case 2:
                        return undefined;
                    default: {
                        tokens_1_mut = step_1.Rest;
                        continue scan;
                    }
                }
                break;
            }
        };
        return scan(rest);
    };
    const builtInOptions = (namesCommand) => map(BuiltIn_optionName, BuiltIn_options(cli.Version != null, namesCommand));
    const unknownCommand = (path_1, commands, token_3) => (new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* UnknownCommand */ 1, [token_3.Text, closest(toList(delay(() => append_1(collect((command_2) => (!command_2.Hidden ? singleton(command_2.Name) : empty_1()), commands), delay(() => (isEmpty(path_1) ? map_1(BuiltIn_commandName, BuiltIn_rootCommands(cli.HelpCommand)) : empty_1()))))), token_3.Text)]), token_3.Source))]));
    return Result_MapError((list_11) => sortWith((first_2, second) => (comparePrimitives(position(first_2), position(second)) | 0), list_11), !isEmpty(tokens) ? ((head(tokens).Text === BuiltIn_completeCommand) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* Complete */ 4, [map((_arg_4) => _arg_4.Text, tail(tokens))])])) : ((resolution = Resolve_resolve(globalOptions, cli.Version != null, cli.HelpCommand, true, cli.Root, tokens), (path_4 = resolution.Path, (pending_4 = resolution.Pending, (afterPending_1 = ((run_1) => {
        const matchValue_7 = tokenize(environment, cli.Configuration, false, builtInOptions(resolution.NamesCommand), cli.Globals.Items, pending_4).Errors;
        if (isEmpty(matchValue_7)) {
            return run_1();
        }
        else {
            return new FSharpResult$2(/* Error */ 1, [matchValue_7]);
        }
    }), (matchValue_10 = resolution.Target, (matchValue_10.tag === 2) ? afterPending_1(() => {
        const rest_2 = resolution.Rest;
        const matchValue_8 = scanOptions(ItemModule_options(CompletionCommand_args.Items), false, (text_1) => {
            if (BuiltIn_isHelp(text_1)) {
                return helpDetail(text_1);
            }
            else {
                return undefined;
            }
        }, rest_2);
        if (matchValue_8 == null) {
            const tokenized_2 = tokenize((_arg_2) => undefined, (_arg_3) => undefined, false, singleton_1(BuiltIn_optionName(BuiltInOption.Help)), CompletionCommand_args.Items, rest_2);
            return Result_Bind((tupledArg_1) => {
                const shell = tupledArg_1[0];
                const commandName = tupledArg_1[1];
                if (commandName == null) {
                    if (exists(isWhiteSpace, cli.Name.split(""))) {
                        return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* MissingRequiredOption */ 4, ["--as", "<NAME>", undefined, undefined]), undefined))]);
                    }
                    else {
                        return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, cli.Name])]);
                    }
                }
                else {
                    return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, (typeof commandName === "string") ? commandName : value_3(commandName)])]);
                }
            }, combine(tokenized_2.Errors, CompletionCommand_args.Run(tokenized_2.Values)));
        }
        else {
            return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton_1("completion"), matchValue_8])]);
        }
    }) : ((matchValue_10.tag === 3) ? afterPending_1(() => {
        const matchValue_9 = Resolve_helpTopic(empty(), cli.Root, filter((token_4) => !BuiltIn_isHelp(token_4.Text), resolution.Rest));
        let matchResult_2, path_2, token_12, token_13, token_14, commands_1, path_3, token_15, token_16;
        if (!isEmpty(matchValue_9[2])) {
            if (isEmpty(tail(matchValue_9[2]))) {
                if (isEmpty(matchValue_9[0])) {
                    switch (head(matchValue_9[2]).Text) {
                        case "help": {
                            matchResult_2 = 1;
                            token_12 = head(matchValue_9[2]);
                            break;
                        }
                        case "completion": {
                            matchResult_2 = 2;
                            token_13 = head(matchValue_9[2]);
                            break;
                        }
                        default:
                            if (isOption(head(matchValue_9[2]).Text)) {
                                matchResult_2 = 3;
                                token_14 = head(matchValue_9[2]);
                            }
                            else if (matchValue_9[1].tag === 0) {
                                matchResult_2 = 5;
                                token_16 = head(matchValue_9[2]);
                            }
                            else {
                                matchResult_2 = 4;
                                commands_1 = matchValue_9[1].fields[0];
                                path_3 = matchValue_9[0];
                                token_15 = head(matchValue_9[2]);
                            }
                    }
                }
                else if (isOption(head(matchValue_9[2]).Text)) {
                    matchResult_2 = 3;
                    token_14 = head(matchValue_9[2]);
                }
                else if (matchValue_9[1].tag === 0) {
                    matchResult_2 = 5;
                    token_16 = head(matchValue_9[2]);
                }
                else {
                    matchResult_2 = 4;
                    commands_1 = matchValue_9[1].fields[0];
                    path_3 = matchValue_9[0];
                    token_15 = head(matchValue_9[2]);
                }
            }
            else if (isEmpty(matchValue_9[0])) {
                if (head(matchValue_9[2]).Text === "completion") {
                    matchResult_2 = 2;
                    token_13 = head(matchValue_9[2]);
                }
                else if (isOption(head(matchValue_9[2]).Text)) {
                    matchResult_2 = 3;
                    token_14 = head(matchValue_9[2]);
                }
                else if (matchValue_9[1].tag === 0) {
                    matchResult_2 = 5;
                    token_16 = head(matchValue_9[2]);
                }
                else {
                    matchResult_2 = 4;
                    commands_1 = matchValue_9[1].fields[0];
                    path_3 = matchValue_9[0];
                    token_15 = head(matchValue_9[2]);
                }
            }
            else if (isOption(head(matchValue_9[2]).Text)) {
                matchResult_2 = 3;
                token_14 = head(matchValue_9[2]);
            }
            else if (matchValue_9[1].tag === 0) {
                matchResult_2 = 5;
                token_16 = head(matchValue_9[2]);
            }
            else {
                matchResult_2 = 4;
                commands_1 = matchValue_9[1].fields[0];
                path_3 = matchValue_9[0];
                token_15 = head(matchValue_9[2]);
            }
        }
        else {
            matchResult_2 = 0;
            path_2 = matchValue_9[0];
        }
        switch (matchResult_2) {
            case 0:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_2, HelpDetail.Long])]);
            case 1:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [empty(), HelpDetail.Long])]);
            case 2:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton_1("completion"), HelpDetail.Long])]);
            case 3:
                return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* UnknownOption */ 0, [token_14.Text, undefined]), token_14.Source))]);
            case 4:
                return unknownCommand(path_3, commands_1, token_15);
            default:
                return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* UnexpectedArgument */ 7, [token_16.Text]), token_16.Source))]);
        }
    }) : ((matchValue_10.tag === 1) ? ((matchValue_10.fields[1].tag === 1) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_4, helpDetail(matchValue_10.fields[1].fields[0].Text)])])) : ((matchValue_10.fields[1].tag === 2) ? (new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(CliErrorKind.MissingCommand, matchValue_10.fields[1].fields[0].Source))])) : ((matchValue_10.fields[1].tag === 3) ? unknownCommand(path_4, matchValue_10.fields[0], matchValue_10.fields[1].fields[0]) : afterPending_1(() => (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_4, HelpDetail.Short])])))))) : ((matchValue_10.tag === 0) ? ((namesCommand_1 = resolution.NamesCommand, (stopAtFirstPositional_1 = exists((_arg_5) => _arg_5.StopAtFirstPositional, toArray(matchValue_10.fields[0])), (args = matchValue_10.fields[1], (pending_1 = pending_4, (rest_1 = resolution.Rest, (options_3 = append(globalOptions, ItemModule_options(args.Items)), (builtIn = ((text) => {
        let opt_1;
        if (BuiltIn_isHelpAmong(options_3, text)) {
            return new CliResult$2(/* ShowHelp */ 1, [path_4, helpDetail(text)]);
        }
        else if (BuiltIn_allowsVersion(cli.Version != null, namesCommand_1) && (text === BuiltIn_optionName(BuiltInOption.Version))) {
            return new CliResult$2(/* ShowVersion */ 2, [(opt_1 = cli.Version, (opt_1 == null) ? throwOptionHasNoValue() : ((typeof opt_1 === "string") ? opt_1 : value_3(opt_1)))]);
        }
        else {
            return undefined;
        }
    }), (matchValue_5 = ((option_7 = scanOptions(options_3, stopAtFirstPositional_1, builtIn, pending_1), (option_7 != null) ? option_7 : scanOptions(options_3, stopAtFirstPositional_1, builtIn, rest_1))), (matchValue_5 == null) ? ((patternInput = ((isGlobal = ((metadata_2) => exists_1((other) => (other.Long === metadata_2.Long), globalOptions)), (loop = ((kept_mut, errors_4_mut, tokens_2_mut) => {
        loop:
        while (true) {
            const kept = kept_mut, errors_4 = errors_4_mut, tokens_2 = tokens_2_mut;
            let opt;
            const matchValue_4 = ShapeModule_step(options_3, (metadata_3, value_1) => {
                if (isGlobal(metadata_3)) {
                    return true;
                }
                else {
                    return !isOption(value_1.Text);
                }
            }, tokens_2);
            let matchResult_3, metadata_7, metadata_8, step_4, token_2, step_5;
            if (matchValue_4 != null) {
                if (matchValue_4.Shape.tag === 2) {
                    if (matchValue_4.Shape.fields[0].Rest != null) {
                        if (isGlobal(matchValue_4.Shape.fields[0].Rest)) {
                            matchResult_3 = 1;
                            metadata_7 = matchValue_4.Shape.fields[0].Rest;
                        }
                        else if (matchValue_4.Shape.fields[0].TakesNext != null) {
                            if ((matchValue_4.Token, !isGlobal(matchValue_4.Shape.fields[0].TakesNext))) {
                                matchResult_3 = 2;
                                metadata_8 = matchValue_4.Shape.fields[0].TakesNext;
                                step_4 = matchValue_4;
                                token_2 = matchValue_4.Token;
                            }
                            else {
                                matchResult_3 = 3;
                                step_5 = matchValue_4;
                            }
                        }
                        else {
                            matchResult_3 = 3;
                            step_5 = matchValue_4;
                        }
                    }
                    else if (matchValue_4.Shape.fields[0].TakesNext != null) {
                        if ((matchValue_4.Token, !isGlobal(matchValue_4.Shape.fields[0].TakesNext))) {
                            matchResult_3 = 2;
                            metadata_8 = matchValue_4.Shape.fields[0].TakesNext;
                            step_4 = matchValue_4;
                            token_2 = matchValue_4.Token;
                        }
                        else {
                            matchResult_3 = 3;
                            step_5 = matchValue_4;
                        }
                    }
                    else {
                        matchResult_3 = 3;
                        step_5 = matchValue_4;
                    }
                }
                else {
                    matchResult_3 = 3;
                    step_5 = matchValue_4;
                }
            }
            else {
                matchResult_3 = 0;
            }
            switch (matchResult_3) {
                case 0:
                    return [reverse(kept), reverse(errors_4)];
                case 1:
                    return [append(reverse(kept), tokens_2), reverse(errors_4)];
                case 2: {
                    const error_1 = CliErrorModule_create(new CliErrorKind(/* MissingOptionValue */ 2, [startsWith(token_2.Text, "--", 4) ? token_2.Text : ("-" + substring(token_2.Text, (token_2.Text.length - 1) | 0)), (opt = metadata_8.Placeholder, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_3(opt)))]), token_2.Source);
                    kept_mut = ((startsWith(token_2.Text, "--", 4) ? true : (token_2.Text.length === 2)) ? kept : cons(new Token(substring(token_2.Text, 0, (token_2.Text.length - 1) | 0), token_2.Source, token_2.OptionSource), kept));
                    errors_4_mut = cons(error_1, errors_4);
                    tokens_2_mut = step_4.Rest;
                    continue loop;
                }
                default: {
                    kept_mut = append(ofArray(toArray(step_5.Value)), cons(step_5.Token, kept));
                    errors_4_mut = errors_4;
                    tokens_2_mut = step_5.Rest;
                    continue loop;
                }
            }
            break;
        }
    }), loop(empty(), empty(), pending_1)))), (tokenized = tokenize(environment, cli.Configuration, stopAtFirstPositional_1, builtInOptions(namesCommand_1), append(cli.Globals.Items, args.Items), append(patternInput[0], rest_1)), (errors_5 = append(patternInput[1], tokenized.Errors), (blamed = ((options_1 = options_3, choose((error) => {
        const matchValue_3 = error.Kind;
        let matchResult_4, name, name_1;
        switch (matchValue_3.tag) {
            case 2: {
                matchResult_4 = 0;
                name = matchValue_3.fields[0];
                break;
            }
            case 8: {
                matchResult_4 = 1;
                name_1 = matchValue_3.fields[0];
                break;
            }
            case 0: {
                if (matchValue_3.fields[1] != null) {
                    matchResult_4 = 1;
                    name_1 = ((typeof matchValue_3.fields[1] === "string") ? matchValue_3.fields[1] : value_3(matchValue_3.fields[1]));
                }
                else {
                    matchResult_4 = 2;
                }
                break;
            }
            default:
                matchResult_4 = 2;
        }
        switch (matchResult_4) {
            case 0: {
                const option_2 = tryFind((metadata) => {
                    if (OptionMetadataModule_hasName(name, metadata)) {
                        return true;
                    }
                    else if (name.length === 2) {
                        return OptionMetadataModule_hasShort(name[1] ?? getCharAtIndex(name, 1), metadata);
                    }
                    else {
                        return false;
                    }
                }, options_1);
                if (option_2 != null) {
                    return option_2.Long;
                }
                else {
                    return undefined;
                }
            }
            case 1: {
                const option_4 = tryFind((metadata_1) => OptionMetadataModule_hasName(name_1, metadata_1), options_1);
                if (option_4 != null) {
                    return option_4.Long;
                }
                else {
                    return undefined;
                }
            }
            default:
                return undefined;
        }
    }, errors_5))), (both = Args_map2((globals, command) => [globals, command], cli.Globals, args), Result_Map((tupledArg) => (new CliResult$2(/* Parsed */ 0, [tupledArg[0], tupledArg[1]])), combine(errors_5, Result_MapError((list_8) => filter((error_2) => {
        if (!exists((source_1) => contains(source_1, tokenized.Uncertain, {
            Equals: equals,
            GetHashCode: (x) => (safeHash(x) | 0),
        }), toArray(error_2.Source))) {
            const matchValue_6 = error_2.Kind;
            switch (matchValue_6.tag) {
                case 4:
                    return !contains(matchValue_6.fields[0], blamed, {
                        Equals: (x_1, y_1) => (x_1 === y_1),
                        GetHashCode: (x_1) => (stringHash(x_1) | 0),
                    });
                case 10:
                    return !exists_1((alternatives) => {
                        if (equals(Parsing_alternativeNames(alternatives), matchValue_6.fields[0])) {
                            return exists_1((metadata_9) => contains(metadata_9.Long, blamed, {
                                Equals: (x_2, y_2) => (x_2 === y_2),
                                GetHashCode: (x_2) => (stringHash(x_2) | 0),
                            }), collect_1(ItemModule_options, alternatives));
                        }
                        else {
                            return false;
                        }
                    }, Parsing_exclusiveGroups(append(cli.Globals.Items, args.Items)));
                case 12:
                    return isEmpty(errors_5);
                default:
                    return true;
            }
        }
        else {
            return false;
        }
    }, list_8), both.Run(tokenized.Values)))))))))) : (new FSharpResult$2(/* Ok */ 0, [matchValue_5]))))))))))) : (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowVersion */ 2, [(opt_2 = cli.Version, (opt_2 == null) ? throwOptionHasNoValue() : ((typeof opt_2 === "string") ? opt_2 : value_3(opt_2)))])])))))))))))) : ((resolution = Resolve_resolve(globalOptions, cli.Version != null, cli.HelpCommand, true, cli.Root, tokens), (path_4 = resolution.Path, (pending_4 = resolution.Pending, (afterPending_1 = ((run_1) => {
        const matchValue_7 = tokenize(environment, cli.Configuration, false, builtInOptions(resolution.NamesCommand), cli.Globals.Items, pending_4).Errors;
        if (isEmpty(matchValue_7)) {
            return run_1();
        }
        else {
            return new FSharpResult$2(/* Error */ 1, [matchValue_7]);
        }
    }), (matchValue_10 = resolution.Target, (matchValue_10.tag === 2) ? afterPending_1(() => {
        const rest_2 = resolution.Rest;
        const matchValue_8 = scanOptions(ItemModule_options(CompletionCommand_args.Items), false, (text_1) => {
            if (BuiltIn_isHelp(text_1)) {
                return helpDetail(text_1);
            }
            else {
                return undefined;
            }
        }, rest_2);
        if (matchValue_8 == null) {
            const tokenized_2 = tokenize((_arg_2) => undefined, (_arg_3) => undefined, false, singleton_1(BuiltIn_optionName(BuiltInOption.Help)), CompletionCommand_args.Items, rest_2);
            return Result_Bind((tupledArg_1) => {
                const shell = tupledArg_1[0];
                const commandName = tupledArg_1[1];
                if (commandName == null) {
                    if (exists(isWhiteSpace, cli.Name.split(""))) {
                        return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* MissingRequiredOption */ 4, ["--as", "<NAME>", undefined, undefined]), undefined))]);
                    }
                    else {
                        return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, cli.Name])]);
                    }
                }
                else {
                    return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowCompletionScript */ 3, [shell, (typeof commandName === "string") ? commandName : value_3(commandName)])]);
                }
            }, combine(tokenized_2.Errors, CompletionCommand_args.Run(tokenized_2.Values)));
        }
        else {
            return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton_1("completion"), matchValue_8])]);
        }
    }) : ((matchValue_10.tag === 3) ? afterPending_1(() => {
        const matchValue_9 = Resolve_helpTopic(empty(), cli.Root, filter((token_4) => !BuiltIn_isHelp(token_4.Text), resolution.Rest));
        let matchResult_5, path_2, token_12, token_13, token_14, commands_1, path_3, token_15, token_16;
        if (!isEmpty(matchValue_9[2])) {
            if (isEmpty(tail(matchValue_9[2]))) {
                if (isEmpty(matchValue_9[0])) {
                    switch (head(matchValue_9[2]).Text) {
                        case "help": {
                            matchResult_5 = 1;
                            token_12 = head(matchValue_9[2]);
                            break;
                        }
                        case "completion": {
                            matchResult_5 = 2;
                            token_13 = head(matchValue_9[2]);
                            break;
                        }
                        default:
                            if (isOption(head(matchValue_9[2]).Text)) {
                                matchResult_5 = 3;
                                token_14 = head(matchValue_9[2]);
                            }
                            else if (matchValue_9[1].tag === 0) {
                                matchResult_5 = 5;
                                token_16 = head(matchValue_9[2]);
                            }
                            else {
                                matchResult_5 = 4;
                                commands_1 = matchValue_9[1].fields[0];
                                path_3 = matchValue_9[0];
                                token_15 = head(matchValue_9[2]);
                            }
                    }
                }
                else if (isOption(head(matchValue_9[2]).Text)) {
                    matchResult_5 = 3;
                    token_14 = head(matchValue_9[2]);
                }
                else if (matchValue_9[1].tag === 0) {
                    matchResult_5 = 5;
                    token_16 = head(matchValue_9[2]);
                }
                else {
                    matchResult_5 = 4;
                    commands_1 = matchValue_9[1].fields[0];
                    path_3 = matchValue_9[0];
                    token_15 = head(matchValue_9[2]);
                }
            }
            else if (isEmpty(matchValue_9[0])) {
                if (head(matchValue_9[2]).Text === "completion") {
                    matchResult_5 = 2;
                    token_13 = head(matchValue_9[2]);
                }
                else if (isOption(head(matchValue_9[2]).Text)) {
                    matchResult_5 = 3;
                    token_14 = head(matchValue_9[2]);
                }
                else if (matchValue_9[1].tag === 0) {
                    matchResult_5 = 5;
                    token_16 = head(matchValue_9[2]);
                }
                else {
                    matchResult_5 = 4;
                    commands_1 = matchValue_9[1].fields[0];
                    path_3 = matchValue_9[0];
                    token_15 = head(matchValue_9[2]);
                }
            }
            else if (isOption(head(matchValue_9[2]).Text)) {
                matchResult_5 = 3;
                token_14 = head(matchValue_9[2]);
            }
            else if (matchValue_9[1].tag === 0) {
                matchResult_5 = 5;
                token_16 = head(matchValue_9[2]);
            }
            else {
                matchResult_5 = 4;
                commands_1 = matchValue_9[1].fields[0];
                path_3 = matchValue_9[0];
                token_15 = head(matchValue_9[2]);
            }
        }
        else {
            matchResult_5 = 0;
            path_2 = matchValue_9[0];
        }
        switch (matchResult_5) {
            case 0:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_2, HelpDetail.Long])]);
            case 1:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [empty(), HelpDetail.Long])]);
            case 2:
                return new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [singleton_1("completion"), HelpDetail.Long])]);
            case 3:
                return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* UnknownOption */ 0, [token_14.Text, undefined]), token_14.Source))]);
            case 4:
                return unknownCommand(path_3, commands_1, token_15);
            default:
                return new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(new CliErrorKind(/* UnexpectedArgument */ 7, [token_16.Text]), token_16.Source))]);
        }
    }) : ((matchValue_10.tag === 1) ? ((matchValue_10.fields[1].tag === 1) ? (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_4, helpDetail(matchValue_10.fields[1].fields[0].Text)])])) : ((matchValue_10.fields[1].tag === 2) ? (new FSharpResult$2(/* Error */ 1, [singleton_1(CliErrorModule_create(CliErrorKind.MissingCommand, matchValue_10.fields[1].fields[0].Source))])) : ((matchValue_10.fields[1].tag === 3) ? unknownCommand(path_4, matchValue_10.fields[0], matchValue_10.fields[1].fields[0]) : afterPending_1(() => (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowHelp */ 1, [path_4, HelpDetail.Short])])))))) : ((matchValue_10.tag === 0) ? ((namesCommand_1 = resolution.NamesCommand, (stopAtFirstPositional_1 = exists((_arg_5) => _arg_5.StopAtFirstPositional, toArray(matchValue_10.fields[0])), (args = matchValue_10.fields[1], (pending_1 = pending_4, (rest_1 = resolution.Rest, (options_3 = append(globalOptions, ItemModule_options(args.Items)), (builtIn = ((text) => {
        let opt_1;
        if (BuiltIn_isHelpAmong(options_3, text)) {
            return new CliResult$2(/* ShowHelp */ 1, [path_4, helpDetail(text)]);
        }
        else if (BuiltIn_allowsVersion(cli.Version != null, namesCommand_1) && (text === BuiltIn_optionName(BuiltInOption.Version))) {
            return new CliResult$2(/* ShowVersion */ 2, [(opt_1 = cli.Version, (opt_1 == null) ? throwOptionHasNoValue() : ((typeof opt_1 === "string") ? opt_1 : value_3(opt_1)))]);
        }
        else {
            return undefined;
        }
    }), (matchValue_5 = ((option_7 = scanOptions(options_3, stopAtFirstPositional_1, builtIn, pending_1), (option_7 != null) ? option_7 : scanOptions(options_3, stopAtFirstPositional_1, builtIn, rest_1))), (matchValue_5 == null) ? ((patternInput = ((isGlobal = ((metadata_2) => exists_1((other) => (other.Long === metadata_2.Long), globalOptions)), (loop = ((kept_mut_1, errors_4_mut_1, tokens_2_mut_1) => {
        loop:
        while (true) {
            const kept = kept_mut_1, errors_4 = errors_4_mut_1, tokens_2 = tokens_2_mut_1;
            let opt;
            const matchValue_4 = ShapeModule_step(options_3, (metadata_3, value_1) => {
                if (isGlobal(metadata_3)) {
                    return true;
                }
                else {
                    return !isOption(value_1.Text);
                }
            }, tokens_2);
            let matchResult_6, metadata_7, metadata_8, step_4, token_2, step_5;
            if (matchValue_4 != null) {
                if (matchValue_4.Shape.tag === 2) {
                    if (matchValue_4.Shape.fields[0].Rest != null) {
                        if (isGlobal(matchValue_4.Shape.fields[0].Rest)) {
                            matchResult_6 = 1;
                            metadata_7 = matchValue_4.Shape.fields[0].Rest;
                        }
                        else if (matchValue_4.Shape.fields[0].TakesNext != null) {
                            if ((matchValue_4.Token, !isGlobal(matchValue_4.Shape.fields[0].TakesNext))) {
                                matchResult_6 = 2;
                                metadata_8 = matchValue_4.Shape.fields[0].TakesNext;
                                step_4 = matchValue_4;
                                token_2 = matchValue_4.Token;
                            }
                            else {
                                matchResult_6 = 3;
                                step_5 = matchValue_4;
                            }
                        }
                        else {
                            matchResult_6 = 3;
                            step_5 = matchValue_4;
                        }
                    }
                    else if (matchValue_4.Shape.fields[0].TakesNext != null) {
                        if ((matchValue_4.Token, !isGlobal(matchValue_4.Shape.fields[0].TakesNext))) {
                            matchResult_6 = 2;
                            metadata_8 = matchValue_4.Shape.fields[0].TakesNext;
                            step_4 = matchValue_4;
                            token_2 = matchValue_4.Token;
                        }
                        else {
                            matchResult_6 = 3;
                            step_5 = matchValue_4;
                        }
                    }
                    else {
                        matchResult_6 = 3;
                        step_5 = matchValue_4;
                    }
                }
                else {
                    matchResult_6 = 3;
                    step_5 = matchValue_4;
                }
            }
            else {
                matchResult_6 = 0;
            }
            switch (matchResult_6) {
                case 0:
                    return [reverse(kept), reverse(errors_4)];
                case 1:
                    return [append(reverse(kept), tokens_2), reverse(errors_4)];
                case 2: {
                    const error_1 = CliErrorModule_create(new CliErrorKind(/* MissingOptionValue */ 2, [startsWith(token_2.Text, "--", 4) ? token_2.Text : ("-" + substring(token_2.Text, (token_2.Text.length - 1) | 0)), (opt = metadata_8.Placeholder, (opt == null) ? throwOptionHasNoValue() : ((typeof opt === "string") ? opt : value_3(opt)))]), token_2.Source);
                    kept_mut_1 = ((startsWith(token_2.Text, "--", 4) ? true : (token_2.Text.length === 2)) ? kept : cons(new Token(substring(token_2.Text, 0, (token_2.Text.length - 1) | 0), token_2.Source, token_2.OptionSource), kept));
                    errors_4_mut_1 = cons(error_1, errors_4);
                    tokens_2_mut_1 = step_4.Rest;
                    continue loop;
                }
                default: {
                    kept_mut_1 = append(ofArray(toArray(step_5.Value)), cons(step_5.Token, kept));
                    errors_4_mut_1 = errors_4;
                    tokens_2_mut_1 = step_5.Rest;
                    continue loop;
                }
            }
            break;
        }
    }), loop(empty(), empty(), pending_1)))), (tokenized = tokenize(environment, cli.Configuration, stopAtFirstPositional_1, builtInOptions(namesCommand_1), append(cli.Globals.Items, args.Items), append(patternInput[0], rest_1)), (errors_5 = append(patternInput[1], tokenized.Errors), (blamed = ((options_1 = options_3, choose((error) => {
        const matchValue_3 = error.Kind;
        let matchResult_7, name, name_1;
        switch (matchValue_3.tag) {
            case 2: {
                matchResult_7 = 0;
                name = matchValue_3.fields[0];
                break;
            }
            case 8: {
                matchResult_7 = 1;
                name_1 = matchValue_3.fields[0];
                break;
            }
            case 0: {
                if (matchValue_3.fields[1] != null) {
                    matchResult_7 = 1;
                    name_1 = ((typeof matchValue_3.fields[1] === "string") ? matchValue_3.fields[1] : value_3(matchValue_3.fields[1]));
                }
                else {
                    matchResult_7 = 2;
                }
                break;
            }
            default:
                matchResult_7 = 2;
        }
        switch (matchResult_7) {
            case 0: {
                const option_2 = tryFind((metadata) => {
                    if (OptionMetadataModule_hasName(name, metadata)) {
                        return true;
                    }
                    else if (name.length === 2) {
                        return OptionMetadataModule_hasShort(name[1] ?? getCharAtIndex(name, 1), metadata);
                    }
                    else {
                        return false;
                    }
                }, options_1);
                if (option_2 != null) {
                    return option_2.Long;
                }
                else {
                    return undefined;
                }
            }
            case 1: {
                const option_4 = tryFind((metadata_1) => OptionMetadataModule_hasName(name_1, metadata_1), options_1);
                if (option_4 != null) {
                    return option_4.Long;
                }
                else {
                    return undefined;
                }
            }
            default:
                return undefined;
        }
    }, errors_5))), (both = Args_map2((globals, command) => [globals, command], cli.Globals, args), Result_Map((tupledArg) => (new CliResult$2(/* Parsed */ 0, [tupledArg[0], tupledArg[1]])), combine(errors_5, Result_MapError((list_8) => filter((error_2) => {
        if (!exists((source_1) => contains(source_1, tokenized.Uncertain, {
            Equals: equals,
            GetHashCode: (x) => (safeHash(x) | 0),
        }), toArray(error_2.Source))) {
            const matchValue_6 = error_2.Kind;
            switch (matchValue_6.tag) {
                case 4:
                    return !contains(matchValue_6.fields[0], blamed, {
                        Equals: (x_1, y_1) => (x_1 === y_1),
                        GetHashCode: (x_1) => (stringHash(x_1) | 0),
                    });
                case 10:
                    return !exists_1((alternatives) => {
                        if (equals(Parsing_alternativeNames(alternatives), matchValue_6.fields[0])) {
                            return exists_1((metadata_9) => contains(metadata_9.Long, blamed, {
                                Equals: (x_2, y_2) => (x_2 === y_2),
                                GetHashCode: (x_2) => (stringHash(x_2) | 0),
                            }), collect_1(ItemModule_options, alternatives));
                        }
                        else {
                            return false;
                        }
                    }, Parsing_exclusiveGroups(append(cli.Globals.Items, args.Items)));
                case 12:
                    return isEmpty(errors_5);
                default:
                    return true;
            }
        }
        else {
            return false;
        }
    }, list_8), both.Run(tokenized.Values)))))))))) : (new FSharpResult$2(/* Ok */ 0, [matchValue_5]))))))))))) : (new FSharpResult$2(/* Ok */ 0, [new CliResult$2(/* ShowVersion */ 2, [(opt_2 = cli.Version, (opt_2 == null) ? throwOptionHasNoValue() : ((typeof opt_2 === "string") ? opt_2 : value_3(opt_2)))])]))))))))))));
}

/**
 * Finds the mistakes in the definition of a CLI.
 * 
 * An empty list means that the definition has no known mistake.
 */
export function verify(cli) {
    const problems = [];
    const report = (path, kind) => {
        void (problems.push(new CliProblem(path, kind)));
    };
    const duplicates = (values) => map((tuple) => tuple[0], filter((tupledArg) => (tupledArg[1] > 1), List_countBy((x) => x, values, {
        Equals: equals,
        GetHashCode: (x_1) => (structuralHash(x_1) | 0),
    })));
    const globalOptions = ItemModule_options(cli.Globals.Items);
    const checkNames = (path_1, ownOptions, inherited, namesCommand) => {
        const reserved = map(BuiltIn_optionName, BuiltIn_options(cli.Version != null, namesCommand));
        const all = append(inherited, ownOptions);
        const names = (list_4) => collect_1(OptionMetadataModule_names, list_4);
        const inheritedLongs = duplicates(names(inherited));
        const inheritedShorts = duplicates(choose((_arg_1) => _arg_1.Short, inherited));
        const enumerator = getEnumerator(List_except(inheritedLongs, duplicates(names(all)), {
            Equals: (x_2, y_1) => (x_2 === y_1),
            GetHashCode: (x_2) => (stringHash(x_2) | 0),
        }));
        try {
            while (enumerator["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_1, new CliProblemKind(/* DuplicateOption */ 0, [enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator);
        }
        const enumerator_1 = getEnumerator(List_except(inheritedShorts, duplicates(choose((_arg_2) => _arg_2.Short, all)), {
            Equals: (x_3, y_2) => (x_3 === y_2),
            GetHashCode: (x_3) => (stringHash(x_3) | 0),
        }));
        try {
            while (enumerator_1["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_1, new CliProblemKind(/* DuplicateShortOption */ 1, [enumerator_1["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator_1);
        }
        const inheritedNames = names(inherited);
        const enumerator_2 = getEnumerator(all);
        try {
            while (enumerator_2["System.Collections.IEnumerator.MoveNext"]()) {
                const metadata_1 = enumerator_2["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_3 = getEnumerator(all);
                try {
                    while (enumerator_3["System.Collections.IEnumerator.MoveNext"]()) {
                        const other = enumerator_3["System.Collections.Generic.IEnumerator`1.get_Current"]();
                        if (!(contains(metadata_1.Long, inheritedNames, {
                            Equals: (x_4, y_3) => (x_4 === y_3),
                            GetHashCode: (x_4) => (stringHash(x_4) | 0),
                        }) && contains(other.Long, inheritedNames, {
                            Equals: (x_5, y_4) => (x_5 === y_4),
                            GetHashCode: (x_5) => (stringHash(x_5) | 0),
                        })) && other.Negatable) {
                            const enumerator_4 = getEnumerator(OptionMetadataModule_names(metadata_1));
                            try {
                                while (enumerator_4["System.Collections.IEnumerator.MoveNext"]()) {
                                    const name_1 = enumerator_4["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                    const enumerator_5 = getEnumerator(OptionMetadataModule_names(other));
                                    try {
                                        while (enumerator_5["System.Collections.IEnumerator.MoveNext"]()) {
                                            const otherName = enumerator_5["System.Collections.Generic.IEnumerator`1.get_Current"]();
                                            if (name_1 === OptionMetadataModule_negation(otherName)) {
                                                report(path_1, new CliProblemKind(/* UnreachableOption */ 9, [name_1, otherName]));
                                            }
                                        }
                                    }
                                    finally {
                                        disposeSafe(enumerator_5);
                                    }
                                }
                            }
                            finally {
                                disposeSafe(enumerator_4);
                            }
                        }
                    }
                }
                finally {
                    disposeSafe(enumerator_3);
                }
            }
        }
        finally {
            disposeSafe(enumerator_2);
        }
        const enumerator_6 = getEnumerator(ownOptions);
        try {
            while (enumerator_6["System.Collections.IEnumerator.MoveNext"]()) {
                let implicitValue;
                const metadata_2 = enumerator_6["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_7 = getEnumerator(OptionMetadataModule_names(metadata_2));
                try {
                    while (enumerator_7["System.Collections.IEnumerator.MoveNext"]()) {
                        const name_2 = enumerator_7["System.Collections.Generic.IEnumerator`1.get_Current"]();
                        if (((!startsWith(name_2, "--", 4) ? true : (name_2.length < 3)) ? true : (name_2.indexOf("=") >= 0)) ? true : (name_2.indexOf(" ") >= 0)) {
                            report(path_1, new CliProblemKind(/* InvalidOptionName */ 3, [name_2]));
                        }
                        if (contains(name_2, reserved, {
                            Equals: (x_6, y_5) => (x_6 === y_5),
                            GetHashCode: (x_6) => (stringHash(x_6) | 0),
                        })) {
                            report(path_1, new CliProblemKind(/* ReservedOption */ 2, [name_2]));
                        }
                    }
                }
                finally {
                    disposeSafe(enumerator_7);
                }
                if (equals(metadata_2.Short, "-")) {
                    report(path_1, new CliProblemKind(/* InvalidOptionName */ 3, ["--"]));
                }
                if (equals(metadata_2.Short, BuiltIn_shortHelp)) {
                    report(path_1, new CliProblemKind(/* ReservedOption */ 2, ["-h"]));
                }
                if (((equals(metadata_2.DefaultState, true) && !metadata_2.Negatable) && (metadata_2.EnvironmentVariable == null)) && (metadata_2.ConfigurationKey == null)) {
                    report(path_1, new CliProblemKind(/* UnnegatableDefaultTrue */ 10, [metadata_2.Long]));
                }
                const enumerator_8 = getEnumerator(List_distinct(metadata_2.ValueMistakes, {
                    Equals: (x_7, y_6) => (x_7 === y_6),
                    GetHashCode: (x_7) => (stringHash(x_7) | 0),
                }));
                try {
                    while (enumerator_8["System.Collections.IEnumerator.MoveNext"]()) {
                        report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, enumerator_8["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
                    }
                }
                finally {
                    disposeSafe(enumerator_8);
                }
                const matchValue = metadata_2.ImplicitValue;
                let matchResult, implicitValue_1;
                if (matchValue != null) {
                    if ((implicitValue = ((typeof matchValue === "string") ? matchValue : value_3(matchValue)), !isEmpty(metadata_2.Choices) && !contains(implicitValue, metadata_2.Choices, {
                        Equals: (x_8, y_7) => (x_8 === y_7),
                        GetHashCode: (x_8) => (stringHash(x_8) | 0),
                    }))) {
                        matchResult = 0;
                        implicitValue_1 = ((typeof matchValue === "string") ? matchValue : value_3(matchValue));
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
                        report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, `implicit value: '${implicitValue_1 || ""}' is not one of: ${join(", ", metadata_2.Choices) || ""}`]));
                        break;
                    }
                }
                if ((metadata_2.ImplicitValue != null) && (metadata_2.RestName != null)) {
                    report(path_1, new CliProblemKind(/* InvalidValue */ 17, [metadata_2.Long, "a rest option cannot have an implicit value"]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_6);
        }
    };
    const checkLeaf = (path_3, items_2, namesCommand_1) => {
        checkNames(path_3, ItemModule_options(items_2), globalOptions, namesCommand_1);
        const path_2 = path_3;
        const items = items_2;
        const positionals = filter((_arg_3) => {
            switch (_arg_3.tag) {
                case 1:
                case 2:
                    return true;
                default:
                    return false;
            }
        }, ItemModule_flatten(items));
        const checkLast = (positionals_1_mut) => {
            checkLast:
            while (true) {
                const positionals_1 = positionals_1_mut;
                let matchResult_1, metadata_3, rest, name_3, rest_1, rest_2;
                if (!isEmpty(positionals_1)) {
                    if (isEmpty(tail(positionals_1))) {
                        matchResult_1 = 0;
                    }
                    else {
                        switch (head(positionals_1).tag) {
                            case 1: {
                                matchResult_1 = 1;
                                metadata_3 = head(positionals_1).fields[0];
                                rest = tail(positionals_1);
                                break;
                            }
                            case 2: {
                                matchResult_1 = 2;
                                name_3 = head(positionals_1).fields[0];
                                rest_1 = tail(positionals_1);
                                break;
                            }
                            default: {
                                matchResult_1 = 3;
                                rest_2 = tail(positionals_1);
                            }
                        }
                    }
                }
                else {
                    matchResult_1 = 0;
                }
                switch (matchResult_1) {
                    case 0: {
                        break;
                    }
                    case 1: {
                        if (metadata_3.Repeatable) {
                            report(path_2, new CliProblemKind(/* NotLast */ 5, [metadata_3.Name]));
                        }
                        positionals_1_mut = rest;
                        continue checkLast;
                        break;
                    }
                    case 2: {
                        report(path_2, new CliProblemKind(/* NotLast */ 5, [name_3]));
                        positionals_1_mut = rest_1;
                        continue checkLast;
                        break;
                    }
                    case 3: {
                        positionals_1_mut = rest_2;
                        continue checkLast;
                        break;
                    }
                }
                break;
            }
        };
        checkLast(positionals);
        const checkOrder = (seenOptional, items_1) => fold((seenOptional_1, item) => {
            switch (item.tag) {
                case 5:
                    return checkOrder(seenOptional_1, item.fields[1]);
                case 4: {
                    const children_1 = item.fields[0];
                    if (checkOrder(seenOptional_1, children_1)) {
                        return true;
                    }
                    else {
                        return !isEmpty(ItemModule_arguments(children_1));
                    }
                }
                case 3:
                    return fold((seenOptional_3, alternative) => {
                        if (checkOrder(seenOptional_3, alternative)) {
                            return true;
                        }
                        else {
                            return !isEmpty(ItemModule_arguments(alternative));
                        }
                    }, seenOptional_1, item.fields[0]);
                case 0:
                case 2:
                    return seenOptional_1;
                default: {
                    const metadata_4 = item.fields[0];
                    if (metadata_4.Required && seenOptional_1) {
                        report(path_2, new CliProblemKind(/* RequiredAfterOptional */ 4, [metadata_4.Name]));
                    }
                    if (seenOptional_1 ? true : !metadata_4.Required) {
                        return true;
                    }
                    else {
                        return metadata_4.Repeatable;
                    }
                }
            }
        }, seenOptional, items_1);
        checkOrder(false, items);
        const positionalNames = choose(ItemModule_key, positionals);
        const enumerator_9 = getEnumerator(List_distinct(positionalNames, {
            Equals: (x_9, y_8) => (x_9 === y_8),
            GetHashCode: (x_9) => (stringHash(x_9) | 0),
        }));
        try {
            while (enumerator_9["System.Collections.IEnumerator.MoveNext"]()) {
                const name_4 = enumerator_9["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if (isNullOrWhiteSpace(name_4)) {
                    report(path_2, new CliProblemKind(/* InvalidArgumentName */ 8, [name_4]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_9);
        }
        const enumerator_10 = getEnumerator(duplicates(positionalNames));
        try {
            while (enumerator_10["System.Collections.IEnumerator.MoveNext"]()) {
                const name_5 = enumerator_10["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if (!isNullOrWhiteSpace(name_5)) {
                    report(path_2, new CliProblemKind(/* DuplicateArgument */ 7, [name_5]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_10);
        }
        const enumerator_11 = getEnumerator(ItemModule_arguments(items_2));
        try {
            while (enumerator_11["System.Collections.IEnumerator.MoveNext"]()) {
                const argument = enumerator_11["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const enumerator_12 = getEnumerator(List_distinct(argument.ValueMistakes, {
                    Equals: (x_10, y_9) => (x_10 === y_9),
                    GetHashCode: (x_10) => (stringHash(x_10) | 0),
                }));
                try {
                    while (enumerator_12["System.Collections.IEnumerator.MoveNext"]()) {
                        report(path_3, new CliProblemKind(/* InvalidValue */ 17, [argument.Name, enumerator_12["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
                    }
                }
                finally {
                    disposeSafe(enumerator_12);
                }
            }
        }
        finally {
            disposeSafe(enumerator_11);
        }
    };
    const checkGroup = (path_4, commands) => {
        const names_1 = collect_1((command) => cons(command.Name, command.Aliases), commands);
        const enumerator_13 = getEnumerator(names_1);
        try {
            while (enumerator_13["System.Collections.IEnumerator.MoveNext"]()) {
                const name_6 = enumerator_13["System.Collections.Generic.IEnumerator`1.get_Current"]();
                if ((isNullOrWhiteSpace(name_6) ? true : startsWith(name_6, "-", 4)) ? true : (name_6.indexOf(" ") >= 0)) {
                    report(path_4, new CliProblemKind(/* InvalidCommandName */ 12, [name_6]));
                }
            }
        }
        finally {
            disposeSafe(enumerator_13);
        }
        const enumerator_14 = getEnumerator(duplicates(names_1));
        try {
            while (enumerator_14["System.Collections.IEnumerator.MoveNext"]()) {
                report(path_4, new CliProblemKind(/* DuplicateCommand */ 13, [enumerator_14["System.Collections.Generic.IEnumerator`1.get_Current"]()]));
            }
        }
        finally {
            disposeSafe(enumerator_14);
        }
        const matchValue_1 = filter((_arg_4) => _arg_4.IsDefault, commands);
        let matchResult_2, defaults;
        if (!isEmpty(matchValue_1)) {
            if (!isEmpty(tail(matchValue_1))) {
                matchResult_2 = 0;
                defaults = matchValue_1;
            }
            else {
                matchResult_2 = 1;
            }
        }
        else {
            matchResult_2 = 1;
        }
        switch (matchResult_2) {
            case 0: {
                report(path_4, new CliProblemKind(/* MultipleDefaultCommands */ 16, [map((_arg_5) => _arg_5.Name, defaults)]));
                break;
            }
        }
        if (isEmpty(path_4)) {
            const enumerator_15 = getEnumerator(names_1);
            try {
                while (enumerator_15["System.Collections.IEnumerator.MoveNext"]()) {
                    const name_8 = enumerator_15["System.Collections.Generic.IEnumerator`1.get_Current"]();
                    if ((name_8 === BuiltIn_completeCommand) ? true : (BuiltIn_tryRootCommand(cli.HelpCommand, name_8) != null)) {
                        report(path_4, new CliProblemKind(/* ReservedCommand */ 14, [name_8]));
                    }
                }
            }
            finally {
                disposeSafe(enumerator_15);
            }
        }
        const enumerator_16 = getEnumerator(commands);
        try {
            while (enumerator_16["System.Collections.IEnumerator.MoveNext"]()) {
                const command_1 = enumerator_16["System.Collections.Generic.IEnumerator`1.get_Current"]();
                const commandPath = append(path_4, singleton_1(command_1.Name));
                const matchValue_2 = command_1.Node;
                if (matchValue_2.tag === 1) {
                    if (isEmpty(matchValue_2.fields[0])) {
                        report(commandPath, CliProblemKind.EmptyGroup);
                    }
                    else {
                        checkGroup(commandPath, matchValue_2.fields[0]);
                    }
                }
                else {
                    checkLeaf(commandPath, matchValue_2.fields[0].Items, true);
                }
            }
        }
        finally {
            disposeSafe(enumerator_16);
        }
    };
    if (isNullOrWhiteSpace(cli.Name)) {
        report(empty(), new CliProblemKind(/* InvalidCliName */ 11, [cli.Name]));
    }
    checkNames(empty(), globalOptions, empty(), false);
    const enumerator_17 = getEnumerator(ItemModule_arguments(cli.Globals.Items));
    try {
        while (enumerator_17["System.Collections.IEnumerator.MoveNext"]()) {
            report(empty(), new CliProblemKind(/* GlobalArgument */ 6, [enumerator_17["System.Collections.Generic.IEnumerator`1.get_Current"]().Name]));
        }
    }
    finally {
        disposeSafe(enumerator_17);
    }
    const matchValue_3 = ItemModule_rest(cli.Globals.Items);
    if (matchValue_3 == null) {
    }
    else {
        report(empty(), new CliProblemKind(/* GlobalArgument */ 6, [(typeof matchValue_3 === "string") ? matchValue_3 : value_3(matchValue_3)]));
    }
    const matchValue_4 = cli.Root;
    if (matchValue_4.tag === 0) {
        checkLeaf(empty(), matchValue_4.fields[0].Items, false);
    }
    else {
        checkGroup(empty(), matchValue_4.fields[0]);
    }
    return ofSeq(problems);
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
                            return builder$0040.Combine(runtime.OutIsTerminal ? ((style_1 = runtime.ErrorStyle, (invocation = CompletionInstall_invocation(cli.Name, shell, commandName), (runtime.Error(join("\n", toList(delay(() => append_1(singleton(""), delay(() => append_1(singleton(style_1.Heading("Try it in this shell:")), delay(() => append_1(singleton("  " + CompletionInstall_tryIt(shell, invocation)), delay(() => append_1(singleton(""), delay(() => append_1(singleton(style_1.Heading("Install it:")), delay(() => map_1((step) => ("  " + step), CompletionInstall_steps(shell, invocation, commandName)))))))))))))))), builder$0040.Zero())))) : builder$0040.Zero(), builder$0040.Delay(() => builder$0040.Return(codes.Success)));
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
            return builder$0040.Combine(!(isInterrupted && isCancellation(exn)) ? ((error(describe(runtime.Verify, exn)), builder$0040.Zero())) : builder$0040.Zero(), builder$0040.Delay(() => (isInterrupted ? builder$0040.Return(codes.Interrupted) : builder$0040.Return(codes.HandlerFailure))));
        });
    }));
}

const interruptGracePeriod = fromSeconds(5);

function runInProcess(observesCancellation, arguments$, handler, cli) {
    const cancellation = createCancellationToken();
    let runtime;
    const bind$0040 = CliRuntimeModule_system();
    runtime = (new CliRuntime(bind$0040.Environment, bind$0040.Out, bind$0040.Error, bind$0040.OutStyle, bind$0040.ErrorStyle, bind$0040.OutIsTerminal, bind$0040.Width, bind$0040.Verify, bind$0040.ExitCodes, cancellation));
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

