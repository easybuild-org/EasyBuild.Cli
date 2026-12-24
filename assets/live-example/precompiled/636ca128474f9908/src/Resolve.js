
import { FSharpRef, Record, Union } from "fable-library-js/Types.js";
import { ItemModule_options, Token, Token_$reflection } from "./Advanced.js";
import { record_type, bool_type, string_type, list_type, option_type, union_type } from "fable-library-js/Reflection.js";
import { Lazy, physicalHash } from "fable-library-js/Util.js";
import { Command_matches, Command$1_$reflection } from "./Command.js";
import { Args$1_$reflection } from "./Args.js";
import { singleton, ofArrayWithTail, empty, cons, tail, append, head, exists, ofArray, collect, tryFind, isEmpty, reverse, mapIndexed } from "fable-library-js/List.js";
import { Source } from "./Types.js";
import { FSharpChoice$2 } from "fable-library-js/Choice.js";
import { toArray } from "fable-library-js/Option.js";
import { isShortHelp, optionTakingValue, isOptionOf, restOption, isOption } from "./Tokenizer.js";

export class GroupStop extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["End", "Help", "DoubleDash", "Unknown"];
    }
    static End = new GroupStop(0, []);
}

export function GroupStop_$reflection() {
    return union_type("EasyBuild.Cli.GroupStop", [], GroupStop, () => [[], [["Item", Token_$reflection()]], [["Item", Token_$reflection()]], [["Item", Token_$reflection()]]]);
}

