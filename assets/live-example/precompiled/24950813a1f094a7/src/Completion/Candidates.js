
import { Description_firstParagraph } from "../Types.js";
import { ValueCompletionModule_prefixed, ValueCompletionModule_complete, CompletionCandidate } from "../Value.js";
import { reverse, truncate, append, choose, exists, collect, fold, tail, length, head as head_1, cons, singleton, ofArray, tryFind, isEmpty, map, empty, filter } from "fable-library-js/List.js";
import { getCharAtIndex, substring, split, startsWith } from "fable-library-js/String.js";
import { CompletionResult, CompletionDirective } from "./Types.js";
import { value as value_2, toArray, ofNullable, defaultArg } from "fable-library-js/Option.js";
import { ItemModule_rest, ItemModule_arguments, ItemModule_options, OptionMetadataModule_negation, OptionMetadataModule_names, ItemModule_flatten, ItemModule_key, OptionMetadata_$reflection, OptionMetadataModule_tryFindShort, OptionMetadataModule_hasName } from "../Advanced.js";
import { arrayItem } from "fable-library-js/Array.js";
import { Record } from "fable-library-js/Types.js";
import { record_type, bool_type, int32_type, option_type, class_type, string_type } from "fable-library-js/Reflection.js";
import { optionTakingValue, restOption, isOption } from "../Tokenizer.js";
import { FSharpSet__Contains, empty as empty_1, FSharpSet__Add } from "fable-library-js/Set.js";
import { comparePrimitives } from "fable-library-js/Util.js";
import { empty as empty_2, singleton as singleton_1, append as append_1, delay, toList, exists as exists_1, map as map_1 } from "fable-library-js/Seq.js";
import { isControl } from "fable-library-js/Char.js";
import { Resolve_defaultLeaf, Resolve_helpTopic, Resolve_tokens, Resolve_resolve } from "../Resolve.js";
import { BuiltIn_rootCommands, BuiltIn_options } from "../BuiltIn.js";
import { CompletionCommand_args } from "../Definition.js";

function candidate(label, description) {
    return new CompletionCandidate(label, Description_firstParagraph(description));
}

function startingWith(current, candidates_1) {
    return filter((candidate_1) => startsWith(candidate_1.Label, current, 4), candidates_1);
}

function noFiles(candidates_1) {
    return new CompletionResult(candidates_1, CompletionDirective.NoFiles, "");
}

function result(completion) {
    let matchValue;
    if (completion.tag === 1) {
        const path = completion.fields[0];
        return new CompletionResult(empty(), (matchValue = path.Hint, (matchValue.tag === 2) ? CompletionDirective.Directories : ((matchValue.tag === 0) ? CompletionDirective.NoFiles : CompletionDirective.Files)), (path.Hint.tag === 0) ? "" : path.Prefix);
    }
    else {
        return noFiles(map((suggestion) => candidate(suggestion.Label, defaultArg(ofNullable(suggestion.Description), "")), completion.fields[0]));
    }
}

function optionCompletion(metadata, typed) {
    return ValueCompletionModule_complete(metadata.Choices, metadata.Complete, metadata.Hint, metadata.PathCompletion, typed);
}

function optionValues(metadata, current) {
    return result(optionCompletion(metadata, current));
}

function restValues(metadata, current) {
    const matchValue = optionValues(metadata, current);
    let matchResult, result_2;
    if (isEmpty(matchValue.Candidates)) {
        if (matchValue.Directive.tag === 1) {
            matchResult = 0;
        }
        else {
            matchResult = 1;
            result_2 = matchValue;
        }
    }
    else {
        matchResult = 1;
        result_2 = matchValue;
    }
    switch (matchResult) {
        case 0: {
            const result_1 = matchValue;
            return new CompletionResult(result_1.Candidates, CompletionDirective.Default, result_1.PathPrefix);
        }
        default:
            return result_2;
    }
}

