
import { FSharpRef, Record, Union } from "fable-library-js/Types.js";
import { ItemModule_options, Token, Token_$reflection } from "./Advanced.js";
import { record_type, bool_type, string_type, list_type, option_type, union_type } from "fable-library-js/Reflection.js";
import { Exception, Lazy, physicalHash } from "fable-library-js/Util.js";
import { Command_matches, Command$1_$reflection } from "./Command.js";
import { Args$1_$reflection } from "./Args.js";
import { singleton, ofArrayWithTail, cons, empty, append, head, tail, exists, ofArray, collect, tryFind, isEmpty, reverse, mapIndexed } from "fable-library-js/List.js";
import { Source } from "./Types.js";
import { BuiltInOption, BuiltIn_optionName, BuiltIn_allowsVersion, BuiltIn_isHelpAmong, BuiltIn_tryRootCommand } from "./BuiltIn.js";
import { FSharpChoice$2 } from "fable-library-js/Choice.js";
import { toArray } from "fable-library-js/Option.js";
import { isOptionOf, restOption, optionTakingValue, isOption } from "./Tokenizer.js";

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

function Resolve_target(command) {
    if (command.tag === 1) {
        return Target$1.CompletionCommand;
    }
    else {
        return Target$1.HelpCommand;
    }
}