export class Target$1 extends Union {
    constructor(tag, fields) {
        super();
        this.tag = tag;
        this.fields = fields;
    }
    cases() {
        return ["Leaf", "Group", "CompletionCommand", "HelpCommand", "Version"];
    }
    static CompletionCommand = new Target$1(2, []);
    static HelpCommand = new Target$1(3, []);
    static Version = new Target$1(4, []);
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Target$1_$reflection(gen0) {
    return union_type("EasyBuild.Cli.Target`1", [gen0], Target$1, () => [[["command", option_type(Command$1_$reflection(gen0))], ["args", Args$1_$reflection(gen0)]], [["commands", list_type(Command$1_$reflection(gen0))], ["stop", GroupStop_$reflection()]], [], [], []]);
}

/**
 * Parsing step 1 of 3. See <c>Tokenizer</c>.
 */
export class Resolution$1 extends Record {
    constructor(Path, Commands, Target, Pending, Rest, NamesCommand) {
        super();
        this.Path = Path;
        this.Commands = Commands;
        this.Target = Target;
        this.Pending = Pending;
        this.Rest = Rest;
        this.NamesCommand = NamesCommand;
    }
    Equals(other) {
        return this === other;
    }
    GetHashCode() {
        return physicalHash(this);
    }
}

export function Resolution$1_$reflection(gen0) {
    return record_type("EasyBuild.Cli.Resolution`1", [gen0], Resolution$1, () => [["Path", list_type(string_type)], ["Commands", list_type(Command$1_$reflection(gen0))], ["Target", Target$1_$reflection(gen0)], ["Pending", list_type(Token_$reflection())], ["Rest", list_type(Token_$reflection())], ["NamesCommand", bool_type]]);
}

export function Resolve_tokens(arguments$) {
    return mapIndexed((index, text) => (new Token(text, new Source(/* CommandLine */ 0, [index]), new Source(/* CommandLine */ 0, [index]))), arguments$);
}

export function Resolve_resolve(globalOptions, hasVersion, hasHelpCommand, followDefaultAtEnd, root, tokens) {
    const finish = (namesCommand, path, chain, reversedPending, target, rest) => (new Resolution$1(path, chain, target, reverse(reversedPending), rest, namesCommand));
    const group = (namesCommand_1) => ((path_1) => ((chain_1) => ((commands) => ((reversedPending_1) => ((tokens_1) => {
        const isRoot = isEmpty(path_1);
        const defaultCommand = tryFind((_arg) => _arg.IsDefault, commands);
        const stop = (reversedPending_2, reason, rest_1) => (new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_2, new Target$1(/* Group */ 1, [commands, reason]), rest_1)]));
        const optionsOf = (commands_1) => collect((command) => {
            const matchValue = command.Node;
            if (matchValue.tag === 1) {
                return optionsOf(matchValue.fields[0]);
            }
            else {
                return ItemModule_options(matchValue.fields[0].Items);
            }
        }, commands_1);
        const commandOptions = new Lazy(() => optionsOf(commands));
        const defaultOptions = new Lazy(() => optionsOf(ofArray(toArray(defaultCommand))));
        const isCommandName = (token) => exists((command_1) => Command_matches(token.Text, command_1), commands);
        const isCommandOptionValue = (value) => !(isCommandName(value) ? true : isOption(value.Text));
        const namesCommandAhead = (tokens_2_mut) => {
            namesCommandAhead:
            while (true) {
                const tokens_2 = tokens_2_mut;
                let token_3;
                if (!isEmpty(tokens_2)) {
                    if (head(tokens_2).Text === "--") {
                        return false;
                    }
                    else if (restOption(append(globalOptions, defaultOptions.Value), head(tokens_2).Text) != null) {
                        return false;
                    }
                    else if ((token_3 = head(tokens_2), isOption(token_3.Text) && isOptionOf(globalOptions, token_3.Text))) {
                        const matchValue_1 = optionTakingValue(globalOptions, head(tokens_2).Text);
                        let matchResult, afterValue;
                        if (matchValue_1 != null) {
                            if (!isEmpty(tail(tokens_2))) {
                                matchResult = 0;
                                afterValue = tail(tail(tokens_2));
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
                                tokens_2_mut = afterValue;
                                continue namesCommandAhead;
                            }
                            default: {
                                tokens_2_mut = tail(tokens_2);
                                continue namesCommandAhead;
                            }
                        }
                    }
                    else if (isOption(head(tokens_2).Text)) {
                        const matchValue_3 = optionTakingValue(commandOptions.Value, head(tokens_2).Text);
                        let matchResult_1, afterValue_2, value_2;
                        if (matchValue_3 != null) {
                            if (!isEmpty(tail(tokens_2))) {
                                if (isCommandOptionValue(head(tail(tokens_2)))) {
                                    matchResult_1 = 0;
                                    afterValue_2 = tail(tail(tokens_2));
                                    value_2 = head(tail(tokens_2));
                                }
                                else {
                                    matchResult_1 = 1;
                                }
                            }
                            else {
                                matchResult_1 = 1;
                            }
                        }
                        else {
                            matchResult_1 = 1;
                        }
                        switch (matchResult_1) {
                            case 0: {
                                tokens_2_mut = afterValue_2;
                                continue namesCommandAhead;
                            }
                            default: {
                                tokens_2_mut = tail(tokens_2);
                                continue namesCommandAhead;
                            }
                        }
                    }
                    else {
                        return isCommandName(head(tokens_2));
                    }
                }
                else {
                    return false;
                }
                break;
            }
        };
        const commandAhead = new FSharpRef(false);
        const orDefault = (reversedPending_3, tokens_3, otherwise) => {
            if (defaultCommand == null) {
                return otherwise();
            }
            else {
                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[defaultCommand, false, reversedPending_3, tokens_3]]);
            }
        };
        const scan = (reversedPending_4_mut, tokens_4_mut) => {
            scan:
            while (true) {
                const reversedPending_4 = reversedPending_4_mut, tokens_4 = tokens_4_mut;
                let token_10, token_14;
                if (!isEmpty(tokens_4)) {
                    if ((token_10 = head(tokens_4), (token_10.Text === "--help") ? true : isShortHelp(globalOptions, token_10.Text))) {
                        return stop(reversedPending_4, new GroupStop(/* Help */ 1, [head(tokens_4)]), tail(tokens_4));
                    }
                    else if ((!namesCommand_1 && hasVersion) && (head(tokens_4).Text === "--version")) {
                        return new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_4, Target$1.Version, tail(tokens_4))]);
                    }
                    else if (head(tokens_4).Text === "--") {
                        return orDefault(reversedPending_4, tokens_4, () => stop(reversedPending_4, new GroupStop(/* DoubleDash */ 2, [head(tokens_4)]), tail(tokens_4)));
                    }
                    else if (restOption(globalOptions, head(tokens_4).Text) != null) {
                        reversedPending_4_mut = append(reverse(tail(tokens_4)), cons(head(tokens_4), reversedPending_4));
                        tokens_4_mut = empty();
                        continue scan;
                    }
                    else if ((token_14 = head(tokens_4), isOption(token_14.Text) && isOptionOf(globalOptions, token_14.Text))) {
                        const matchValue_5 = optionTakingValue(globalOptions, head(tokens_4).Text);
                        let matchResult_2, afterValue_3, value_3;
                        if (matchValue_5 != null) {
                            if (!isEmpty(tail(tokens_4))) {
                                matchResult_2 = 0;
                                afterValue_3 = tail(tail(tokens_4));
                                value_3 = head(tail(tokens_4));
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
                                reversedPending_4_mut = ofArrayWithTail([value_3, head(tokens_4)], reversedPending_4);
                                tokens_4_mut = afterValue_3;
                                continue scan;
                            }
                            default: {
                                reversedPending_4_mut = cons(head(tokens_4), reversedPending_4);
                                tokens_4_mut = tail(tokens_4);
                                continue scan;
                            }
                        }
                    }
                    else if (isOption(head(tokens_4).Text)) {
                        let matchResult_3, command_4;
                        if (defaultCommand != null) {
                            if (!commandAhead.contents && !namesCommandAhead(tokens_4)) {
                                matchResult_3 = 0;
                                command_4 = defaultCommand;
                            }
                            else {
                                matchResult_3 = 1;
                            }
                        }
                        else {
                            matchResult_3 = 1;
                        }
                        switch (matchResult_3) {
                            case 0:
                                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[command_4, false, reversedPending_4, tokens_4]]);
                            default: {
                                commandAhead.contents = true;
                                const matchValue_7 = optionTakingValue(commandOptions.Value, head(tokens_4).Text);
                                let matchResult_4, afterValue_5, value_5;
                                if (matchValue_7 != null) {
                                    if (!isEmpty(tail(tokens_4))) {
                                        if (isCommandOptionValue(head(tail(tokens_4)))) {
                                            matchResult_4 = 0;
                                            afterValue_5 = tail(tail(tokens_4));
                                            value_5 = head(tail(tokens_4));
                                        }
                                        else {
                                            matchResult_4 = 1;
                                        }
                                    }
                                    else {
                                        matchResult_4 = 1;
                                    }
                                }
                                else {
                                    matchResult_4 = 1;
                                }
                                switch (matchResult_4) {
                                    case 0: {
                                        reversedPending_4_mut = ofArrayWithTail([value_5, head(tokens_4)], reversedPending_4);
                                        tokens_4_mut = afterValue_5;
                                        continue scan;
                                    }
                                    default: {
                                        reversedPending_4_mut = cons(head(tokens_4), reversedPending_4);
                                        tokens_4_mut = tail(tokens_4);
                                        continue scan;
                                    }
                                }
                            }
                        }
                    }
                    else if (isRoot && (head(tokens_4).Text === "completion")) {
                        return new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_4, Target$1.CompletionCommand, tail(tokens_4))]);
                    }
                    else if ((isRoot && hasHelpCommand) && (head(tokens_4).Text === "help")) {
                        return new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_4, Target$1.HelpCommand, tail(tokens_4))]);
                    }
                    else {
                        const matchValue_9 = tryFind((command_5) => Command_matches(head(tokens_4).Text, command_5), commands);
                        if (matchValue_9 == null) {
                            return orDefault(reversedPending_4, tokens_4, () => stop(reversedPending_4, new GroupStop(/* Unknown */ 3, [head(tokens_4)]), tail(tokens_4)));
                        }
                        else {
                            return new FSharpChoice$2(/* Choice1Of2 */ 0, [[matchValue_9, true, reversedPending_4, tail(tokens_4)]]);
                        }
                    }
                }
                else if (followDefaultAtEnd) {
                    return orDefault(reversedPending_4, empty(), () => stop(reversedPending_4, GroupStop.End, empty()));
                }
                else {
                    return stop(reversedPending_4, GroupStop.End, empty());
                }
                break;
            }
        };
        const matchValue_10 = scan(reversedPending_1, tokens_1);
        return (matchValue_10.tag === 1) ? matchValue_10.fields[0] : enter(namesCommand_1 ? true : matchValue_10.fields[0][1])(path_1)(chain_1)(matchValue_10.fields[0][0])(matchValue_10.fields[0][2])(matchValue_10.fields[0][3]);
    })))));
    const enter = (namesCommand_2) => ((path_2) => ((chain_2) => ((command_8) => ((reversedPending_6) => ((rest_24) => {
        const path_3 = append(path_2, singleton(command_8.Name));
        const chain_3 = append(chain_2, singleton(command_8));
        const matchValue_11 = command_8.Node;
        return (matchValue_11.tag === 0) ? finish(namesCommand_2, path_3, chain_3, reversedPending_6, new Target$1(/* Leaf */ 0, [command_8, matchValue_11.fields[0]]), rest_24) : group(namesCommand_2)(path_3)(chain_3)(matchValue_11.fields[0])(reversedPending_6)(rest_24);
    })))));
    let matchResult_5, first_2, rest_27, first_3, rest_28, args_2, commands_2;
    if (root.tag === 1) {
        matchResult_5 = 3;
        commands_2 = root.fields[0];
    }
    else if (!isEmpty(tokens)) {
        if (head(tokens).Text === "completion") {
            matchResult_5 = 0;
            first_2 = head(tokens);
            rest_27 = tail(tokens);
        }
        else if (hasHelpCommand && (head(tokens).Text === "help")) {
            matchResult_5 = 1;
            first_3 = head(tokens);
            rest_28 = tail(tokens);
        }
        else {
            matchResult_5 = 2;
            args_2 = root.fields[0];
        }
    }
    else {
        matchResult_5 = 2;
        args_2 = root.fields[0];
    }
    switch (matchResult_5) {
        case 0:
            return finish(false, empty(), empty(), empty(), Target$1.CompletionCommand, rest_27);
        case 1:
            return finish(false, empty(), empty(), empty(), Target$1.HelpCommand, rest_28);
        case 2:
            return finish(false, empty(), empty(), empty(), new Target$1(/* Leaf */ 0, [undefined, args_2]), tokens);
        default:
            return group(false)(empty())(empty())(commands_2)(empty())(tokens);
    }
}