function optionsIn(options, token) {
    const long = (name) => {
        const option_1 = tryFind((metadata) => OptionMetadataModule_hasName(name, metadata), options);
        if (option_1 != null) {
            return option_1.Long;
        }
        else {
            return undefined;
        }
    };
    if (startsWith(token, "--", 4)) {
        const name_1 = arrayItem(0, split(token, ["="], undefined, 0));
        const matchValue = long(name_1);
        if (matchValue == null) {
            if (startsWith(name_1, "--no-", 4)) {
                return ofArray(toArray(long("--" + substring(name_1, 5))));
            }
            else {
                return empty();
            }
        }
        else {
            return singleton((typeof matchValue === "string") ? matchValue : value_2(matchValue));
        }
    }
    else {
        const shorts = (index_mut, found_mut) => {
            shorts:
            while (true) {
                const index = index_mut, found = found_mut;
                if (index >= token.length) {
                    return found;
                }
                else {
                    const matchValue_1 = OptionMetadataModule_tryFindShort(token[index] ?? getCharAtIndex(token, index), options);
                    if (matchValue_1 == null) {
                        index_mut = ((index + 1) | 0);
                        found_mut = found;
                        continue shorts;
                    }
                    else if (matchValue_1.Placeholder != null) {
                        const metadata_2 = matchValue_1;
                        return cons(metadata_2.Long, found);
                    }
                    else {
                        const metadata_3 = matchValue_1;
                        index_mut = ((index + 1) | 0);
                        found_mut = cons(metadata_3.Long, found);
                        continue shorts;
                    }
                }
                break;
            }
        };
        return shorts(1, empty());
    }
}

class Context extends Record {
    constructor(Used, Option, RestOption, Operands, OnlyOperands) {
        super();
        this.Used = Used;
        this.Option = Option;
        this.RestOption = RestOption;
        this.Operands = (Operands | 0);
        this.OnlyOperands = OnlyOperands;
    }
}

function Context_$reflection() {
    return record_type("EasyBuild.Cli.Candidates.Context", [], Context, () => [["Used", class_type("Microsoft.FSharp.Collections.FSharpSet`1", [string_type])], ["Option", option_type(OptionMetadata_$reflection())], ["RestOption", option_type(OptionMetadata_$reflection())], ["Operands", int32_type], ["OnlyOperands", bool_type]]);
}

function context(options, stopAtFirstPositional, tokens) {
    const loop = (context_1_mut, tokens_1_mut) => {
        loop:
        while (true) {
            const context_1 = context_1_mut, tokens_1 = tokens_1_mut;
            if (!isEmpty(tokens_1)) {
                if (head_1(tokens_1) === "--") {
                    return new Context(context_1.Used, context_1.Option, context_1.RestOption, (context_1.Operands + length(tail(tokens_1))) | 0, true);
                }
                else if (isOption(head_1(tokens_1))) {
                    const context_2 = new Context(fold(FSharpSet__Add, context_1.Used, optionsIn(options, head_1(tokens_1))), context_1.Option, context_1.RestOption, context_1.Operands, context_1.OnlyOperands);
                    const matchValue = restOption(options, head_1(tokens_1));
                    const matchValue_1 = optionTakingValue(options, head_1(tokens_1));
                    if (matchValue == null) {
                        if (matchValue_1 == null) {
                            context_1_mut = context_2;
                            tokens_1_mut = tail(tokens_1);
                            continue loop;
                        }
                        else if (!isEmpty(tail(tokens_1))) {
                            context_1_mut = context_2;
                            tokens_1_mut = tail(tail(tokens_1));
                            continue loop;
                        }
                        else {
                            const metadata_1 = matchValue_1;
                            return new Context(context_2.Used, metadata_1, context_2.RestOption, context_2.Operands, context_2.OnlyOperands);
                        }
                    }
                    else {
                        const metadata = matchValue;
                        return new Context(context_2.Used, context_2.Option, metadata, context_2.Operands, context_2.OnlyOperands);
                    }
                }
                else if (stopAtFirstPositional) {
                    return new Context(context_1.Used, context_1.Option, context_1.RestOption, ((context_1.Operands + 1) + length(tail(tokens_1))) | 0, true);
                }
                else {
                    context_1_mut = (new Context(context_1.Used, context_1.Option, context_1.RestOption, (context_1.Operands + 1) | 0, context_1.OnlyOperands));
                    tokens_1_mut = tail(tokens_1);
                    continue loop;
                }
            }
            else {
                return context_1;
            }
            break;
        }
    };
    return loop(new Context(empty_1({
        Compare: (x, y) => (comparePrimitives(x, y) | 0),
    }), undefined, undefined, 0, false), tokens);
}