export function Resolve_resolve(globalOptions, hasVersion, hasHelpCommand, followDefaultAtEnd, root, tokens) {
    const $007CRootCommand$007C_$007C = (token) => BuiltIn_tryRootCommand(hasHelpCommand, token.Text);
    const finish = (namesCommand, path, chain, reversedPending, target, rest) => (new Resolution$1(path, chain, target, reverse(reversedPending), rest, namesCommand));
    const group = (namesCommand_1) => ((path_1) => ((chain_1) => ((commands) => ((reversedPending_1) => ((tokens_1) => {
        const isRoot = isEmpty(path_1);
        const defaultCommand = tryFind((_arg) => _arg.IsDefault, commands);
        const final = (reversedPending_2, target_1, rest_1) => (new FSharpChoice$2(/* Choice2Of2 */ 1, [finish(namesCommand_1, path_1, chain_1, reversedPending_2, target_1, rest_1)]));
        const stop = (reversedPending_3, reason, rest_2) => final(reversedPending_3, new Target$1(/* Group */ 1, [commands, reason]), rest_2);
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
        const isCommandName = (token_1) => exists((command_1) => Command_matches(token_1.Text, command_1), commands);
        const isCommandOptionValue = (value) => {
            let matchResult;
            if ($007CRootCommand$007C_$007C(value) != null) {
                if (isRoot) {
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
                case 0:
                    return false;
                default:
                    return !(isCommandName(value) ? true : isOption(value.Text));
            }
        };
        const namesCommandAhead = (tokens_2_mut) => {
            namesCommandAhead:
            while (true) {
                const tokens_2 = tokens_2_mut;
                let token_4;
                let matchResult_1, token_6, token_7, rest_5, token_8, rest_6, token_9;
                if (!isEmpty(tokens_2)) {
                    if (head(tokens_2).Text === "--") {
                        matchResult_1 = 1;
                        token_6 = head(tokens_2);
                    }
                    else if (restOption(append(globalOptions, defaultOptions.Value), head(tokens_2).Text) != null) {
                        matchResult_1 = 2;
                        token_7 = head(tokens_2);
                    }
                    else if ((token_4 = head(tokens_2), isOption(token_4.Text) && isOptionOf(globalOptions, token_4.Text))) {
                        matchResult_1 = 3;
                        rest_5 = tail(tokens_2);
                        token_8 = head(tokens_2);
                    }
                    else if (isOption(head(tokens_2).Text)) {
                        matchResult_1 = 4;
                        rest_6 = tail(tokens_2);
                        token_9 = head(tokens_2);
                    }
                    else if ($007CRootCommand$007C_$007C(head(tokens_2)) != null) {
                        if (isRoot) {
                            matchResult_1 = 5;
                        }
                        else {
                            matchResult_1 = 6;
                        }
                    }
                    else {
                        matchResult_1 = 6;
                    }
                }
                else {
                    matchResult_1 = 0;
                }
                switch (matchResult_1) {
                    case 0:
                        return false;
                    case 1:
                        return false;
                    case 2:
                        return false;
                    case 3: {
                        const matchValue_1 = optionTakingValue(globalOptions, token_8.Text);
                        let matchResult_2, afterValue;
                        if (matchValue_1 != null) {
                            if (!isEmpty(rest_5)) {
                                matchResult_2 = 0;
                                afterValue = tail(rest_5);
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
                                tokens_2_mut = afterValue;
                                continue namesCommandAhead;
                            }
                            default: {
                                tokens_2_mut = rest_5;
                                continue namesCommandAhead;
                            }
                        }
                    }
                    case 4: {
                        const matchValue_3 = optionTakingValue(commandOptions.Value, token_9.Text);
                        let matchResult_3, afterValue_2, value_2;
                        if (matchValue_3 != null) {
                            if (!isEmpty(rest_6)) {
                                if (isCommandOptionValue(head(rest_6))) {
                                    matchResult_3 = 0;
                                    afterValue_2 = tail(rest_6);
                                    value_2 = head(rest_6);
                                }
                                else {
                                    matchResult_3 = 1;
                                }
                            }
                            else {
                                matchResult_3 = 1;
                            }
                        }
                        else {
                            matchResult_3 = 1;
                        }
                        switch (matchResult_3) {
                            case 0: {
                                tokens_2_mut = afterValue_2;
                                continue namesCommandAhead;
                            }
                            default: {
                                tokens_2_mut = rest_6;
                                continue namesCommandAhead;
                            }
                        }
                    }
                    case 5:
                        return true;
                    default:
                        if (!isEmpty(tokens_2)) {
                            return isCommandName(head(tokens_2));
                        }
                        else {
                            throw new Exception("Match failure");
                        }
                }
                break;
            }
        };
        const commandAhead = new FSharpRef(false);
        const orDefault = (reversedPending_4, tokens_3, otherwise) => {
            if (defaultCommand == null) {
                return otherwise();
            }
            else {
                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[defaultCommand, false, reversedPending_4, tokens_3]]);
            }
        };
        const scan = (reversedPending_5_mut, tokens_4_mut) => {
            scan:
            while (true) {
                const reversedPending_5 = reversedPending_5_mut, tokens_4 = tokens_4_mut;
                let token_15;
                let matchResult_4, rest_14, token_17, rest_15, token_18, rest_16, token_19, rest_17, token_20, rest_18, token_21, rest_19, token_22, command_6, rest_20;
                if (!isEmpty(tokens_4)) {
                    if (BuiltIn_isHelpAmong(globalOptions, head(tokens_4).Text)) {
                        matchResult_4 = 2;
                        rest_14 = tail(tokens_4);
                        token_17 = head(tokens_4);
                    }
                    else if (BuiltIn_allowsVersion(hasVersion, namesCommand_1) && (head(tokens_4).Text === BuiltIn_optionName(BuiltInOption.Version))) {
                        matchResult_4 = 3;
                        rest_15 = tail(tokens_4);
                        token_18 = head(tokens_4);
                    }
                    else if (head(tokens_4).Text === "--") {
                        matchResult_4 = 4;
                        rest_16 = tail(tokens_4);
                        token_19 = head(tokens_4);
                    }
                    else if (restOption(globalOptions, head(tokens_4).Text) != null) {
                        matchResult_4 = 5;
                        rest_17 = tail(tokens_4);
                        token_20 = head(tokens_4);
                    }
                    else if ((token_15 = head(tokens_4), isOption(token_15.Text) && isOptionOf(globalOptions, token_15.Text))) {
                        matchResult_4 = 6;
                        rest_18 = tail(tokens_4);
                        token_21 = head(tokens_4);
                    }
                    else if (isOption(head(tokens_4).Text)) {
                        matchResult_4 = 7;
                        rest_19 = tail(tokens_4);
                        token_22 = head(tokens_4);
                    }
                    else {
                        const activePatternResult_2 = $007CRootCommand$007C_$007C(head(tokens_4));
                        if (activePatternResult_2 != null) {
                            if (isRoot) {
                                matchResult_4 = 8;
                                command_6 = activePatternResult_2;
                                rest_20 = tail(tokens_4);
                            }
                            else {
                                matchResult_4 = 9;
                            }
                        }
                        else {
                            matchResult_4 = 9;
                        }
                    }
                }
                else if (followDefaultAtEnd) {
                    matchResult_4 = 0;
                }
                else {
                    matchResult_4 = 1;
                }
                switch (matchResult_4) {
                    case 0:
                        return orDefault(reversedPending_5, empty(), () => stop(reversedPending_5, GroupStop.End, empty()));
                    case 1:
                        return stop(reversedPending_5, GroupStop.End, empty());
                    case 2:
                        return stop(reversedPending_5, new GroupStop(/* Help */ 1, [token_17]), rest_14);
                    case 3:
                        return final(reversedPending_5, Target$1.Version, rest_15);
                    case 4:
                        return orDefault(reversedPending_5, tokens_4, () => stop(reversedPending_5, new GroupStop(/* DoubleDash */ 2, [token_19]), rest_16));
                    case 5: {
                        reversedPending_5_mut = append(reverse(rest_17), cons(token_20, reversedPending_5));
                        tokens_4_mut = empty();
                        continue scan;
                    }
                    case 6: {
                        const matchValue_5 = optionTakingValue(globalOptions, token_21.Text);
                        let matchResult_5, afterValue_3, value_3;
                        if (matchValue_5 != null) {
                            if (!isEmpty(rest_18)) {
                                matchResult_5 = 0;
                                afterValue_3 = tail(rest_18);
                                value_3 = head(rest_18);
                            }
                            else {
                                matchResult_5 = 1;
                            }
                        }
                        else {
                            matchResult_5 = 1;
                        }
                        switch (matchResult_5) {
                            case 0: {
                                reversedPending_5_mut = ofArrayWithTail([value_3, token_21], reversedPending_5);
                                tokens_4_mut = afterValue_3;
                                continue scan;
                            }
                            default: {
                                reversedPending_5_mut = cons(token_21, reversedPending_5);
                                tokens_4_mut = rest_18;
                                continue scan;
                            }
                        }
                    }
                    case 7: {
                        let matchResult_6, command_5;
                        if (defaultCommand != null) {
                            if (!commandAhead.contents && !namesCommandAhead(tokens_4)) {
                                matchResult_6 = 0;
                                command_5 = defaultCommand;
                            }
                            else {
                                matchResult_6 = 1;
                            }
                        }
                        else {
                            matchResult_6 = 1;
                        }
                        switch (matchResult_6) {
                            case 0:
                                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[command_5, false, reversedPending_5, tokens_4]]);
                            default: {
                                commandAhead.contents = true;
                                const matchValue_7 = optionTakingValue(commandOptions.Value, token_22.Text);
                                let matchResult_7, afterValue_5, value_5;
                                if (matchValue_7 != null) {
                                    if (!isEmpty(rest_19)) {
                                        if (isCommandOptionValue(head(rest_19))) {
                                            matchResult_7 = 0;
                                            afterValue_5 = tail(rest_19);
                                            value_5 = head(rest_19);
                                        }
                                        else {
                                            matchResult_7 = 1;
                                        }
                                    }
                                    else {
                                        matchResult_7 = 1;
                                    }
                                }
                                else {
                                    matchResult_7 = 1;
                                }
                                switch (matchResult_7) {
                                    case 0: {
                                        reversedPending_5_mut = ofArrayWithTail([value_5, token_22], reversedPending_5);
                                        tokens_4_mut = afterValue_5;
                                        continue scan;
                                    }
                                    default: {
                                        reversedPending_5_mut = cons(token_22, reversedPending_5);
                                        tokens_4_mut = rest_19;
                                        continue scan;
                                    }
                                }
                            }
                        }
                    }
                    case 8:
                        return final(reversedPending_5, Resolve_target(command_6), rest_20);
                    default:
                        if (!isEmpty(tokens_4)) {
                            const token_23 = head(tokens_4);
                            const rest_21 = tail(tokens_4);
                            const matchValue_9 = tryFind((command_7) => Command_matches(token_23.Text, command_7), commands);
                            if (matchValue_9 == null) {
                                return orDefault(reversedPending_5, tokens_4, () => stop(reversedPending_5, new GroupStop(/* Unknown */ 3, [token_23]), rest_21));
                            }
                            else {
                                return new FSharpChoice$2(/* Choice1Of2 */ 0, [[matchValue_9, true, reversedPending_5, rest_21]]);
                            }
                        }
                        else {
                            throw new Exception("Match failure");
                        }
                }
                break;
            }
        };
        const matchValue_10 = scan(reversedPending_1, tokens_1);
        return (matchValue_10.tag === 1) ? matchValue_10.fields[0] : enter(namesCommand_1 ? true : matchValue_10.fields[0][1])(path_1)(chain_1)(matchValue_10.fields[0][0])(matchValue_10.fields[0][2])(matchValue_10.fields[0][3]);
    })))));
    const enter = (namesCommand_2) => ((path_2) => ((chain_2) => ((command_10) => ((reversedPending_7) => ((rest_23) => {
        const path_3 = append(path_2, singleton(command_10.Name));
        const chain_3 = append(chain_2, singleton(command_10));
        const matchValue_11 = command_10.Node;
        return (matchValue_11.tag === 0) ? finish(namesCommand_2, path_3, chain_3, reversedPending_7, new Target$1(/* Leaf */ 0, [command_10, matchValue_11.fields[0]]), rest_23) : group(namesCommand_2)(path_3)(chain_3)(matchValue_11.fields[0])(reversedPending_7)(rest_23);
    })))));
    let matchResult_8, command_11, rest_24, args_2, commands_2;
    if (root.tag === 1) {
        matchResult_8 = 2;
        commands_2 = root.fields[0];
    }
    else if (!isEmpty(tokens)) {
        const activePatternResult_3 = $007CRootCommand$007C_$007C(head(tokens));
        if (activePatternResult_3 != null) {
            matchResult_8 = 0;
            command_11 = activePatternResult_3;
            rest_24 = tail(tokens);
        }
        else {
            matchResult_8 = 1;
            args_2 = root.fields[0];
        }
    }
    else {
        matchResult_8 = 1;
        args_2 = root.fields[0];
    }
    switch (matchResult_8) {
        case 0:
            return finish(false, empty(), empty(), empty(), Resolve_target(command_11), rest_24);
        case 1:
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