/**
 * The default command. When it is a group, the default command of that group.
 */
export function Resolve_defaultLeaf(commands_mut) {
    Resolve_defaultLeaf:
    while (true) {
        const commands = commands_mut;
        const option_1 = tryFind((_arg) => _arg.IsDefault, commands);
        if (option_1 != null) {
            const command = option_1;
            const matchValue = command.Node;
            if (matchValue.tag === 1) {
                commands_mut = matchValue.fields[0];
                continue Resolve_defaultLeaf;
            }
            else {
                return [command, matchValue.fields[0]];
            }
        }
        else {
            return undefined;
        }
        break;
    }
}

/**
 * Follows command names only. The tokens in the result are those that name no command.
 */
export function Resolve_helpTopic(path_mut, node_mut, tokens_mut) {
    Resolve_helpTopic:
    while (true) {
        const path = path_mut, node = node_mut, tokens = tokens_mut;
        let matchResult, commands, rest, token;
        if (node.tag === 1) {
            if (!isEmpty(tokens)) {
                matchResult = 0;
                commands = node.fields[0];
                rest = tail(tokens);
                token = head(tokens);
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
                const matchValue_1 = tryFind((command) => Command_matches(token.Text, command), commands);
                if (matchValue_1 == null) {
                    return [path, node, tokens];
                }
                else {
                    const command_1 = matchValue_1;
                    path_mut = append(path, singleton(command_1.Name));
                    node_mut = command_1.Node;
                    tokens_mut = rest;
                    continue Resolve_helpTopic;
                }
            }
            default:
                return [path, node, tokens];
        }
        break;
    }
}

export function Resolve_commandPath(resolution) {
    if (resolution.Target.tag === 2) {
        return singleton("completion");
    }
    else {
        return resolution.Path;
    }
}