function available(used, items) {
    return collect((_arg) => {
        let matchResult, children;
        switch (_arg.tag) {
            case 3: {
                matchResult = 0;
                break;
            }
            case 4: {
                matchResult = 1;
                children = _arg.fields[0];
                break;
            }
            case 5: {
                matchResult = 1;
                children = _arg.fields[1];
                break;
            }
            default:
                matchResult = 2;
        }
        switch (matchResult) {
            case 0: {
                const alternatives = _arg.fields[0];
                const chosen = filter((alternative) => exists((value) => FSharpSet__Contains(used, value), choose(ItemModule_key, ItemModule_flatten(alternative))), alternatives);
                if (isEmpty(chosen)) {
                    return collect((items_1) => available(used, items_1), alternatives);
                }
                else {
                    return collect((items_2) => available(used, items_2), chosen);
                }
            }
            case 1:
                return available(used, children);
            default:
                return singleton(_arg);
        }
    }, items);
}

function optionCandidates(options, used, builtIns, current) {
    return noFiles(startingWith(current, append(collect((metadata_1) => {
        const matching = (names) => {
            let option_1;
            return ofArray(toArray((option_1 = tryFind((name) => startsWith(name, current, 4), names), (option_1 != null) ? candidate((typeof option_1 === "string") ? option_1 : value_2(option_1), metadata_1.Help) : undefined)));
        };
        const names_1 = OptionMetadataModule_names(metadata_1);
        return append(matching(names_1), metadata_1.Negatable ? matching(map(OptionMetadataModule_negation, names_1)) : empty());
    }, filter((metadata) => {
        if (!metadata.Hidden) {
            if (metadata.Repeatable) {
                return true;
            }
            else {
                return !FSharpSet__Contains(used, metadata.Long);
            }
        }
        else {
            return false;
        }
    }, options)), builtIns)));
}

const helpCandidate = candidate("--help", "Show help");

function completeArgs(builtIns, globalItems, items, stopAtFirstPositional, tokens, current) {
    let argument_3, completion;
    const allItems = append(globalItems, items);
    const options = ItemModule_options(allItems);
    const arguments$ = ItemModule_arguments(items);
    const context_1 = context(options, stopAtFirstPositional, tokens);
    const used_1 = fold((used, argument) => FSharpSet__Add(used, argument.Name), context_1.Used, truncate(context_1.Operands, arguments$));
    const availableItems = available(used_1, allItems);
    const canBeOption = !context_1.OnlyOperands;
    const offerOptions = () => optionCandidates(ItemModule_options(availableItems), used_1, builtIns, current);
    let inlineOption;
    const matchValue = current.indexOf("=") | 0;
    if (((matchValue > 2) && startsWith(current, "--", 4)) && canBeOption) {
        const index_1 = matchValue | 0;
        const name = substring(current, 0, index_1);
        const option_1 = tryFind((metadata) => {
            if (OptionMetadataModule_hasName(name, metadata)) {
                return metadata.Placeholder != null;
            }
            else {
                return false;
            }
        }, options);
        inlineOption = ((option_1 != null) ? [option_1, substring(current, (index_1 + 1) | 0)] : undefined);
    }
    else {
        inlineOption = undefined;
    }
    const matchValue_1 = context_1.RestOption;
    if (matchValue_1 == null) {
        const matchValue_2 = context_1.Option;
        if (matchValue_2 == null) {
            if (inlineOption == null) {
                if (startsWith(current, "-", 4) && canBeOption) {
                    return offerOptions();
                }
                else {
                    const pick = (index_2_mut, arguments$_1_mut) => {
                        pick:
                        while (true) {
                            const index_2 = index_2_mut, arguments$_1 = arguments$_1_mut;
                            if (!isEmpty(arguments$_1)) {
                                if (head_1(arguments$_1).Repeatable ? true : (index_2 === 0)) {
                                    return head_1(arguments$_1);
                                }
                                else {
                                    index_2_mut = ((index_2 - 1) | 0);
                                    arguments$_1_mut = tail(arguments$_1);
                                    continue pick;
                                }
                            }
                            else {
                                return undefined;
                            }
                            break;
                        }
                    };
                    let matchValue_4;
                    const option_3 = pick(context_1.Operands, arguments$);
                    matchValue_4 = ((option_3 != null) ? (((argument_3 = option_3, exists((other) => (other.Name === argument_3.Name), ItemModule_arguments(availableItems)))) ? option_3 : undefined) : undefined);
                    if (matchValue_4 == null) {
                        const matchValue_5 = ItemModule_rest(items);
                        if (matchValue_5 == null) {
                            if ((current === "") && canBeOption) {
                                return offerOptions();
                            }
                            else {
                                return noFiles(empty());
                            }
                        }
                        else {
                            return new CompletionResult(empty(), CompletionDirective.Default, "");
                        }
                    }
                    else {
                        const argument_4 = matchValue_4;
                        return result(ValueCompletionModule_complete(argument_4.Choices, argument_4.Complete, argument_4.Hint, argument_4.PathCompletion, current));
                    }
                }
            }
            else {
                const prefix = inlineOption[1];
                return result((completion = optionCompletion(inlineOption[0], prefix), ValueCompletionModule_prefixed(substring(current, 0, (current.length - prefix.length) | 0), completion)));
            }
        }
        else {
            return optionValues(matchValue_2, current);
        }
    }
    else {
        return restValues(matchValue_1, current);
    }
}

function printable(result_1) {
    return new CompletionResult(map((candidate_2) => (new CompletionCandidate(candidate_2.Label, Array.from(map_1((character) => {
        if (isControl(character)) {
            return " ";
        }
        else {
            return character;
        }
    }, candidate_2.Description.split(""))).join(''))), filter((candidate_1) => !exists_1(isControl, candidate_1.Label.split("")), result_1.Candidates)), result_1.Directive, result_1.PathPrefix);
}

function candidates(cli, words) {
    let patternInput;
    const matchValue = reverse(words);
    patternInput = (!isEmpty(matchValue) ? [reverse(tail(matchValue)), head_1(matchValue)] : [empty(), ""]);
    const current = patternInput[1];
    const globalItems = cli.Globals.Items;
    const globalOptions = ItemModule_options(globalItems);
    const resolution = Resolve_resolve(globalOptions, cli.Version != null, cli.HelpCommand, false, cli.Root, Resolve_tokens(patternInput[0]));
    const pending = map((_arg) => _arg.Text, resolution.Pending);
    const rest = map((_arg_1) => _arg_1.Text, resolution.Rest);
    const isRoot = isEmpty(resolution.Path);
    const builtIns = map((_arg_2) => {
        if (_arg_2.tag === 1) {
            return candidate("--version", "Show the version");
        }
        else {
            return helpCandidate;
        }
    }, BuiltIn_options(cli.Version != null, resolution.NamesCommand));
    const completionCandidate = candidate("completion", "Print the shell completion script");
    const builtInCommands = isRoot ? map((_arg_3) => {
        if (_arg_3.tag === 1) {
            return completionCandidate;
        }
        else {
            return candidate("help", "Show the help of a command");
        }
    }, BuiltIn_rootCommands(cli.HelpCommand)) : empty();
    const visibleCommands = (commands) => map((command_1) => candidate(command_1.Name, command_1.Description), filter((command) => !command.Hidden, commands));
    const matchValue_1 = resolution.Target;
    let matchResult, args, command_2, commands_2;
    switch (matchValue_1.tag) {
        case 2: {
            matchResult = 1;
            break;
        }
        case 0: {
            matchResult = 2;
            args = matchValue_1.fields[1];
            command_2 = matchValue_1.fields[0];
            break;
        }
        case 1: {
            if (matchValue_1.fields[1].tag === 0) {
                matchResult = 3;
                commands_2 = matchValue_1.fields[0];
            }
            else {
                matchResult = 4;
            }
            break;
        }
        case 4: {
            matchResult = 4;
            break;
        }
        default:
            matchResult = 0;
    }
    switch (matchResult) {
        case 0: {
            const matchValue_2 = Resolve_helpTopic(empty(), cli.Root, resolution.Rest);
            let matchResult_1, commands_1, path;
            if (matchValue_2[1].tag === 1) {
                if (isEmpty(matchValue_2[2])) {
                    matchResult_1 = 0;
                    commands_1 = matchValue_2[1].fields[0];
                    path = matchValue_2[0];
                }
                else {
                    matchResult_1 = 1;
                }
            }
            else {
                matchResult_1 = 1;
            }
            switch (matchResult_1) {
                case 0:
                    return noFiles(startingWith(current, toList(delay(() => append_1(visibleCommands(commands_1), delay(() => (isEmpty(path) ? singleton_1(completionCandidate) : empty_2())))))));
                default:
                    return noFiles(empty());
            }
        }
        case 1:
            return completeArgs(singleton(helpCandidate), empty(), CompletionCommand_args.Items, false, rest, current);
        case 2:
            return completeArgs(builtIns, globalItems, args.Items, exists_1((_arg_4) => _arg_4.StopAtFirstPositional, toArray(command_2)), append(pending, rest), current);
        case 3: {
            let patternInput_1;
            const matchValue_3 = Resolve_defaultLeaf(commands_2);
            patternInput_1 = ((matchValue_3 == null) ? [empty(), false] : [matchValue_3[1].Items, matchValue_3[0].StopAtFirstPositional]);
            const defaultItems = patternInput_1[0];
            const completeDefault = () => completeArgs(builtIns, globalItems, defaultItems, patternInput_1[1], pending, current);
            const matchValue_4 = context(globalOptions, false, pending);
            let matchResult_2;
            if (matchValue_4.Option != null) {
                matchResult_2 = 0;
            }
            else if (matchValue_4.RestOption != null) {
                matchResult_2 = 0;
            }
            else if (startsWith(current, "-", 4)) {
                matchResult_2 = 1;
            }
            else {
                matchResult_2 = 2;
            }
            switch (matchResult_2) {
                case 0:
                    return completeDefault();
                case 1:
                    return completeDefault();
                default: {
                    const commandCandidates = startingWith(current, toList(delay(() => append_1(visibleCommands(commands_2), delay(() => builtInCommands)))));
                    if (isEmpty(ItemModule_arguments(defaultItems)) && (ItemModule_rest(defaultItems) == null)) {
                        return noFiles(commandCandidates);
                    }
                    else {
                        const result_1 = completeDefault();
                        return new CompletionResult(append(commandCandidates, result_1.Candidates), result_1.Directive, result_1.PathPrefix);
                    }
                }
            }
        }
        default:
            return noFiles(empty());
    }
}

export function complete(cli, words) {
    return printable(candidates(cli, words));
}

